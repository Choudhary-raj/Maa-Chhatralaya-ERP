using MaaChhatralaya.API.Development;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

public sealed class DevelopmentAuthenticationSeedTests
{
    [Fact]
    public async Task Enabled_seed_requires_a_valid_password_before_resolving_database_services()
    {
        using var host = new HostBuilder().UseEnvironment("Development").Build();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DevelopmentSeed:Enabled"] = "true",
                ["ConnectionStrings:DefaultConnection"] =
                    "Host=127.0.0.1;Port=5433;Database=maa_chhatralaya_ef_development;Username=postgres",
                ["DevelopmentSeed:Password"] = "invalid"
            })
            .Build();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DevelopmentAuthenticationSeeder.SeedAsync(
                host.Services,
                host.Services.GetRequiredService<IHostEnvironment>(),
                configuration));

        Assert.Contains("satisfy the password policy", exception.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Disabled_seed_does_not_resolve_database_services(bool resetPassword)
    {
        using var host = new HostBuilder().UseEnvironment("Development").Build();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DevelopmentSeed:ResetPassword"] = resetPassword.ToString()
            })
            .Build();

        await DevelopmentAuthenticationSeeder.SeedAsync(
            host.Services,
            host.Services.GetRequiredService<IHostEnvironment>(),
            configuration);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public async Task Enabled_seed_rejects_non_development_environments(string environment)
    {
        using var host = new HostBuilder().UseEnvironment(environment).Build();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DevelopmentSeed:Enabled"] = "true",
                ["DevelopmentSeed:ResetPassword"] = "true"
            })
            .Build();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DevelopmentAuthenticationSeeder.SeedAsync(
                host.Services,
                host.Services.GetRequiredService<IHostEnvironment>(),
                configuration));

        Assert.Contains("only permitted in Development", exception.Message);
    }

    [Theory]
    [InlineData("127.0.0.1", 5433, "maa_chhatralaya")]
    [InlineData("127.0.0.1", 5432, "maa_chhatralaya_ef_development")]
    [InlineData("other-host", 5433, "maa_chhatralaya_ef_development")]
    public async Task Enabled_seed_rejects_other_database_targets(
        string hostName, int port, string database)
    {
        using var host = new HostBuilder().UseEnvironment("Development").Build();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DevelopmentSeed:Enabled"] = "true",
                ["DevelopmentSeed:ResetPassword"] = "true",
                ["ConnectionStrings:DefaultConnection"] =
                    $"Host={hostName};Port={port};Database={database};Username=postgres"
            })
            .Build();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DevelopmentAuthenticationSeeder.SeedAsync(
                host.Services,
                host.Services.GetRequiredService<IHostEnvironment>(),
                configuration));

        Assert.Contains("isolated EF-aligned Development database", exception.Message);
    }
}
