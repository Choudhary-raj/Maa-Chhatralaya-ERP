using Microsoft.OpenApi;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using FluentValidation;
using FluentValidation.AspNetCore;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Validators;
using Serilog;
using System.Text;
using MaaChhatralaya.Infrastructure.Services;

using MaaChhatralaya.API.Middlewares;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application;
using MaaChhatralaya.Persistence;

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

    builder.Services.AddSwaggerGen();

     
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

    builder.Services.AddApplication();

    builder.Services.AddPersistence();

    var app = builder.Build();

    app.UseGlobalExceptionHandling();

    app.UseRequestLoggingMiddleware();

    app.UseSwagger();

    app.UseSwaggerUI();

    app.UseHttpsRedirection();

    app.UseAuthentication();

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
}
finally
{
    Log.CloseAndFlush();
}