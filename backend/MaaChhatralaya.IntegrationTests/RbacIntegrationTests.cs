using System.Net;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class RbacIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public RbacIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Fee_structure_policy_enforces_role_matrix(
        string username,
        HttpStatusCode expectedStatus)
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            factory.CreateAuthenticatedClient(_fixture.Data.Users[username]);

        var response = await client.GetAsync("/api/FeeStructure");

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.Forbidden)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("warden-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Dashboard_requires_super_admin_role(
        string username,
        HttpStatusCode expectedStatus)
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            factory.CreateAuthenticatedClient(_fixture.Data.Users[username]);

        var response = await client.GetAsync("/api/Dashboard/summary");

        Assert.Equal(expectedStatus, response.StatusCode);
    }
}
