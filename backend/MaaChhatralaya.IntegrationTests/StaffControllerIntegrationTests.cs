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

    [Fact]
    public async Task Staff_create_accepts_branch_and_returns_branch_details()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var branchId = _fixture.Data.StudentA.BranchId;
        await ProvisionEmployeeSeriesAsync(tenantId, "MCH");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync("/api/staff",
            new { fullName = "Assigned Employee", branchId });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = (await response.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data");
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        var branch = await context.Branches.SingleAsync(b => b.BranchId == branchId);
        var staff = await context.Staff.SingleAsync();
        Assert.Equal(branchId, staff.BranchId);
        Assert.Equal(branchId, data.GetProperty("branchId").GetInt64());
        Assert.Equal(branch.BranchCode, data.GetProperty("branchCode").GetString());
        Assert.Equal(branch.BranchName, data.GetProperty("branchName").GetString());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Staff_create_rejects_foreign_or_missing_branch_without_consuming_code(
        bool foreign)
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        await ProvisionEmployeeSeriesAsync(tenantId, "MCH");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        var branchId = foreign ? _fixture.Data.StudentB.BranchId : long.MaxValue;

        var response = await client.PostAsJsonAsync("/api/staff",
            new { fullName = "Invalid Branch", branchId });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        Assert.Empty(await context.Staff.ToListAsync());
        Assert.Equal(0, (await context.NumberSeries.SingleAsync(
            series => series.IdentifierType == IdentifierType.Employee)).LastNumber);
    }

    [Theory]
    [InlineData("admin-a")]
    [InlineData("superadmin-a")]
    public async Task Staff_edit_assigns_and_clears_branch_without_changing_identity(
        string username)
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var branchId = _fixture.Data.StudentA.BranchId;
        await ProvisionEmployeeSeriesAsync(tenantId, "MCH");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users[username]);
        var created = await client.PostAsJsonAsync("/api/staff",
            new { fullName = "Original" });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var original = (await created.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data");
        var staffId = original.GetProperty("staffId").GetInt64();
        var employeeCode = original.GetProperty("employeeCode").GetString();
        await using var before = _fixture.CreateDbContextForTenant(tenantId);
        var createdAt = (await before.Staff.AsNoTracking().SingleAsync()).CreatedAt;

        var assigned = await client.PutAsJsonAsync($"/api/staff/{staffId}",
            new { fullName = "Updated Name", branchId });
        Assert.Equal(HttpStatusCode.OK, assigned.StatusCode);
        var assignedData = (await assigned.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data");
        Assert.Equal("Updated Name", assignedData.GetProperty("fullName").GetString());
        Assert.Equal(employeeCode, assignedData.GetProperty("employeeCode").GetString());
        Assert.Equal(branchId, assignedData.GetProperty("branchId").GetInt64());
        Assert.NotEqual(JsonValueKind.Null, assignedData.GetProperty("branchName").ValueKind);

        long otherBranchId;
        await using (var context = _fixture.CreateDbContextForTenant(tenantId))
        {
            var otherBranch = new Branch
            {
                TenantId = tenantId,
                BranchCode = "BR-NEW",
                BranchName = "New Branch",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            context.Branches.Add(otherBranch);
            await context.SaveChangesAsync();
            otherBranchId = otherBranch.BranchId;
        }
        var reassigned = await client.PutAsJsonAsync($"/api/staff/{staffId}",
            new { fullName = "Updated Name", branchId = otherBranchId });
        Assert.Equal(HttpStatusCode.OK, reassigned.StatusCode);
        var reassignedData = (await reassigned.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data");
        Assert.Equal(otherBranchId, reassignedData.GetProperty("branchId").GetInt64());
        Assert.Equal("BR-NEW", reassignedData.GetProperty("branchCode").GetString());
        Assert.Equal("New Branch", reassignedData.GetProperty("branchName").GetString());
        Assert.Equal(employeeCode, reassignedData.GetProperty("employeeCode").GetString());

        var cleared = await client.PutAsJsonAsync($"/api/staff/{staffId}",
            new { fullName = "Updated Name", branchId = (long?)null });
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        var clearedData = (await cleared.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data");
        Assert.Equal(JsonValueKind.Null, clearedData.GetProperty("branchId").ValueKind);
        Assert.Equal(JsonValueKind.Null, clearedData.GetProperty("branchCode").ValueKind);
        Assert.Equal(JsonValueKind.Null, clearedData.GetProperty("branchName").ValueKind);
        await using var verify = _fixture.CreateDbContextForTenant(tenantId);
        var saved = await verify.Staff.SingleAsync();
        Assert.Equal("Updated Name", saved.FullName);
        Assert.Null(saved.BranchId);
        Assert.Equal(employeeCode, saved.EmployeeCode);
        Assert.Equal(tenantId, saved.TenantId);
        Assert.Equal(createdAt, saved.CreatedAt);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Staff_edit_rejects_foreign_or_missing_branch_without_changes(bool foreign)
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var originalBranch = _fixture.Data.StudentA.BranchId;
        await ProvisionEmployeeSeriesAsync(tenantId, "MCH");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        var created = await client.PostAsJsonAsync("/api/staff",
            new { fullName = "Original", branchId = originalBranch });
        var staffId = (await created.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data").GetProperty("staffId").GetInt64();
        var branchId = foreign ? _fixture.Data.StudentB.BranchId : long.MaxValue;

        var response = await client.PutAsJsonAsync($"/api/staff/{staffId}",
            new { fullName = "Should Not Save", branchId });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        var saved = await context.Staff.SingleAsync();
        Assert.Equal("Original", saved.FullName);
        Assert.Equal(originalBranch, saved.BranchId);
    }

    [Fact]
    public async Task Staff_edit_rejects_invalid_input_without_changes()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        await ProvisionEmployeeSeriesAsync(tenantId, "MCH");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        var created = await client.PostAsJsonAsync("/api/staff",
            new { fullName = "Original" });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var staffId = (await created.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data").GetProperty("staffId").GetInt64();

        var invalidName = await client.PutAsJsonAsync($"/api/staff/{staffId}",
            new { fullName = "", branchId = (long?)null });
        var invalidBranch = await client.PutAsJsonAsync($"/api/staff/{staffId}",
            new { fullName = "Changed", branchId = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, invalidName.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, invalidBranch.StatusCode);
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        var saved = await context.Staff.SingleAsync();
        Assert.Equal("Original", saved.FullName);
        Assert.Null(saved.BranchId);
    }

    [Fact]
    public async Task Staff_edit_rejects_foreign_staff_and_unauthorized_role()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantB.TenantId;
        await ProvisionEmployeeSeriesAsync(tenantId, "OTHER");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var tenantB = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-b"]);
        using var tenantA = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);
        using var warden = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["warden-a"]);
        var created = await tenantB.PostAsJsonAsync("/api/staff",
            new { fullName = "Foreign Staff" });
        var staffId = (await created.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data").GetProperty("staffId").GetInt64();

        var foreign = await tenantA.PutAsJsonAsync($"/api/staff/{staffId}",
            new { fullName = "Modified", branchId = (long?)null });
        var denied = await warden.PutAsJsonAsync($"/api/staff/{staffId}",
            new { fullName = "Modified", branchId = (long?)null });

        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        Assert.Equal("Foreign Staff", (await context.Staff.SingleAsync()).FullName);
    }

    [Fact]
    public async Task Staff_list_filters_by_branch_within_tenant_and_includes_details()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var branchId = _fixture.Data.StudentA.BranchId;
        var foreignBranch = _fixture.Data.StudentB.BranchId;
        await ProvisionEmployeeSeriesAsync(tenantId, "MCH");
        await ProvisionEmployeeSeriesAsync(_fixture.Data.TenantB.TenantId, "OTHER");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        using var foreignClient = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-b"]);
        var assigned = await client.PostAsJsonAsync("/api/staff",
            new { fullName = "Assigned", branchId });
        var unassigned = await client.PostAsJsonAsync("/api/staff",
            new { fullName = "Unassigned" });
        Assert.Equal(HttpStatusCode.OK, assigned.StatusCode);
        Assert.Equal(HttpStatusCode.OK, unassigned.StatusCode);
        var foreignStaff = await foreignClient.PostAsJsonAsync("/api/staff",
            new { fullName = "Foreign Staff", branchId = foreignBranch });
        Assert.Equal(HttpStatusCode.OK, foreignStaff.StatusCode);

        var filtered = await client.GetAsync($"/api/staff?branchId={branchId}");
        Assert.Equal(HttpStatusCode.OK, filtered.StatusCode);
        var record = Assert.Single((await filtered.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data").EnumerateArray());
        Assert.Equal("Assigned", record.GetProperty("fullName").GetString());
        Assert.Equal(branchId, record.GetProperty("branchId").GetInt64());
        Assert.NotEqual(JsonValueKind.Null, record.GetProperty("branchCode").ValueKind);
        Assert.NotEqual(JsonValueKind.Null, record.GetProperty("branchName").ValueKind);
        foreach (var id in new[] { foreignBranch, long.MaxValue })
        {
            var response = await client.GetAsync($"/api/staff?branchId={id}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Empty((await response.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("data").EnumerateArray());
        }
        var all = await client.GetAsync("/api/staff");
        var allRecords = (await all.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data").EnumerateArray().ToList();
        Assert.Equal(2, allRecords.Count);
        var unassignedRecord = Assert.Single(allRecords,
            item => item.GetProperty("fullName").GetString() == "Unassigned");
        Assert.Equal(JsonValueKind.Null, unassignedRecord.GetProperty("branchId").ValueKind);
    }

    [Theory]
    [InlineData("admin-a")]
    [InlineData("superadmin-a")]
    public async Task Staff_deactivation_retains_identity_branch_and_one_audit_entry(
        string username)
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var branchId = _fixture.Data.StudentA.BranchId;
        await ProvisionEmployeeSeriesAsync(tenantId, "MCH");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users[username]);
        var created = await client.PostAsJsonAsync("/api/staff",
            new { fullName = "Staff", branchId });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var data = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.True(data.GetProperty("isActive").GetBoolean());
        var id = data.GetProperty("staffId").GetInt64();
        var code = data.GetProperty("employeeCode").GetString();
        await using var before = _fixture.CreateDbContextForTenant(tenantId);
        var createdAt = (await before.Staff.AsNoTracking().SingleAsync()).CreatedAt;

        var first = await client.PatchAsync($"/api/staff/{id}/deactivate", null);
        var second = await client.PatchAsync($"/api/staff/{id}/deactivate", null);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        await using var verify = _fixture.CreateDbContextForTenant(tenantId);
        var staff = await verify.Staff.SingleAsync();
        Assert.False(staff.IsActive);
        Assert.Equal(branchId, staff.BranchId);
        Assert.Equal(code, staff.EmployeeCode);
        Assert.Equal(createdAt, staff.CreatedAt);
        Assert.Equal(tenantId, staff.TenantId);
        var audit = Assert.Single(await verify.AuditLogs
            .Where(item => item.ModuleName == "Staff" && item.ActionName == "Deactivate")
            .ToListAsync());
        Assert.Equal(id, audit.EntityId);
        Assert.Equal(tenantId, audit.TenantId);
    }

    [Fact]
    public async Task Staff_list_filters_status_and_branch_without_cross_tenant_records()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantA = _fixture.Data.TenantA.TenantId;
        var tenantB = _fixture.Data.TenantB.TenantId;
        var branchId = _fixture.Data.StudentA.BranchId;
        await ProvisionEmployeeSeriesAsync(tenantA, "MCH");
        await ProvisionEmployeeSeriesAsync(tenantB, "OTHER");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        using var foreignClient = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-b"]);
        var active = await client.PostAsJsonAsync("/api/staff", new { fullName = "Active", branchId });
        var inactive = await client.PostAsJsonAsync("/api/staff", new { fullName = "Inactive", branchId });
        var foreign = await foreignClient.PostAsJsonAsync("/api/staff", new { fullName = "Foreign" });
        Assert.Equal(HttpStatusCode.OK, active.StatusCode);
        Assert.Equal(HttpStatusCode.OK, inactive.StatusCode);
        Assert.Equal(HttpStatusCode.OK, foreign.StatusCode);
        var id = (await inactive.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data").GetProperty("staffId").GetInt64();
        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/staff/{id}/deactivate", null)).StatusCode);

        foreach (var (query, expectedCount, expectedActive) in new[]
        {
            ("", 2, (bool?)null),
            ("?isActive=true", 1, (bool?)true),
            ("?isActive=false", 1, (bool?)false),
            ($"?branchId={branchId}&isActive=false", 1, (bool?)false)
        })
        {
            var response = await client.GetAsync("/api/staff" + query);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var records = (await response.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("data").EnumerateArray().ToList();
            Assert.Equal(expectedCount, records.Count);
            Assert.All(records, record =>
            {
                Assert.Equal(tenantA, record.GetProperty("tenantId").GetInt64());
                if (expectedActive.HasValue)
                    Assert.Equal(expectedActive.Value, record.GetProperty("isActive").GetBoolean());
            });
        }
    }

    [Fact]
    public async Task Inactive_staff_can_edit_name_or_clear_branch_but_cannot_receive_new_assignment()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var branchId = _fixture.Data.StudentA.BranchId;
        await ProvisionEmployeeSeriesAsync(tenantId, "MCH");
        long otherBranchId;
        await using (var context = _fixture.CreateDbContextForTenant(tenantId))
        {
            var branch = new Branch
            {
                TenantId = tenantId, BranchCode = "OTHER", BranchName = "Other",
                IsActive = true, CreatedAt = DateTime.UtcNow
            };
            context.Branches.Add(branch);
            await context.SaveChangesAsync();
            otherBranchId = branch.BranchId;
        }
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        var created = await client.PostAsJsonAsync("/api/staff", new { fullName = "Original", branchId });
        var data = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        var id = data.GetProperty("staffId").GetInt64();
        var code = data.GetProperty("employeeCode").GetString();
        Assert.Equal(HttpStatusCode.OK, (await client.PatchAsync($"/api/staff/{id}/deactivate", null)).StatusCode);

        var changed = await client.PutAsJsonAsync($"/api/staff/{id}",
            new { fullName = "Should Not Save", branchId = otherBranchId });
        Assert.Equal(HttpStatusCode.Conflict, changed.StatusCode);
        var sameBranch = await client.PutAsJsonAsync($"/api/staff/{id}",
            new { fullName = "Updated", branchId });
        Assert.Equal(HttpStatusCode.OK, sameBranch.StatusCode);
        var updatedData = (await sameBranch.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.False(updatedData.GetProperty("isActive").GetBoolean());
        var cleared = await client.PutAsJsonAsync($"/api/staff/{id}",
            new { fullName = "Updated", branchId = (long?)null });
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        var reassigned = await client.PutAsJsonAsync($"/api/staff/{id}",
            new { fullName = "Updated", branchId });
        Assert.Equal(HttpStatusCode.Conflict, reassigned.StatusCode);
        await using var verify = _fixture.CreateDbContextForTenant(tenantId);
        var staff = await verify.Staff.SingleAsync();
        Assert.False(staff.IsActive);
        Assert.Equal("Updated", staff.FullName);
        Assert.Null(staff.BranchId);
        Assert.Equal(code, staff.EmployeeCode);
    }

    [Theory]
    [InlineData("warden-a")]
    [InlineData("student-a")]
    public async Task Staff_deactivation_rejects_unauthorized_and_cross_tenant_requests(string username)
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantB.TenantId;
        await ProvisionEmployeeSeriesAsync(tenantId, "OTHER");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var owner = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["superadmin-b"]);
        using var foreignAdmin = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["superadmin-a"]);
        using var denied = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users[username]);
        using var anonymous = factory.CreateClient();
        var created = await owner.PostAsJsonAsync("/api/staff", new { fullName = "Foreign" });
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data").GetProperty("staffId").GetInt64();

        Assert.Equal(HttpStatusCode.NotFound,
            (await foreignAdmin.PatchAsync($"/api/staff/{id}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await foreignAdmin.PatchAsync($"/api/staff/{long.MaxValue}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await denied.PatchAsync($"/api/staff/{id}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.PatchAsync($"/api/staff/{id}/deactivate", null)).StatusCode);
        await using var verify = _fixture.CreateDbContextForTenant(tenantId);
        Assert.True((await verify.Staff.SingleAsync()).IsActive);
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
