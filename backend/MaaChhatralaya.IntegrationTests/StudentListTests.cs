using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.DTOs.Rbac;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Repositories;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// The paged student list (GET /api/Student/list): authorized by student.view, tenant-wide (no Hostel/Branch scope
/// is enforced), server-side search/filter/paging, a slim row without contact data, and nothing else about the
/// existing Student APIs changes.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class StudentListTests(PostgresFixture fixture)
{
    private const string Code = "student.view";
    private const string List = "/api/Student/list";

    private static readonly string[] SlimProperties =
    [
        "bedId", "bedNumber", "branchId", "branchName", "fullName", "isActive", "roomId", "roomNumber",
        "studentCode", "studentId"
    ];

    // ---- permission definition and grants -------------------------------------------------------------------

    [Fact]
    public void The_permission_is_named_reserved_for_built_in_roles_and_kept_apart_from_the_attendance_list()
    {
        Assert.Equal(Code, PermissionCodes.ViewStudents);
        Assert.True(PermissionCodes.IsBuiltInRoleOnly(Code));
        Assert.Equal(["ADMIN", "WARDEN", "ACCOUNTANT"], PermissionCodes.BuiltInRoleCodesFor(Code));
        Assert.DoesNotContain(Code, PermissionCodes.OwnerOnlyPermissions);
        Assert.DoesNotContain(Code, PermissionCodes.BuiltInOwnerPermissions);
        // The attendance permissions keep exactly their approved role list: ACCOUNTANT did not join it.
        Assert.Equal([PermissionCodes.MarkAttendance, PermissionCodes.ViewAttendance],
            PermissionCodes.BuiltInRoleOnlyPermissions);
        Assert.Equal(["ADMIN", "SUPER_ADMIN", "WARDEN"], PermissionCodes.BuiltInRoleOnlyRoleCodes);
        Assert.Equal(PermissionCodes.BuiltInRoleOnlyRoleCodes,
            PermissionCodes.BuiltInRoleCodesFor(PermissionCodes.ViewAttendance));
        Assert.False(PermissionCodes.IsBuiltInRoleOnly(PermissionCodes.ReadFinancialReports));
    }

    [Fact]
    public async Task The_migration_defines_it_and_grants_it_to_exactly_the_three_customer_roles_and_never_to_SUPER_ADMIN()
    {
        await fixture.ResetAndSeedAsync();
        await using var context = fixture.CreateDbContext();

        var definition = await context.PermissionDefinitions.SingleAsync(item => item.Code == Code);
        Assert.Contains("tenant-wide", definition.Description);
        var holders = await (from grant in context.RolePermissionGrants.IgnoreQueryFilters()
                             join role in context.SystemRoles.IgnoreQueryFilters() on grant.RoleId equals role.RoleId
                             where grant.PermissionCode == Code
                             select new { role.RoleCode, grant.TenantId, role.IsSystemRole, RoleTenant = role.TenantId })
            .ToListAsync();
        Assert.Equal(["ACCOUNTANT", "ADMIN", "WARDEN"],
            holders.Select(item => item.RoleCode).Order().ToList());
        Assert.All(holders, item =>
        {
            Assert.Null(item.TenantId);
            Assert.Null(item.RoleTenant);
            Assert.True(item.IsSystemRole);
        });
    }

    // ---- authorization -------------------------------------------------------------------------------------

    [Fact]
    public async Task The_list_route_uses_the_permission_policy_and_the_existing_student_gates_are_unchanged()
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        Assert.NotNull(await factory.Services.GetRequiredService<IAuthorizationPolicyProvider>().GetPolicyAsync(Code));
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>().ToList();

        IReadOnlyList<IAuthorizeData> Gates(string route, string method) => Assert.Single(endpoints, item =>
                string.Equals(item.RoutePattern.RawText?.TrimStart('/'), route, StringComparison.OrdinalIgnoreCase) &&
                item.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Contains(method))
            .Metadata.GetOrderedMetadata<IAuthorizeData>();

        var list = Gates("api/Student/list", "GET");
        Assert.Contains(list, item => item.Policy == Code);
        Assert.All(list, item => Assert.True(string.IsNullOrEmpty(item.Roles)));

        // The legacy reads and every write keep their role gates; none moved to the permission.
        foreach (var (route, method, roles) in new[]
                 {
                     ("api/Student", "GET", "SUPER_ADMIN,ADMIN,ACCOUNTANT,WARDEN"),
                     ("api/Student/{id:long}", "GET", "SUPER_ADMIN,ADMIN,ACCOUNTANT,WARDEN"),
                     ("api/Student/by-code/{studentCode}", "GET", "SUPER_ADMIN,ADMIN,ACCOUNTANT,WARDEN"),
                     ("api/Student", "POST", "SUPER_ADMIN,ADMIN,WARDEN"),
                     ("api/Student/{id:long}", "PUT", "SUPER_ADMIN,ADMIN,WARDEN")
                 })
        {
            var gates = Gates(route, method);
            Assert.Contains(gates, item => item.Roles == roles);
            Assert.DoesNotContain(gates, item => item.Policy == Code);
        }
    }

    [Theory]
    [InlineData("admin-a", true)]
    [InlineData("warden-a", true)]
    [InlineData("accountant-a", true)]
    [InlineData("student-a", false)]
    public async Task Access_matches_the_roles_that_read_students_before(string username, bool allowed)
    {
        using var factory = await StartAsync();
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users[username]);

        using var response = await client.GetAsync(List);

        Assert.Equal(allowed ? HttpStatusCode.OK : HttpStatusCode.Forbidden, response.StatusCode);
        // The same users hold exactly the same access on the legacy read, so nobody gained or lost anything.
        Assert.Equal(allowed ? HttpStatusCode.OK : HttpStatusCode.Forbidden,
            (await client.GetAsync("/api/Student")).StatusCode);
    }

    [Fact]
    public async Task SUPER_ADMIN_is_platform_only_and_does_not_hold_the_permission_while_the_legacy_read_stays()
    {
        using var factory = await StartAsync();
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-a"]);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(List)).StatusCode);
        Assert.DoesNotContain(Code, await CodesAsync(client, "/api/rbac/me/permissions"));
        // Existing access is not removed abruptly: the role-gated legacy read is unchanged.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/Student")).StatusCode);
    }

    [Fact]
    public async Task Anonymous_callers_are_refused()
    {
        using var factory = await StartAsync();
        using var anonymous = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(List)).StatusCode);
    }

    [Fact]
    public async Task Access_follows_the_grant_not_the_role_name()
    {
        using var factory = await StartAsync();
        var accountant = fixture.Data.Users["accountant-a"];
        using var client = await factory.CreateAuthenticatedClientAsync(accountant);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(List)).StatusCode);

        await using (var context = fixture.CreateDbContext())
        {
            await context.RolePermissionGrants.IgnoreQueryFilters()
                .Where(item => item.RoleId == accountant.RoleId && item.PermissionCode == Code)
                .ExecuteDeleteAsync();
        }

        // Without the grant the list is refused, while the legacy role-gated read still works.
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(List)).StatusCode);
        Assert.DoesNotContain(Code, await CodesAsync(client, "/api/rbac/me/permissions"));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/Student")).StatusCode);
    }

    [Fact]
    public async Task The_effective_permissions_of_the_roles_list_it_only_where_granted()
    {
        using var factory = await StartAsync();
        foreach (var (username, expected) in new[]
                 {
                     ("superadmin-a", false), ("admin-a", true), ("warden-a", true), ("accountant-a", true),
                     ("student-a", false)
                 })
        {
            using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users[username]);
            Assert.Equal(expected, (await CodesAsync(client, "/api/rbac/me/permissions")).Contains(Code));
        }
    }

    // ---- delegation and cloning are blocked -------------------------------------------------------------------

    [Fact]
    public async Task Granting_it_to_a_custom_role_is_refused_and_nothing_is_stored()
    {
        using var factory = await StartAsync();
        using var admin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        var role = await CreateRoleAsync(admin, "STUDENT_VIEWER");

        using var response = await admin.PutAsync($"/api/rbac/roles/{role.RoleId}/permissions/{Code}", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("built-in ADMIN, WARDEN and ACCOUNTANT", await response.Content.ReadAsStringAsync());
        Assert.Empty(await StoredGrantsAsync(role.RoleId));
        // Another permission is still grantable, so the rule is specific to this one.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync(
            $"/api/rbac/roles/{role.RoleId}/permissions/{PermissionCodes.ReadFinancialReports}", null)).StatusCode);
    }

    [Theory]
    [InlineData("ADMIN")]
    [InlineData("WARDEN")]
    [InlineData("ACCOUNTANT")]
    [InlineData("CUSTOM_WITH_STRAY")]
    public async Task Cloning_never_copies_the_permission_into_a_custom_role(string source)
    {
        using var factory = await StartAsync();
        using var superAdmin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-a"]);
        long sourceId;
        if (source == "CUSTOM_WITH_STRAY")
        {
            var custom = await CreateRoleAsync(superAdmin, "CUSTOM_WITH_STRAY");
            await InsertGrantAsync(custom.RoleId, fixture.Data.TenantA.TenantId);
            sourceId = custom.RoleId;
        }
        else
        {
            await using var context = fixture.CreateDbContext();
            sourceId = (await context.SystemRoles.IgnoreQueryFilters()
                .SingleAsync(item => item.RoleCode == source && item.TenantId == null)).RoleId;
        }
        Assert.Contains(Code, await StoredGrantsAsync(sourceId));

        using var response = await superAdmin.PostAsJsonAsync($"/api/rbac/roles/{sourceId}/clone",
            new CreateRoleRequest { RoleCode = "CLONED_STUDENT_VIEWER", RoleName = "Cloned" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var clone = await response.Content.ReadFromJsonAsync<SystemRole>();
        Assert.NotNull(clone);
        Assert.DoesNotContain(Code, await StoredGrantsAsync(clone.RoleId));
    }

    [Fact]
    public async Task A_stray_stored_grant_on_a_custom_role_is_ignored_listed_for_cleanup_and_removable()
    {
        using var factory = await StartAsync();
        var target = fixture.Data.Users["accountant-a"];
        using var admin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        var role = await CreateRoleAsync(admin, "STRAY_STUDENT_VIEWER");
        await InsertGrantAsync(role.RoleId, fixture.Data.TenantA.TenantId);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = target.UserId, RoleId = role.RoleId })).StatusCode);
        using var holder = await factory.CreateAuthenticatedClientAsync(await LoadUserAsync(target.UserId));

        Assert.Equal(HttpStatusCode.Forbidden, (await holder.GetAsync(List)).StatusCode);
        Assert.DoesNotContain(Code, await CodesAsync(holder, "/api/rbac/me/permissions"));
        Assert.DoesNotContain(Code, await CodesAsync(admin, $"/api/rbac/users/{target.UserId}/permissions"));
        Assert.Contains(Code, await CodesAsync(admin, $"/api/rbac/roles/{role.RoleId}/permissions"));

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync(
            $"/api/rbac/roles/{role.RoleId}/permissions/{Code}")).StatusCode);
        Assert.Empty(await StoredGrantsAsync(role.RoleId));
    }

    [Fact]
    public async Task A_tenant_copy_of_a_built_in_role_name_gets_nothing_from_a_stored_grant()
    {
        using var factory = await StartAsync();
        var target = fixture.Data.Users["student-a"];
        long roleId;
        await using (var context = fixture.CreateDbContext())
        {
            var role = new SystemRole
            {
                TenantId = fixture.Data.TenantA.TenantId, RoleCode = "ACCOUNTANT", RoleName = "Accountant copy",
                IsSystemRole = false, CreatedAt = DateTime.UtcNow
            };
            context.SystemRoles.Add(role);
            await context.SaveChangesAsync();
            roleId = role.RoleId;
            await context.Users.IgnoreQueryFilters().Where(item => item.UserId == target.UserId)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.RoleId, roleId));
        }
        await InsertGrantAsync(roleId, fixture.Data.TenantA.TenantId);

        await using var verify = fixture.CreateDbContext();
        IRolePermissionRepository permissions = new RolePermissionRepository(verify);
        var accountant = fixture.Data.Users["accountant-a"];
        Assert.False(await permissions.IsGrantedAsync(target.UserId, target.TenantId, roleId, Code));
        Assert.True(await permissions.IsGrantedAsync(accountant.UserId, accountant.TenantId, accountant.RoleId, Code));
        _ = factory;
    }

    // ---- result shape and privacy -----------------------------------------------------------------------------

    [Fact]
    public async Task Rows_are_slim_carry_the_names_and_never_contain_contact_data()
    {
        using var factory = await StartAsync();
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["warden-a"]);

        using var response = await client.GetAsync($"{List}?search=Tenant%20A");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(body);
        var item = Assert.Single(document.RootElement.GetProperty("data").GetProperty("items").EnumerateArray());
        Assert.Equal(SlimProperties, item.EnumerateObject().Select(property => property.Name).Order().ToArray());
        Assert.Equal("SEED-STU-000001", item.GetProperty("studentCode").GetString());
        Assert.Equal("Tenant A Student", item.GetProperty("fullName").GetString());
        Assert.Equal(fixture.Data.StudentA.StudentId, item.GetProperty("studentId").GetInt64());
        Assert.Equal(fixture.Data.StudentA.BranchId, item.GetProperty("branchId").GetInt64());
        Assert.Equal(fixture.Data.StudentA.RoomId, item.GetProperty("roomId").GetInt64());
        Assert.Equal(fixture.Data.StudentA.BedId, item.GetProperty("bedId").GetInt64());
        Assert.Equal("A-101", item.GetProperty("roomNumber").GetString());
        Assert.Equal("A-1", item.GetProperty("bedNumber").GetString());
        Assert.False(string.IsNullOrEmpty(item.GetProperty("branchName").GetString()));
        Assert.True(item.GetProperty("isActive").GetBoolean());
        // Neither the property names nor the values of mobile, email and address appear anywhere in the response.
        foreach (var forbidden in new[]
                 {
                     "mobile", "email", "address", "9000000001", "integration.test", "Integration test address"
                 })
        {
            Assert.DoesNotContain(forbidden, body, StringComparison.OrdinalIgnoreCase);
        }
    }

    // ---- search ----------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("alpha", new[] { "ALP-001", "ALP-003" })]
    [InlineData("ALPHA", new[] { "ALP-001", "ALP-003" })]
    [InlineData("  alpha  ", new[] { "ALP-001", "ALP-003" })]
    [InlineData("ALP-00", new[] { "ALP-001", "ALP-002", "ALP-003" })]
    [InlineData("alp-002", new[] { "ALP-002" })]
    [InlineData("rao", new[] { "ALP-001" })]
    [InlineData("zed-010", new[] { "ZED-010" })]
    public async Task Search_matches_part_of_the_name_or_code_ignoring_case(string search, string[] expected)
    {
        using var factory = await StartAsync();
        await SeedListAsync();
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        var page = await GetPageAsync(client, $"search={Uri.EscapeDataString(search)}");

        Assert.Equal(expected, page.Codes);
        Assert.Equal(expected.Length, page.TotalCount);
    }

    [Theory]
    [InlineData("%")]
    [InlineData("_")]
    [InlineData("\\")]
    [InlineData("A%")]
    [InlineData("ALP_001")]
    public async Task Wildcard_characters_in_the_search_are_matched_literally(string search)
    {
        using var factory = await StartAsync();
        await SeedListAsync();
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        var page = await GetPageAsync(client, $"search={Uri.EscapeDataString(search)}");

        // Only the student whose name literally contains the text matches: "%" appears in one name, the others in none.
        Assert.Equal(search == "%" ? new[] { "PCT-001" } : Array.Empty<string>(), page.Codes);
    }

    [Fact]
    public async Task A_search_without_a_match_and_a_blank_search_behave()
    {
        using var factory = await StartAsync();
        await SeedListAsync();
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        var none = await GetPageAsync(client, "search=nothing-matches-this");
        Assert.Empty(none.Codes);
        Assert.Equal(0, none.TotalCount);
        Assert.Equal(0, none.TotalPages);
        Assert.Equal(1, none.Page);

        var blank = await GetPageAsync(client, "search=%20%20");
        var all = await GetPageAsync(client, "");
        Assert.Equal(all.Codes, blank.Codes);
        Assert.Equal(AllCodes.Length, all.TotalCount);
    }

    // ---- filters ---------------------------------------------------------------------------------------------

    [Fact]
    public async Task The_branch_and_active_filters_narrow_the_list_and_combine_with_search()
    {
        using var factory = await StartAsync();
        var second = await SeedListAsync();
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        var main = fixture.Data.StudentA.BranchId;

        Assert.Equal(["SECOND-1"], (await GetPageAsync(client, $"branchId={second.BranchId}")).Codes);
        Assert.DoesNotContain("SECOND-1", (await GetPageAsync(client, $"branchId={main}")).Codes);
        Assert.Equal(["ZED-010"], (await GetPageAsync(client, "isActive=false")).Codes);
        var active = await GetPageAsync(client, "isActive=true");
        Assert.DoesNotContain("ZED-010", active.Codes);
        Assert.Equal(AllCodes.Length - 1, active.TotalCount);
        Assert.Equal(["ALP-001", "ALP-003"],
            (await GetPageAsync(client, $"search=alpha&branchId={main}&isActive=true")).Codes);
        Assert.Empty((await GetPageAsync(client, $"search=alpha&branchId={second.BranchId}")).Codes);
        Assert.Empty((await GetPageAsync(client, $"search=zed&isActive=true")).Codes);
        // A branch that does not exist simply matches nothing.
        Assert.Empty((await GetPageAsync(client, "branchId=999999999")).Codes);
    }

    [Fact]
    public async Task The_branch_filter_is_a_filter_not_an_access_restriction_and_scopes_change_nothing()
    {
        using var factory = await StartAsync();
        var second = await SeedListAsync();
        // A warden with a stored Branch scope still lists students of every branch: scopes are not enforced.
        var warden = fixture.Data.Users["warden-a"];
        var branchA = fixture.Data.StudentA.BranchId;
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantA.TenantId, branchA);
        using (var owner = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]))
        {
            using var assigned = await owner.PostAsJsonAsync("/api/AccessScopes",
                new { UserId = warden.UserId, RoleId = warden.RoleId, BranchId = branchA });
            Assert.True(assigned.StatusCode == HttpStatusCode.OK, await assigned.Content.ReadAsStringAsync());
        }
        using var client = await factory.CreateAuthenticatedClientAsync(warden);

        var all = await GetPageAsync(client, "");
        Assert.Equal(AllCodes, all.Codes);
        Assert.Contains("SECOND-1", all.Codes);
        Assert.Equal(["SECOND-1"], (await GetPageAsync(client, $"branchId={second.BranchId}")).Codes);
    }

    // ---- paging and ordering -------------------------------------------------------------------------------

    [Fact]
    public async Task Paging_is_deterministic_complete_and_reports_totals()
    {
        using var factory = await StartAsync();
        await SeedListAsync();
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        var first = await GetPageAsync(client, "page=1&pageSize=4");
        var second = await GetPageAsync(client, "page=2&pageSize=4");
        var third = await GetPageAsync(client, "page=3&pageSize=4");

        Assert.Equal(AllCodes.Length, first.TotalCount);
        Assert.Equal(2, first.TotalPages);
        Assert.Equal(4, first.PageSize);
        Assert.Equal(AllCodes[..4], first.Codes);
        Assert.Equal(AllCodes[4..], second.Codes);
        // Past the last page: empty, with the totals still reported.
        Assert.Empty(third.Codes);
        Assert.Equal(AllCodes.Length, third.TotalCount);
        Assert.Equal(3, third.Page);
        // Repeating a request gives the same rows in the same order, and pages of one never overlap.
        Assert.Equal(first.Codes, (await GetPageAsync(client, "page=1&pageSize=4")).Codes);
        Assert.Equal(AllCodes, (await GetPageAsync(client, "pageSize=100")).Codes);
        Assert.Equal(AllCodes, first.Codes.Concat(second.Codes));
    }

    [Fact]
    public async Task Defaults_and_the_maximum_page_size_are_applied()
    {
        using var factory = await StartAsync();
        await SeedListAsync();
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        var defaults = await GetPageAsync(client, "");
        Assert.Equal(1, defaults.Page);
        Assert.Equal(25, defaults.PageSize);
        Assert.Equal(100, (await GetPageAsync(client, "pageSize=100")).PageSize);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("page=-1")]
    [InlineData("page=abc")]
    [InlineData("page=1000001")]
    [InlineData("page=99999999999")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=-5")]
    [InlineData("pageSize=101")]
    [InlineData("pageSize=2147483647")]
    [InlineData("branchId=0")]
    [InlineData("branchId=-3")]
    [InlineData("branchId=abc")]
    [InlineData("isActive=maybe")]
    public async Task Invalid_parameters_are_rejected_with_400(string query)
    {
        using var factory = await StartAsync();
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"{List}?{query}")).StatusCode);
    }

    [Fact]
    public async Task An_over_long_search_is_rejected_with_400_and_the_longest_allowed_one_is_accepted()
    {
        using var factory = await StartAsync();
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"{List}?search={new string('a', 101)}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"{List}?search={new string('a', 100)}")).StatusCode);
    }

    // ---- tenant isolation and empty results ------------------------------------------------------------------

    [Fact]
    public async Task Each_tenant_lists_only_its_own_students_whatever_the_filters()
    {
        using var factory = await StartAsync();
        await SeedListAsync();
        var secondB = await fixture.AddStudentAsync(fixture.Data.TenantB.TenantId);
        using var tenantA = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        using var tenantB = await factory.CreateAuthenticatedClientAsync(await AddTenantBAdminAsync());

        var listA = await GetPageAsync(tenantA, "pageSize=100");
        Assert.Equal(AllCodes, listA.Codes);
        Assert.DoesNotContain("Tenant B", listA.Raw, StringComparison.Ordinal);

        var listB = await GetPageAsync(tenantB, "pageSize=100");
        Assert.Equal(["SECOND-1", "SEED-STU-000001"], listB.Codes);
        Assert.DoesNotContain("Tenant A", listB.Raw, StringComparison.Ordinal);
        Assert.DoesNotContain("Alpha", listB.Raw, StringComparison.Ordinal);

        // Another tenant's branch id, searches and the same student code never reach across tenants.
        Assert.Empty((await GetPageAsync(tenantA, $"branchId={secondB.BranchId}")).Codes);
        Assert.Empty((await GetPageAsync(tenantB, $"branchId={fixture.Data.StudentA.BranchId}")).Codes);
        Assert.Empty((await GetPageAsync(tenantB, "search=alpha")).Codes);
        // Both tenants own a SECOND-1: each sees only its own row.
        Assert.Equal(secondB.StudentId, (await GetPageAsync(tenantB, "search=SECOND-1")).Ids.Single());
        Assert.NotEqual(secondB.StudentId, (await GetPageAsync(tenantA, "search=SECOND-1")).Ids.Single());
    }

    [Fact]
    public async Task A_tenant_without_students_gets_an_empty_page()
    {
        using var factory = await StartAsync();
        await using (var context = fixture.CreateDbContextForTenant(fixture.Data.TenantB.TenantId))
        {
            await context.Students.IgnoreQueryFilters().Where(item => item.TenantId == fixture.Data.TenantB.TenantId)
                .ExecuteDeleteAsync();
        }
        using var tenantB = await factory.CreateAuthenticatedClientAsync(await AddTenantBAdminAsync());

        var page = await GetPageAsync(tenantB, "");

        Assert.Empty(page.Codes);
        Assert.Equal(0, page.TotalCount);
        Assert.Equal(0, page.TotalPages);
        Assert.Contains("\"items\":[]", page.Raw.Replace(" ", string.Empty), StringComparison.Ordinal);
    }

    // ---- API compatibility ------------------------------------------------------------------------------------

    [Fact]
    public async Task The_existing_student_reads_keep_their_routes_shapes_and_the_id_route_still_binds()
    {
        using var factory = await StartAsync();
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["accountant-a"]);

        using (var all = JsonDocument.Parse(await client.GetStringAsync("/api/Student")))
        {
            var rows = all.RootElement.GetProperty("data").EnumerateArray().ToList();
            Assert.Single(rows);
            // The legacy read is unchanged, contact data included, so its callers keep working.
            Assert.Equal("9000000001", rows[0].GetProperty("mobileNumber").GetString());
            Assert.True(rows[0].TryGetProperty("email", out _));
            Assert.True(rows[0].TryGetProperty("address", out _));
        }
        var id = fixture.Data.StudentA.StudentId;
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/Student/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/Student/by-code/SEED-STU-000001")).StatusCode);
        // "list" is a literal route, and numeric ids still reach the id route.
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/Student/999999999")).StatusCode);
    }

    [Fact]
    public async Task Student_writes_are_unaffected()
    {
        using var factory = await StartAsync();
        using var warden = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["warden-a"]);
        using var accountant = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["accountant-a"]);
        var id = fixture.Data.StudentA.StudentId;

        // The accountant reads students but still cannot write them; the warden's access is unchanged.
        Assert.Equal(HttpStatusCode.Forbidden, (await accountant.PatchAsync($"/api/Student/{id}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await warden.PatchAsync($"/api/Student/{id}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await accountant.GetAsync($"/api/students/{id}/allocation-history")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await accountant.PostAsJsonAsync("/api/Student", new { })).StatusCode);
    }

    // ---- migration -------------------------------------------------------------------------------------------

    private const string Previous = "20261218161329_AddAttendanceViewPermission";
    private const string Migration = "20261218180329_AddStudentViewPermission";

    [Fact]
    public async Task The_migration_adds_one_definition_and_three_grants_is_rerunnable_and_reverts_cleanly()
    {
        var databaseName = $"student_view_{Guid.NewGuid():N}";
        await ExecuteAsync(fixture.ConnectionString, $"CREATE DATABASE {databaseName}");
        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            Database = databaseName, Pooling = false
        }.ConnectionString;
        const string otherGrants =
            """SELECT concat_ws('|', "RoleId", "TenantId", "PermissionCode") FROM "RolePermissionGrants" WHERE "PermissionCode" <> 'student.view' ORDER BY 1""";
        const string otherDefinitions =
            """SELECT "Code" FROM "PermissionDefinitions" WHERE "Code" <> 'student.view' ORDER BY 1""";
        const string roles =
            """SELECT concat_ws('|', "RoleId", "TenantId", "RoleCode", "IsSystemRole") FROM system_roles ORDER BY 1""";
        const string grants = """
            SELECT r."RoleCode" || '|' || coalesce(g."TenantId"::text, 'null') FROM "RolePermissionGrants" g
            JOIN system_roles r ON r."RoleId" = g."RoleId" WHERE g."PermissionCode" = 'student.view' ORDER BY 1
            """;
        const string definitions = """SELECT "Code" FROM "PermissionDefinitions" WHERE "Code" = 'student.view'""";
        try
        {
            await using var context = new HostelDbContext(
                new DbContextOptionsBuilder<HostelDbContext>().UseNpgsql(connectionString).Options);
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync(Previous);
            // Shared roles, plus a custom tenant role and a tenant copy of a built-in name, which must get nothing.
            await ExecuteAsync(connectionString, """
                INSERT INTO system_roles ("TenantId", "RoleCode", "RoleName", "Permissions", "IsSystemRole", "CreatedAt")
                VALUES (NULL, 'SUPER_ADMIN', 's', '', TRUE, now()), (NULL, 'WARDEN', 'w', '', TRUE, now()),
                       (NULL, 'ACCOUNTANT', 'c', '', TRUE, now()), (NULL, 'STUDENT', 't', '', TRUE, now()),
                       (9001, 'CLERK', 'k', '', FALSE, now()),
                       (9001, 'ACCOUNTANT', 'copy', '', FALSE, now());
                """);
            var rolesBefore = await QueryAsync(connectionString, roles);
            var grantsBefore = await QueryAsync(connectionString, otherGrants);
            var definitionsBefore = await QueryAsync(connectionString, otherDefinitions);
            Assert.Empty(await QueryAsync(connectionString, grants));
            Assert.Empty(await QueryAsync(connectionString, definitions));

            await migrator.MigrateAsync(Migration);

            var expected = new[] { "ACCOUNTANT|null", "ADMIN|null", "WARDEN|null" };
            Assert.Equal(expected, await QueryAsync(connectionString, grants));
            Assert.Equal([Code], await QueryAsync(connectionString, definitions));
            Assert.Equal(rolesBefore, await QueryAsync(connectionString, roles));
            Assert.Equal(grantsBefore, await QueryAsync(connectionString, otherGrants));
            Assert.Equal(definitionsBefore, await QueryAsync(connectionString, otherDefinitions));

            // Rerunning the migration's own SQL is harmless: no duplicate definition or grant, no error.
            foreach (var sql in context.GetService<IMigrationsSqlGenerator>()
                         .Generate(MigrationOperations(context, up: true)).Select(command => command.CommandText))
            {
                await ExecuteAsync(connectionString, sql);
            }
            Assert.Equal(expected, await QueryAsync(connectionString, grants));
            Assert.Equal([Code], await QueryAsync(connectionString, definitions));

            await migrator.MigrateAsync(Previous);
            Assert.Empty(await QueryAsync(connectionString, grants));
            Assert.Empty(await QueryAsync(connectionString, definitions));
            Assert.Equal(rolesBefore, await QueryAsync(connectionString, roles));
            Assert.Equal(grantsBefore, await QueryAsync(connectionString, otherGrants));
            Assert.Equal(definitionsBefore, await QueryAsync(connectionString, otherDefinitions));

            await migrator.MigrateAsync();
            Assert.Equal(expected, await QueryAsync(connectionString, grants));
        }
        finally
        {
            await ExecuteAsync(fixture.ConnectionString, $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)");
        }
    }

    [Fact]
    public async Task The_migration_directly_follows_the_attendance_view_migration_and_changes_no_model()
    {
        await using var context = fixture.CreateDbContext();
        var assembly = context.GetService<IMigrationsAssembly>();
        var migrations = assembly.Migrations.Keys.Order(StringComparer.Ordinal).ToList();

        Assert.Equal(Previous, migrations[migrations.IndexOf(Migration) - 1]);
        var migration = assembly.CreateMigration(assembly.Migrations[Migration], context.Database.ProviderName!);
        Assert.All(migration.UpOperations, operation => Assert.IsType<SqlOperation>(operation));
        Assert.All(migration.DownOperations, operation => Assert.IsType<SqlOperation>(operation));
    }

    private static IReadOnlyList<MigrationOperation> MigrationOperations(HostelDbContext context, bool up)
    {
        var assembly = context.GetService<IMigrationsAssembly>();
        var migration = assembly.CreateMigration(assembly.Migrations[Migration], context.Database.ProviderName!);
        return up ? migration.UpOperations : migration.DownOperations;
    }

    // ---- helpers ---------------------------------------------------------------------------------------------

    // The students of tenant A after SeedListAsync, in the order the list must return them (StudentCode).
    private static readonly string[] AllCodes =
        ["ALP-001", "ALP-002", "ALP-003", "PCT-001", "SECOND-1", "SEED-STU-000001", "ZED-010"];

    private sealed record ListPage(
        string Raw, int Page, int PageSize, int TotalCount, int TotalPages, long[] Ids, string[] Codes);

    // SUPER_ADMIN no longer holds student.view, so tenant B (seeded with a SUPER_ADMIN only) gets a built-in ADMIN user.
    private async Task<User> AddTenantBAdminAsync()
    {
        var admin = fixture.Data.Users["admin-a"];
        await using var context = fixture.CreateDbContext();
        var role = await context.SystemRoles.IgnoreQueryFilters().SingleAsync(item => item.RoleId == admin.RoleId);
        var user = new User
        {
            TenantId = fixture.Data.TenantB.TenantId, Username = "admin-b-list", FullName = "admin-b-list",
            Email = "admin-b-list@integration.test", PasswordHash = admin.PasswordHash,
            RoleId = role.RoleId, Role = role, IsActive = true, CreatedAt = DateTime.UtcNow, LastPasswordChangeUtc = DateTime.UtcNow
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }

    private async Task<ApiFactory> StartAsync()
    {
        await fixture.ResetAndSeedAsync();
        return new ApiFactory(fixture.ConnectionString);
    }

    /// <summary>
    /// Adds tenant A students next to the seeded one (SEED-STU-000001, "Tenant A Student", active, branch 1):
    /// a second branch with SECOND-1, three ALP students (one literally named with an underscore, one with
    /// "alpha" inside), one with a "%" in the name, and one inactive student.
    /// </summary>
    private async Task<(long StudentId, long BranchId)> SeedListAsync()
    {
        var second = await fixture.AddStudentAsync(fixture.Data.TenantA.TenantId);
        var seeded = fixture.Data.StudentA;
        await using var context = fixture.CreateDbContext();
        var now = DateTime.UtcNow;
        Student Make(string code, string name, bool active = true) => new()
        {
            TenantId = seeded.TenantId, StudentCode = code, BranchId = seeded.BranchId, RoomId = seeded.RoomId,
            BedId = seeded.BedId, FullName = name, MobileNumber = "9000009999", Email = "x@integration.test",
            Address = "hidden", IsActive = active, CreatedAt = now
        };
        context.Students.AddRange(
            Make("ALP-001", "Alpha Rao"),
            Make("ALP-002", "Beta Singh"),
            Make("ALP-003", "Bravo Alpha"),
            Make("PCT-001", "Discount 50% Club"),
            Make("ZED-010", "Zed Inactive", active: false));
        await context.SaveChangesAsync();
        return second;
    }

    private static async Task<ListPage> GetPageAsync(HttpClient client, string query)
    {
        using var response = await client.GetAsync(string.IsNullOrEmpty(query) ? List : $"{List}?{query}");
        var raw = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{query}: {(int)response.StatusCode} {raw}");
        using var document = JsonDocument.Parse(raw);
        var data = document.RootElement.GetProperty("data");
        var items = data.GetProperty("items").EnumerateArray().ToList();
        return new ListPage(
            raw,
            data.GetProperty("page").GetInt32(),
            data.GetProperty("pageSize").GetInt32(),
            data.GetProperty("totalCount").GetInt32(),
            data.GetProperty("totalPages").GetInt32(),
            items.Select(item => item.GetProperty("studentId").GetInt64()).ToArray(),
            items.Select(item => item.GetProperty("studentCode").GetString()!).ToArray());
    }

    private static async Task<SystemRole> CreateRoleAsync(HttpClient client, string code)
    {
        var created = await client.PostAsJsonAsync("/api/rbac/roles",
            new CreateRoleRequest { RoleCode = code, RoleName = code });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        return (await created.Content.ReadFromJsonAsync<SystemRole>())!;
    }

    private async Task InsertGrantAsync(long roleId, long tenantId)
    {
        await using var context = fixture.CreateDbContext();
        context.RolePermissionGrants.Add(new RolePermissionGrant
        {
            RoleId = roleId, TenantId = tenantId, PermissionCode = Code
        });
        await context.SaveChangesAsync();
    }

    private async Task<List<string>> StoredGrantsAsync(long roleId)
    {
        await using var context = fixture.CreateDbContext();
        return await context.RolePermissionGrants.IgnoreQueryFilters().Where(item => item.RoleId == roleId)
            .Select(item => item.PermissionCode).OrderBy(code => code).ToListAsync();
    }

    private static async Task<List<string>> CodesAsync(HttpClient client, string url)
    {
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.EnumerateArray().Select(item => item.GetProperty("code").GetString()!).ToList();
    }

    private async Task<User> LoadUserAsync(long userId)
    {
        await using var context = fixture.CreateDbContext();
        return await context.Users.AsNoTracking().Include(item => item.Role)
            .SingleAsync(item => item.UserId == userId);
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<List<string>> QueryAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<string>();
        while (await reader.ReadAsync())
        {
            rows.Add(reader.GetString(0));
        }
        return rows;
    }
}
