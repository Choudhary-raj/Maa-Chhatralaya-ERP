using System.Data.Common;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.DTOs.Auth;
using MaaChhatralaya.Application.DTOs.Rbac;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class RbacAdministrationIntegrationTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Admin_can_clone_customize_assign_and_inspect_a_tenant_role()
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var admin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        var sourceRoleId = fixture.Data.Users["admin-a"].RoleId;
        var cloneResponse = await admin.PostAsJsonAsync($"/api/rbac/roles/{sourceRoleId}/clone",
            new CreateRoleRequest { RoleCode = "FINANCE_OPERATOR", RoleName = "Finance Operator" });
        Assert.Equal(HttpStatusCode.OK, cloneResponse.StatusCode);
        var role = await cloneResponse.Content.ReadFromJsonAsync<SystemRole>();
        Assert.NotNull(role);
        Assert.Equal(fixture.Data.TenantA.TenantId, role.TenantId);

        Assert.Equal(HttpStatusCode.NoContent,
            (await admin.DeleteAsync($"/api/rbac/roles/{role.RoleId}/permissions/{PermissionCodes.ManageRoles}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await admin.DeleteAsync($"/api/rbac/roles/{role.RoleId}/permissions/{PermissionCodes.ManageRoles}")).StatusCode);
        var permissions = await admin.GetFromJsonAsync<List<EffectivePermissionDto>>(
            $"/api/rbac/roles/{role.RoleId}/permissions");
        Assert.NotNull(permissions);
        Assert.DoesNotContain(permissions, item => item.Code == PermissionCodes.ManageRoles);
        Assert.Contains(permissions, item => item.Code == PermissionCodes.ReadFinancialReports &&
            item.TenantGrant && !item.GlobalGrant);
        Assert.Equal(HttpStatusCode.Conflict,
            (await admin.DeleteAsync($"/api/rbac/roles/{sourceRoleId}/permissions/{PermissionCodes.ReadFinancialReports}")).StatusCode);

        var target = fixture.Data.Users["accountant-a"];
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = target.UserId, RoleId = role.RoleId })).StatusCode);
        var effective = await admin.GetFromJsonAsync<List<EffectivePermissionDto>>(
            $"/api/rbac/users/{target.UserId}/permissions");
        Assert.NotNull(effective);
        Assert.Contains(effective, item => item.Code == PermissionCodes.ReadFinancialReports);
        Assert.DoesNotContain(effective, item => item.Code == PermissionCodes.ManageRoles);

        using var loginClient = factory.CreateClient();
        var login = await loginClient.PostAsJsonAsync("/api/Auth/login",
            new { Username = target.Username, Password = TestDataSeeder.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(body);
        loginClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.Token);
        Assert.Equal(HttpStatusCode.OK, (await loginClient.GetAsync("/api/Report/fees")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await loginClient.GetAsync("/api/Student")).StatusCode);
        var self = await loginClient.GetFromJsonAsync<List<EffectivePermissionDto>>("/api/rbac/me/permissions");
        Assert.NotNull(self);
        Assert.Contains(self, item => item.Code == PermissionCodes.ReadFinancialReports);

        await using var verify = fixture.CreateDbContext();
        Assert.Equal(1, await verify.AuditLogs.CountAsync(item => item.ModuleName == "RBAC" &&
            item.ActionName == "CloneRole" && item.EntityId == role.RoleId));
        Assert.Equal(1, await verify.AuditLogs.CountAsync(item => item.ModuleName == "RBAC" &&
            item.ActionName == "RevokePermission" && item.EntityId == role.RoleId));
        Assert.True(await verify.AuditLogs.AnyAsync(item => item.ModuleName == "RBAC" &&
            item.ActionName == "AssignRole" && item.EntityId == target.UserId));
    }

    [Fact]
    public async Task Permission_creation_and_bootstrap_are_explicit_and_delegation_is_bounded()
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var super = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-a"]);
        using var admin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        using var otherTenant = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-b"]);
        var request = new CreatePermissionRequest
        {
            Code = "finance.special-approval", Description = "Special approval", BootstrapSuperAdmin = true
        };
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsJsonAsync("/api/rbac/permissions", request)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await super.PostAsJsonAsync("/api/rbac/permissions", request)).StatusCode);
        var superPermissions = await super.GetFromJsonAsync<List<EffectivePermissionDto>>("/api/rbac/me/permissions");
        var otherPermissions = await otherTenant.GetFromJsonAsync<List<EffectivePermissionDto>>("/api/rbac/me/permissions");
        Assert.NotNull(superPermissions);
        Assert.NotNull(otherPermissions);
        Assert.Contains(superPermissions, item => item.Code == request.Code && item.TenantGrant && !item.GlobalGrant);
        Assert.DoesNotContain(otherPermissions, item => item.Code == request.Code);

        var role = await CreateRoleAsync(super, "SPECIAL_OPERATOR");
        Assert.Equal(HttpStatusCode.NoContent,
            (await super.PutAsync($"/api/rbac/roles/{role.RoleId}/permissions/{request.Code}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await admin.PutAsync($"/api/rbac/roles/{role.RoleId}/permissions/{request.Code}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await admin.PostAsJsonAsync($"/api/rbac/roles/{role.RoleId}/clone",
                new CreateRoleRequest { RoleCode = "ESCALATION", RoleName = "Escalation" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await admin.PutAsJsonAsync("/api/User/assign-role",
                new { UserId = fixture.Data.Users["accountant-a"].UserId, role.RoleId })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await super.PostAsJsonAsync("/api/rbac/permissions", request)).StatusCode);

        await using var verify = fixture.CreateDbContext();
        Assert.True(await verify.AuditLogs.AnyAsync(item => item.ModuleName == "RBAC" &&
            item.ActionName == "CreatePermission" && item.Description.Contains(request.Code)));
        Assert.True(await verify.AuditLogs.AnyAsync(item => item.ModuleName == "RBAC" &&
            item.ActionName == "GrantPermission" && item.EntityId == role.RoleId));
    }

    [Fact]
    public async Task Foreign_roles_and_users_are_not_visible_or_assignable()
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var a = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        using var b = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-b"]);
        var role = await CreateRoleAsync(b, "FOREIGN_ROLE");
        Assert.Equal(HttpStatusCode.NotFound, (await a.GetAsync($"/api/rbac/roles/{role.RoleId}/permissions")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await a.PutAsync($"/api/rbac/roles/{role.RoleId}/permissions/{PermissionCodes.ReadFinancialReports}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await a.GetAsync($"/api/rbac/users/{fixture.Data.Users["superadmin-b"].UserId}/permissions")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await a.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = fixture.Data.Users["accountant-a"].UserId, role.RoleId })).StatusCode);
        var roles = await a.GetFromJsonAsync<List<SystemRole>>("/api/rbac/roles");
        Assert.NotNull(roles);
        Assert.DoesNotContain(roles, item => item.RoleId == role.RoleId);
    }

    [Fact]
    public async Task Last_admin_is_protected_even_when_two_deactivations_race()
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var super = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-a"]);
        var admin = fixture.Data.Users["admin-a"];
        Assert.Equal(HttpStatusCode.Conflict, (await super.PatchAsync($"/api/User/{admin.UserId}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await super.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = admin.UserId, RoleId = fixture.Data.Users["student-a"].RoleId })).StatusCode);
        User second;
        await using (var setup = fixture.CreateDbContext())
        {
            second = new User
            {
                TenantId = admin.TenantId, RoleId = admin.RoleId, Username = "second-rbac-admin",
                FullName = "Second Admin", PasswordHash = admin.PasswordHash, IsActive = true, CreatedAt = DateTime.UtcNow
            };
            setup.Users.Add(second);
            await setup.SaveChangesAsync();
        }
        var results = await Task.WhenAll(
            super.PatchAsync($"/api/User/{admin.UserId}/deactivate", null),
            super.PatchAsync($"/api/User/{second.UserId}/deactivate", null));
        Assert.Single(results, item => item.StatusCode == HttpStatusCode.OK);
        Assert.Single(results, item => item.StatusCode == HttpStatusCode.Conflict);
        await using var verify = fixture.CreateDbContext();
        Assert.Equal(1, await verify.Users.CountAsync(item =>
            item.TenantId == admin.TenantId && item.RoleId == admin.RoleId && item.IsActive));
    }

    [Fact]
    public async Task Cross_tenant_bootstrap_is_limited_to_first_admin_and_actor_authority()
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var super = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-a"]);
        using var admin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        var targetTenant = fixture.Data.TenantB.TenantId;
        var adminRole = fixture.Data.Users["admin-a"].RoleId;
        object Request(string username, long roleId) => new
        {
            TenantId = targetTenant, Username = username, Password = TestDataSeeder.Password,
            FullName = "Bootstrap Admin", RoleId = roleId
        };
        Assert.Equal(HttpStatusCode.Forbidden,
            (await admin.PostAsJsonAsync("/api/User", Request("not-super", adminRole))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await super.PostAsJsonAsync("/api/User",
                Request("not-admin", fixture.Data.Users["student-a"].RoleId))).StatusCode);
        await using (var setup = fixture.CreateDbContext())
        {
            setup.RolePermissionGrants.Add(new RolePermissionGrant
            {
                RoleId = adminRole, TenantId = targetTenant, PermissionCode = "extra.permission"
            });
            await setup.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Forbidden,
            (await super.PostAsJsonAsync("/api/User", Request("over-authority", adminRole))).StatusCode);
        await using (var setup = fixture.CreateDbContext())
        {
            setup.RolePermissionGrants.Add(new RolePermissionGrant
            {
                RoleId = fixture.Data.Users["superadmin-a"].RoleId,
                TenantId = fixture.Data.TenantA.TenantId, PermissionCode = "extra.permission"
            });
            await setup.SaveChangesAsync();
        }
        var results = await Task.WhenAll(
            super.PostAsJsonAsync("/api/User", Request("bootstrap-one", adminRole)),
            super.PostAsJsonAsync("/api/User", Request("bootstrap-two", adminRole)));
        Assert.Single(results, item => item.StatusCode == HttpStatusCode.OK);
        Assert.Single(results, item => item.StatusCode == HttpStatusCode.Conflict);
        await using var verify = fixture.CreateDbContextForTenant(targetTenant);
        var created = await verify.Users.SingleAsync(item => item.TenantId == targetTenant && item.RoleId == adminRole);
        Assert.True(await verify.AuditLogs.AnyAsync(item => item.TenantId == targetTenant &&
            item.UserId == fixture.Data.Users["superadmin-a"].UserId &&
            item.ActionName == "CreateUserRole" && item.EntityId == created.UserId));
    }

    [Fact]
    public async Task Runtime_database_writes_are_limited_to_current_tenant_custom_roles()
    {
        await fixture.ResetAndSeedAsync();
        SystemRole a;
        SystemRole b;
        await using (var setup = fixture.CreateDbContext())
        {
            a = new SystemRole { TenantId = fixture.Data.TenantA.TenantId, RoleCode = "RLS_A",
                RoleName = "A", CreatedAt = DateTime.UtcNow };
            b = new SystemRole { TenantId = fixture.Data.TenantB.TenantId, RoleCode = "RLS_B",
                RoleName = "B", CreatedAt = DateTime.UtcNow };
            setup.SystemRoles.AddRange(a, b);
            await setup.SaveChangesAsync();
            setup.RolePermissionGrants.AddRange(
                new RolePermissionGrant { TenantId = a.TenantId, RoleId = a.RoleId, PermissionCode = "test.rls" },
                new RolePermissionGrant { TenantId = b.TenantId, RoleId = b.RoleId, PermissionCode = "test.rls" });
            await setup.SaveChangesAsync();
        }

        await using var connection = new NpgsqlConnection(fixture.RuntimeConnectionString);
        await connection.OpenAsync();
        await using (var transaction = await connection.BeginTransactionAsync())
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = $"SELECT set_config('app.tenant_id', '{a.TenantId}', true)";
            await command.ExecuteNonQueryAsync();
            command.CommandText = $"UPDATE public.system_roles SET \"RoleName\" = 'changed' WHERE \"RoleId\" = {b.RoleId}";
            Assert.Equal(0, await command.ExecuteNonQueryAsync());
            command.CommandText = $"UPDATE public.system_roles SET \"RoleName\" = 'changed' WHERE \"RoleId\" = {fixture.Data.Users["admin-a"].RoleId}";
            Assert.Equal(0, await command.ExecuteNonQueryAsync());
            command.CommandText = $"UPDATE public.system_roles SET \"RoleName\" = 'changed' WHERE \"RoleId\" = {a.RoleId}";
            Assert.Equal(1, await command.ExecuteNonQueryAsync());
            command.CommandText = $"INSERT INTO public.\"RolePermissionGrants\" (\"TenantId\", \"RoleId\", \"PermissionCode\") VALUES ({a.TenantId}, {a.RoleId}, 'test.allowed')";
            Assert.Equal(1, await command.ExecuteNonQueryAsync());
            command.CommandText = $"INSERT INTO public.\"RolePermissionGrants\" (\"TenantId\", \"RoleId\", \"PermissionCode\") VALUES ({a.TenantId}, {fixture.Data.Users["superadmin-a"].RoleId}, 'test.bootstrap')";
            Assert.Equal(1, await command.ExecuteNonQueryAsync());
            command.CommandText = $"DELETE FROM public.\"RolePermissionGrants\" WHERE \"RoleId\" = {b.RoleId}";
            Assert.Equal(0, await command.ExecuteNonQueryAsync());
            command.CommandText = $"DELETE FROM public.\"RolePermissionGrants\" WHERE \"TenantId\" IS NULL AND \"RoleId\" = {fixture.Data.Users["admin-a"].RoleId}";
            Assert.Equal(0, await command.ExecuteNonQueryAsync());
            command.CommandText = $"DELETE FROM public.\"RolePermissionGrants\" WHERE \"RoleId\" = {a.RoleId}";
            Assert.Equal(2, await command.ExecuteNonQueryAsync());
            await transaction.RollbackAsync();
        }
        foreach (var (tenant, role) in new[] { (b.TenantId, b.RoleId), (a.TenantId, b.RoleId) })
        {
            await using var transaction = await connection.BeginTransactionAsync();
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = $"SELECT set_config('app.tenant_id', '{a.TenantId}', true)";
            await command.ExecuteNonQueryAsync();
            command.CommandText = $"INSERT INTO public.\"RolePermissionGrants\" (\"TenantId\", \"RoleId\", \"PermissionCode\") VALUES ({tenant}, {role}, 'test.denied')";
            var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
            await transaction.RollbackAsync();
        }
    }

    [Fact]
    public async Task Audit_failure_rolls_back_a_permission_grant()
    {
        await fixture.ResetAndSeedAsync();
        var failure = new AuditFailureInterceptor();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var configured = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<HostelDbContext>();
                services.RemoveAll<DbContextOptions<HostelDbContext>>();
                services.AddDbContext<HostelDbContext>(options =>
                    options.UseNpgsql(fixture.ConnectionString).AddInterceptors(failure));
            }));
        using var client = configured.CreateClient();
        var token = await TestJwtTokenFactory.CreateAccessTokenAsync(configured.Services, fixture.Data.Users["admin-a"]);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var role = await CreateRoleAsync(client, "ROLLBACK_ROLE");
        failure.Arm();
        Assert.Equal(HttpStatusCode.InternalServerError,
            (await client.PutAsync($"/api/rbac/roles/{role.RoleId}/permissions/{PermissionCodes.ReadFinancialReports}", null)).StatusCode);
        await using var verify = fixture.CreateDbContext();
        Assert.False(await verify.RolePermissionGrants.AnyAsync(item =>
            item.RoleId == role.RoleId && item.PermissionCode == PermissionCodes.ReadFinancialReports));
    }

    private static async Task<SystemRole> CreateRoleAsync(HttpClient client, string code)
    {
        var response = await client.PostAsJsonAsync("/api/rbac/roles",
            new CreateRoleRequest { RoleCode = code, RoleName = code });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var role = await response.Content.ReadFromJsonAsync<SystemRole>();
        Assert.NotNull(role);
        return role;
    }

    private sealed class AuditFailureInterceptor : DbCommandInterceptor
    {
        private int _armed;
        public void Arm() => Interlocked.Exchange(ref _armed, 1);
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("INSERT INTO \"AuditLogs\"", StringComparison.OrdinalIgnoreCase) &&
                Interlocked.CompareExchange(ref _armed, 0, 1) == 1)
            {
                throw new InvalidOperationException("Injected audit write failure.");
            }
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
