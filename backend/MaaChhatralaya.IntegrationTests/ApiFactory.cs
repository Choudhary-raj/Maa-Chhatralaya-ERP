using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.IntegrationTests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private const string TestSigningKey =
        "IntegrationTestOnlySigningKey-NotForProduction-2026";
    private const string TestIssuer =
        "MaaChhatralaya.IntegrationTests";
    private const string TestAudience =
        "MaaChhatralaya.IntegrationTests";

    private readonly string _connectionString;

    public ApiFactory(string connectionString)
    {
        _connectionString = connectionString;

        Environment.SetEnvironmentVariable("Jwt__Key", TestSigningKey);
        Environment.SetEnvironmentVariable("Jwt__Issuer", TestIssuer);
        Environment.SetEnvironmentVariable("Jwt__Audience", TestAudience);
    }

    public async Task<HttpClient> CreateAuthenticatedClientAsync(User user)
    {
        var token = await TestJwtTokenFactory.CreateAccessTokenAsync(
            Services,
            user);
        var client = CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    public TestEmailService EmailService =>
        Services.GetRequiredService<TestEmailService>();

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(configuration =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _connectionString
            }));

        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            AddTestJwtConfiguration(configuration);
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<HostelDbContext>();
            services.RemoveAll<DbContextOptions<HostelDbContext>>();
            services.AddDbContext<HostelDbContext>(
                options => options.UseNpgsql(_connectionString));

            services.RemoveAll<IHostedService>();
            services.RemoveAll<IEmailService>();
            services.AddSingleton<TestEmailService>();
            services.AddSingleton<IEmailService>(
                provider => provider.GetRequiredService<TestEmailService>());
        });
    }

    private static void AddTestJwtConfiguration(
        IConfigurationBuilder configuration)
    {
        configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Jwt:Key"] = TestSigningKey,
                ["Jwt:Issuer"] = TestIssuer,
                ["Jwt:Audience"] = TestAudience,
                ["Jwt:ExpiryMinutes"] = "15"
            });
    }
}
