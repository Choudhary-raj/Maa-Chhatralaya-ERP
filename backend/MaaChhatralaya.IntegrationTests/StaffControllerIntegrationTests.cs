using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class StaffControllerIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public StaffControllerIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Theory]
    [InlineData("admin-a", "MCH", "Generated Staff A")]
    [InlineData("superadmin-a", "MCH", "Generated Staff A")]
    public async Task Staff_create_returns_generated_code_and_authenticated_tenant(
        string username,
        string tenantAPrefix,
        string fullName)
    {
        await _fixture.ResetAndSeedAsync();
        var tenantAId = _fixture.Data.TenantA.TenantId;
        var tenantBId = _fixture.Data.TenantB.TenantId;
        await ProvisionEmployeeSeriesAsync(tenantAId, tenantAPrefix);
        await ProvisionEmployeeSeriesAsync(tenantBId, "OTHER");

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var tenantAClient = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users[username]);
        using var tenantBClient = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-b"]);

        var tenantAResponse = await tenantAClient.PostAsJsonAsync(
            "/api/staff",
            new { fullName });
        var tenantBResponse = await tenantBClient.PostAsJsonAsync(
            "/api/staff",
            new { fullName = "Generated Staff B" });

        Assert.Equal(HttpStatusCode.OK, tenantAResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, tenantBResponse.StatusCode);

        var tenantAData = (await tenantAResponse.Content
            .ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        var tenantBData = (await tenantBResponse.Content
            .ReadFromJsonAsync<JsonElement>()).GetProperty("data");

        Assert.True(tenantAData.GetProperty("staffId").GetInt64() > 0);
        Assert.Equal("MCH-EMP-000001",
            tenantAData.GetProperty("employeeCode").GetString());
        Assert.Equal(fullName, tenantAData.GetProperty("fullName").GetString());
        Assert.Equal(tenantAId, tenantAData.GetProperty("tenantId").GetInt64());

        Assert.True(tenantBData.GetProperty("staffId").GetInt64() > 0);
        Assert.Equal("OTHER-EMP-000001",
            tenantBData.GetProperty("employeeCode").GetString());
        Assert.Equal(tenantBId, tenantBData.GetProperty("tenantId").GetInt64());

        await using var tenantAContext =
            _fixture.CreateDbContextForTenant(tenantAId);
        await using var tenantBContext =
            _fixture.CreateDbContextForTenant(tenantBId);
        await using var noTenantContext =
            _fixture.CreateDbContextForTenant(0);

        var tenantAStaff = await tenantAContext.Staff.SingleAsync();
        var tenantBStaff = await tenantBContext.Staff.SingleAsync();
        Assert.Equal(tenantAId, tenantAStaff.TenantId);
        Assert.Equal(tenantBId, tenantBStaff.TenantId);
        Assert.Empty(await noTenantContext.Staff.ToListAsync());
    }

    [Theory]
    [InlineData("warden-a")]
    [InlineData("student-a")]
    public async Task Staff_create_denies_roles_without_staff_create_permission(
        string username)
    {
        await _fixture.ResetAndSeedAsync();
        await ProvisionEmployeeSeriesAsync(
            _fixture.Data.TenantA.TenantId,
            "MCH");

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users[username]);

        var response = await client.PostAsJsonAsync(
            "/api/staff",
            new { fullName = "Unauthorized Staff" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        Assert.Empty(await context.Staff.ToListAsync());
    }

    [Fact]
    public async Task Staff_create_requires_full_name()
    {
        await _fixture.ResetAndSeedAsync();
        await ProvisionEmployeeSeriesAsync(
            _fixture.Data.TenantA.TenantId,
            "MCH");

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync("/api/staff", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        Assert.Empty(await context.Staff.ToListAsync());
    }

    [Theory]
    [InlineData("admin-a")]
    [InlineData("superadmin-a")]
    public async Task Staff_read_returns_created_tenant_records_and_excludes_other_tenants(
        string username)
    {
        await _fixture.ResetAndSeedAsync();
        var tenantAId = _fixture.Data.TenantA.TenantId;
        var tenantBId = _fixture.Data.TenantB.TenantId;
        await ProvisionEmployeeSeriesAsync(tenantAId, "MCH");
        await ProvisionEmployeeSeriesAsync(tenantBId, "OTHER");

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var tenantAClient = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users[username]);
        using var tenantBClient = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-b"]);

        var expectedStaff = new List<JsonElement>();
        foreach (var fullName in new[] { "Ravi Kumar", "Second Staff" })
        {
            var created = await tenantAClient.PostAsJsonAsync(
                "/api/staff", new { fullName });
            Assert.Equal(HttpStatusCode.OK, created.StatusCode);
            expectedStaff.Add((await created.Content
                .ReadFromJsonAsync<JsonElement>()).GetProperty("data"));
        }

        var foreignCreated = await tenantBClient.PostAsJsonAsync(
            "/api/staff", new { fullName = "Foreign Staff" });
        Assert.Equal(HttpStatusCode.OK, foreignCreated.StatusCode);
        var foreignStaff = (await foreignCreated.Content
            .ReadFromJsonAsync<JsonElement>()).GetProperty("data");

        var response = await tenantAClient.GetAsync("/api/staff");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("success").GetBoolean());
        var records = body.GetProperty("data").EnumerateArray().ToList();
        Assert.Equal(expectedStaff.Count, records.Count);
        Assert.All(records, record =>
            Assert.Equal(tenantAId, record.GetProperty("tenantId").GetInt64()));
        foreach (var expected in expectedStaff)
        {
            var record = Assert.Single(records, record =>
                record.GetProperty("staffId").GetInt64() ==
                expected.GetProperty("staffId").GetInt64());
            Assert.Equal(expected.GetProperty("employeeCode").GetString(),
                record.GetProperty("employeeCode").GetString());
            Assert.Equal(expected.GetProperty("fullName").GetString(),
                record.GetProperty("fullName").GetString());
        }
        Assert.DoesNotContain(records, record =>
            record.GetProperty("staffId").GetInt64() ==
            foreignStaff.GetProperty("staffId").GetInt64());

        var tenantBResponse = await tenantBClient.GetAsync("/api/staff");
        Assert.Equal(HttpStatusCode.OK, tenantBResponse.StatusCode);
        var tenantBRecord = Assert.Single((await tenantBResponse.Content
            .ReadFromJsonAsync<JsonElement>()).GetProperty("data").EnumerateArray());
        Assert.Equal(tenantBId, tenantBRecord.GetProperty("tenantId").GetInt64());
        Assert.Equal(foreignStaff.GetProperty("staffId").GetInt64(),
            tenantBRecord.GetProperty("staffId").GetInt64());
    }

    [Fact]
    public async Task Staff_read_returns_empty_array_when_tenant_has_no_staff()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.GetAsync("/api/staff");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty((await response.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data").EnumerateArray());
    }

    [Theory]
    [InlineData("warden-a")]
    [InlineData("student-a")]
    public async Task Staff_read_denies_roles_without_staff_read_permission(
        string username)
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users[username]);

        var response = await client.GetAsync("/api/staff");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task ProvisionEmployeeSeriesAsync(long tenantId, string prefix)
    {
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        context.NumberSeries.Add(new NumberSeries
        {
            TenantId = tenantId,
            IdentifierType = IdentifierType.Employee,
            Prefix = prefix
        });
        await context.SaveChangesAsync();
    }
}
