using MaaChhatralaya.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

public sealed class PostgreSqlTlsConfigurationTests
{
    [Theory]
    [InlineData("Disable")]
    [InlineData("Prefer")]
    [InlineData("Require")]
    [InlineData("VerifyCA")]
    public void Production_rejects_postgres_connection_without_full_tls_verification(
        string sslMode)
    {
        var services = new ServiceCollection();
        var configuration = CreateConfiguration(sslMode);

        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddPersistence(configuration, isProduction: true));

        Assert.Contains("SSL Mode=VerifyFull", exception.Message);
    }

    [Fact]
    public void Production_rejects_postgres_connection_when_ssl_mode_is_omitted()
    {
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();

        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddPersistence(configuration, isProduction: true));

        Assert.Contains("SSL Mode=VerifyFull", exception.Message);
    }

    [Fact]
    public void Production_accepts_postgres_connection_with_full_tls_verification()
    {
        var services = new ServiceCollection();
        var configuration = CreateConfiguration("VerifyFull");

        services.AddPersistence(configuration, isProduction: true);
    }

    [Fact]
    public void Development_allows_local_postgres_connection_without_full_tls_verification()
    {
        var services = new ServiceCollection();
        var configuration = CreateConfiguration("Prefer");

        services.AddPersistence(configuration, isProduction: false);
    }

    private static IConfiguration CreateConfiguration(string? sslMode = null)
    {
        var connectionString = "Host=localhost;Database=hostel;Username=app;Password=test";
        if (sslMode is not null)
        {
            connectionString += $";SSL Mode={sslMode}";
        }

        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = connectionString
            })
            .Build();
    }
}
