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
using System.Text;
using MaaChhatralaya.Infrastructure.Services;

using MaaChhatralaya.API.Middlewares;
using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application;
using MaaChhatralaya.Persistence;
using System.Threading.RateLimiting;
using System.Net;
using System.Globalization;
using System.Text.Json;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File(
        "logs/app-.txt",
        rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    Log.Information(
        "Starting MaaChhatralaya API");

    var builder =
        WebApplication.CreateBuilder(args);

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

    builder.Services.AddAuthorization();

    builder.Services.AddHostedService<
    PromiseToPayReminderWorker>();

    builder.Services.AddHostedService<
    FeeDueReminderWorker>();

    builder.Services.AddScoped<
        IEmailService,
        LoggingEmailService>();

    builder.Services.AddApplication();

    builder.Services.AddPersistence();

    var app = builder.Build();

    app.UseMiddleware<ForwardedHeaderAuditMiddleware>();

    app.UseForwardedHeaders();

    app.UseGlobalExceptionHandling();

    app.UseRequestLoggingMiddleware();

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

    Log.Information(
        "MaaChhatralaya API Started Successfully");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(
        ex,
        "Application startup failed");
    Environment.ExitCode = 1;
}
finally
{
    Log.CloseAndFlush();
}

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