using Microsoft.OpenApi;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using FluentValidation;
using FluentValidation.AspNetCore;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Validators;
using Serilog;
using Serilog.Formatting.Compact;
using System.Text;
using MaaChhatralaya.Infrastructure.Services;

using MaaChhatralaya.API.Middlewares;
using MaaChhatralaya.API.HealthChecks;
using MaaChhatralaya.API.Development;
using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application;
using MaaChhatralaya.Persistence;
using System.Threading.RateLimiting;
using System.Net;
using System.Globalization;
using System.Text.Json;
using Npgsql;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

Log.Logger = CreateLogger(jsonConsole: false);

try
{
    Log.Information(
        "Starting MaaChhatralaya API");

    var builder =
        WebApplication.CreateBuilder(args);

    var consoleFormat = builder.Configuration["Logging:ConsoleFormat"]
        ?? (builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing")
            ? "Text"
            : "Json");
    if (consoleFormat.Equals("Json", StringComparison.OrdinalIgnoreCase))
    {
        // Dispose first so the new logger can open the shared rolling log file.
        Log.CloseAndFlush();
        Log.Logger = CreateLogger(jsonConsole: true);
    }
    else if (!consoleFormat.Equals("Text", StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException("Logging:ConsoleFormat must be Json or Text.");
    }

    builder.Host.UseSerilog();

    builder.Services
    .AddControllers();

builder.Services
    .AddFluentValidationAutoValidation();

builder.Services
    .AddValidatorsFromAssemblyContaining<
        CreateStudentRequestValidator>();

    builder.Services.AddHttpContextAccessor();

    builder.Services.AddEndpointsApiExplorer();

    var knownProxies = new List<IPAddress>();
    foreach (var configuredProxy in
             builder.Configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>()
             ?? Array.Empty<string>())
    {
        if (!IPAddress.TryParse(configuredProxy, out var proxyAddress))
        {
            throw new InvalidOperationException(
                $"ReverseProxy:KnownProxies contains an invalid IP address: '{configuredProxy}'.");
        }

        knownProxies.Add(proxyAddress);
    }

    var knownNetworks = new List<System.Net.IPNetwork>();
    foreach (var configuredNetwork in
             builder.Configuration.GetSection("ReverseProxy:KnownNetworks").Get<string[]>()
             ?? Array.Empty<string>())
    {
        if (!System.Net.IPNetwork.TryParse(
                configuredNetwork,
                out var network))
        {
            throw new InvalidOperationException(
                $"ReverseProxy:KnownNetworks contains an invalid CIDR: '{configuredNetwork}'.");
        }

        knownNetworks.Add(network);
    }

    var forwardedHeaderLimit =
        builder.Configuration.GetValue("ReverseProxy:ForwardLimit", 1);
    if (forwardedHeaderLimit is < 1 or > 10)
    {
        throw new InvalidOperationException(
            "ReverseProxy:ForwardLimit must be between 1 and 10.");
    }

    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();
        options.ForwardLimit = forwardedHeaderLimit;

        foreach (var proxy in knownProxies)
        {
            options.KnownProxies.Add(proxy);
        }

        foreach (var network in knownNetworks)
        {
            options.KnownIPNetworks.Add(network);
        }

        options.ForwardedHeaders = knownProxies.Count == 0 &&
                                   knownNetworks.Count == 0
            ? ForwardedHeaders.None
            : ForwardedHeaders.XForwardedFor |
              ForwardedHeaders.XForwardedProto;
    });

    builder.Services.AddHsts(options =>
    {
        options.MaxAge = TimeSpan.FromDays(365);
        options.IncludeSubDomains = false;
        options.Preload = false;
    });

    if (string.IsNullOrWhiteSpace(
            builder.Configuration["SecurityHeaders:ContentSecurityPolicy"]))
    {
        throw new InvalidOperationException(
            "SecurityHeaders:ContentSecurityPolicy must be configured.");
    }

    builder.Services.AddRateLimiter(options =>
    {
        var loginRateLimit = ReadRateLimit(builder.Configuration, "Login");
        var refreshRateLimit = ReadRateLimit(builder.Configuration, "Refresh");
        var passwordResetRateLimit = ReadRateLimit(builder.Configuration, "PasswordReset");

        options.RejectionStatusCode =
            StatusCodes.Status429TooManyRequests;

        options.OnRejected = async (context, cancellationToken) =>
        {
            var response = context.HttpContext.Response;
            response.StatusCode = StatusCodes.Status429TooManyRequests;
            response.ContentType = "application/json";

            if (!context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            {
                Log.Warning("Rate limiter did not provide Retry-After metadata; using the longest configured window.");
                retryAfter = new[] { loginRateLimit.Window, refreshRateLimit.Window, passwordResetRateLimit.Window }.Max();
            }
            response.Headers.RetryAfter = Math.Max(1, Math.Ceiling(retryAfter.TotalSeconds))
                .ToString(CultureInfo.InvariantCulture);

            var error = new ErrorResponse
            {
                Success = false,
                Message = "Too many requests. Please try again later.",
                ErrorCode = "RATE_LIMIT_EXCEEDED",
                TraceId = context.HttpContext.TraceIdentifier
            };

            context.HttpContext.RequestServices
                .GetRequiredService<ILogger<Program>>()
                .LogWarning(
                    MonitoringEvents.RateLimitRejected,
                    "Request rejected by rate limiting. Policy={Policy} Method={Method} Path={Path} RetryAfterSeconds={RetryAfterSeconds}",
                    context.HttpContext.GetEndpoint()?.Metadata
                        .GetMetadata<EnableRateLimitingAttribute>()?.PolicyName ?? "unknown",
                    context.HttpContext.Request.Method,
                    context.HttpContext.Request.Path.Value,
                    response.Headers.RetryAfter.ToString());

            await response.WriteAsync(JsonSerializer.Serialize(error), cancellationToken);
        };

        options.AddPolicy("LoginRateLimit", context =>
            RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString()
                    ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = loginRateLimit.PermitLimit,
                    Window = loginRateLimit.Window,
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));

        options.AddPolicy("RefreshRateLimit", context =>
            RateLimitPartition.GetFixedWindowLimiter(
                $"refresh:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = refreshRateLimit.PermitLimit,
                    Window = refreshRateLimit.Window,
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));

        options.AddPolicy("PasswordResetRateLimit", context =>
            RateLimitPartition.GetFixedWindowLimiter(
                $"password-reset:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = passwordResetRateLimit.PermitLimit,
                    Window = passwordResetRateLimit.Window,
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
    });

    builder.Services.AddSwaggerGen(options =>
    {
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "JWT Bearer token authentication."
        });

        options.AddSecurityRequirement(document =>
            new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] =
                    new List<string>()
            });
    });

     
    builder.Services.AddScoped<
        ICurrentUserService,
        CurrentUserService>();
    builder.Services.AddScoped<RequestTenantExecutionContext>();
    builder.Services.AddScoped<ITenantExecutionContext>(
        provider => provider.GetRequiredService<RequestTenantExecutionContext>());
    builder.Services.AddScoped<IBackgroundTenantExecutionContext>(
        provider => provider.GetRequiredService<RequestTenantExecutionContext>());

    builder.Services.Configure<JwtSettings>(
        builder.Configuration
            .GetSection("Jwt"));

    var jwtSettings =
        builder.Configuration
            .GetSection("Jwt");

    var key =
        jwtSettings["Key"];

    if (string.IsNullOrWhiteSpace(key) ||
        Encoding.UTF8.GetByteCount(key) < 32)
    {
        throw new InvalidOperationException(
            "JWT signing key is missing or invalid. Configure Jwt:Key with at least 32 UTF-8 bytes using User Secrets in Development or the Jwt__Key environment variable.");
    }

    builder.Services.AddAuthentication(
        JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                ValidIssuer =
                    jwtSettings["Issuer"],

                ValidAudience =
                    jwtSettings["Audience"],

                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(
                            key!))
            };
    });

    builder.Services.AddScoped<Microsoft.AspNetCore.Authorization.IAuthorizationHandler,
        MaaChhatralaya.API.Authorization.PermissionAuthorizationHandler>();
    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy(
            PermissionCodes.TransferBalance,
            policy => policy.RequireAuthenticatedUser().AddRequirements(
                new MaaChhatralaya.API.Authorization.PermissionRequirement(PermissionCodes.TransferBalance)));
        options.AddPolicy(
            PermissionCodes.ReadFinancialReports,
            policy => policy.RequireAuthenticatedUser().AddRequirements(
                new MaaChhatralaya.API.Authorization.PermissionRequirement(PermissionCodes.ReadFinancialReports)));
        options.AddPolicy(
            PermissionCodes.ManageRoles,
            policy => policy.RequireAuthenticatedUser().AddRequirements(
                new MaaChhatralaya.API.Authorization.PermissionRequirement(PermissionCodes.ManageRoles)));
        foreach (var permission in PermissionCodes.StructurePermissions
            .Append(PermissionCodes.CorrectAttendance)
            .Append(PermissionCodes.ViewAttendanceCorrections)
            .Append(PermissionCodes.ViewStaff)
            .Append(PermissionCodes.MarkAttendance)
            .Append(PermissionCodes.ViewAttendance)
            .Append(PermissionCodes.ViewStudents))
        {
            options.AddPolicy(
                permission,
                policy => policy.RequireAuthenticatedUser().AddRequirements(
                    new MaaChhatralaya.API.Authorization.PermissionRequirement(permission)));
        }
    });

    var backgroundWorkersEnabled =
        builder.Configuration.GetValue<bool?>("BackgroundWorkers:Enabled") ?? true;
    if (backgroundWorkersEnabled)
    {
        builder.Services.AddHostedService<PromiseToPayReminderWorker>();
        builder.Services.AddHostedService<FeeDueReminderWorker>();
        ForMonitoringEvent(MonitoringEvents.WorkersEnabled)
            .Information("Background workers are enabled.");
    }
    else
    {
        ForMonitoringEvent(MonitoringEvents.WorkersDisabled)
            .Warning("Background workers are disabled; reminder processing will not run.");
    }

    builder.Services.AddEmailDelivery(builder.Configuration, builder.Environment);

    builder.Services.AddApplication();

    builder.Services.AddPersistence(
        builder.Configuration,
        builder.Environment.IsProduction());

    builder.Services.AddHealthChecks()
        .AddCheck<DatabaseHealthCheck>(
            "database",
            tags: new[] { "ready" },
            timeout: TimeSpan.FromSeconds(3));

    await using var app = builder.Build();

    if (args.Contains("--provision-employee-series", StringComparer.Ordinal))
    {
        if (!app.Environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                "Employee number series provisioning is restricted to Development.");
        }

        var database = new NpgsqlConnectionStringBuilder(
            app.Configuration.GetConnectionString("DefaultConnection"));
        if (database.Host != "127.0.0.1" ||
            database.Port != 5433 ||
            database.Database != "maa_chhatralaya_ef_development")
        {
            throw new InvalidOperationException(
                "Employee number series provisioning requires the isolated Development database.");
        }

        List<long> tenantIds;
        await using (var tenantScope = app.Services.CreateAsyncScope())
        {
            var tenantRepository = tenantScope.ServiceProvider
                .GetRequiredService<MaaChhatralaya.Domain.Interfaces.ITenantRepository>();
            tenantIds = (await tenantRepository.GetAllAsync())
                .Select(tenant => tenant.TenantId)
                .OrderBy(tenantId => tenantId)
                .ToList();
        }

        var hasMissingStudentSeries = false;
        foreach (var tenantId in tenantIds)
        {
            await using var tenantScope = app.Services.CreateAsyncScope();
            var provisioningService = tenantScope.ServiceProvider
                .GetRequiredService<IEmployeeNumberSeriesProvisioningService>();
            var result = await provisioningService.ProvisionAsync(tenantId);

            Console.WriteLine(
                $"TenantId={result.TenantId}; Status={result.Status}; Prefix={result.Prefix ?? "<none>"}; LastNumber={result.LastNumber?.ToString(CultureInfo.InvariantCulture) ?? "<none>"}");
            hasMissingStudentSeries |=
                result.Status ==
                MaaChhatralaya.Application.DTOs.NumberSeries.EmployeeNumberSeriesProvisioningStatus.StudentSeriesMissing;
        }

        if (tenantIds.Count == 0)
        {
            Console.WriteLine("No tenants found.");
        }

        Environment.ExitCode = hasMissingStudentSeries ? 1 : 0;
        return;
    }

    await DevelopmentAuthenticationSeeder.SeedAsync(
        app.Services,
        app.Environment,
        app.Configuration);

    app.UseMiddleware<ForwardedHeaderAuditMiddleware>();

    app.UseForwardedHeaders();

    // Outside exception handling so every request, including failed ones, is logged
    // with its final status code.
    app.UseRequestLoggingMiddleware();

    app.UseGlobalExceptionHandling();

    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
    }

    app.UseMiddleware<SecurityHeadersMiddleware>();

    app.UseHttpsRedirection();

    app.UseSwagger();

    app.UseSwaggerUI();

    app.UseRouting();

    app.UseRateLimiter();

    app.UseAuthentication();

    app.UseMiddleware<UserSessionValidationMiddleware>();

    app.UseAuthorization();

    app.MapControllers();

    app.MapHealthChecks("/health/live", new HealthCheckOptions
    {
        Predicate = _ => false
    }).AllowAnonymous();

    app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready"),
        ResultStatusCodes =
        {
            [HealthStatus.Degraded] = StatusCodes.Status503ServiceUnavailable
        }
    }).AllowAnonymous();

    app.Lifetime.ApplicationStarted.Register(() =>
        ForMonitoringEvent(MonitoringEvents.ApplicationStarted)
            .Information("MaaChhatralaya API Started Successfully"));
    app.Lifetime.ApplicationStopping.Register(() =>
        ForMonitoringEvent(MonitoringEvents.ApplicationStopping)
            .Information("MaaChhatralaya API stopping"));

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    ForMonitoringEvent(MonitoringEvents.StartupFailed)
        .Fatal(
            ex,
            "Application startup failed");
    Environment.ExitCode = 1;
}
finally
{
    Log.CloseAndFlush();
}

static Serilog.Core.Logger CreateLogger(bool jsonConsole)
{
    var configuration = new LoggerConfiguration()
        .MinimumLevel.Information()
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "MaaChhatralaya.API");

    configuration = jsonConsole
        ? configuration.WriteTo.Console(new RenderedCompactJsonFormatter())
        : configuration.WriteTo.Console();

    return configuration
        .WriteTo.File(
            "logs/app-.txt",
            rollingInterval: RollingInterval.Day)
        .CreateLogger();
}

// Gives static Serilog events the same EventId shape as Microsoft.Extensions.Logging events.
static Serilog.ILogger ForMonitoringEvent(EventId eventId) =>
    Log.ForContext(
        "EventId",
        new Dictionary<string, object?>
        {
            ["Id"] = eventId.Id,
            ["Name"] = eventId.Name
        },
        destructureObjects: true);

static (int PermitLimit, TimeSpan Window) ReadRateLimit(
    IConfiguration configuration,
    string policy)
{
    var section = configuration.GetSection($"RateLimiting:{policy}");
    var permitLimit = section.GetValue<int>("PermitLimit");
    var windowSeconds = section.GetValue<int>("WindowSeconds");
    if (permitLimit <= 0 || windowSeconds is <= 0 or > 2147483)
    {
        throw new InvalidOperationException(
            $"RateLimiting:{policy} requires a positive PermitLimit and WindowSeconds between 1 and 2147483.");
    }

    return (permitLimit, TimeSpan.FromSeconds(windowSeconds));
}

public partial class Program
{
}