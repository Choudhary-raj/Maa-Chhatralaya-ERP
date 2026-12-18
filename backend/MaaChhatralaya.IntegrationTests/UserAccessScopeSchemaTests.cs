using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Configurations;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// The UserAccessScopes table holds only valid, same-tenant scopes and never loses history.
/// Schema only: nothing in the application reads or enforces scopes yet.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class UserAccessScopeSchemaTests(PostgresFixture fixture)
{
    private const string Migration = "AddUserAccessScopes";
    private const string RoleRefused = "cannot hold an access scope";
    private const string HistoryRefused = "can only be revoked";

    [Fact]
    public async Task The_runtime_role_can_grant_and_revoke_scopes_for_eligible_roles()
    {
        var s = await SetUpAsync();
        var custom = await AddCustomRoleUserAsync(s.TenantA, "FLOOR_WARDEN");

        var hostelScope = await InsertAsync(fixture.RuntimeConnectionString, s.TenantA, s.Warden, hostel: s.HostelA);
        await InsertAsync(fixture.RuntimeConnectionString, s.TenantA, s.Accountant, branch: s.BranchA);
        await InsertAsync(fixture.RuntimeConnectionString, s.TenantA, custom, branch: s.BranchA);

        await RevokeAsync(fixture.RuntimeConnectionString, hostelScope, s.Admin.UserId);

        Assert.Equal(3L, await CountAsync("SELECT count(*) FROM \"UserAccessScopes\""));
        Assert.Equal(1L, await CountAsync(
            "SELECT count(*) FROM \"UserAccessScopes\" WHERE \"RevokedAtUtc\" IS NOT NULL AND \"RevokedByUserId\" IS NOT NULL"));
    }

    [Fact]
    public async Task Another_tenants_user_hostel_branch_or_granter_is_rejected()
    {
        var s = await SetUpAsync();
        var hostelB = await fixture.LinkBranchToHostelAsync(s.TenantB, s.BranchB);
        var userB = fixture.Data.Users["superadmin-b"].UserId;

        var attempts = new Func<Task>[]
        {
            () => InsertAsync(fixture.ConnectionString, s.TenantA, s.Warden, hostel: hostelB),
            () => InsertAsync(fixture.ConnectionString, s.TenantA, s.Warden, branch: s.BranchB),
            () => InsertAsync(fixture.ConnectionString, s.TenantA, s.Warden, branch: s.BranchA, grantedBy: userB),
            // The row claims tenant B, but the user, the role's tenant check and the branch are tenant A's.
            () => InsertAsync(fixture.ConnectionString, s.TenantB, s.Warden, branch: s.BranchA)
        };
        foreach (var attempt in attempts)
        {
            var refused = await Assert.ThrowsAsync<PostgresException>(attempt);
            Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, refused.SqlState);
        }

        var revoked = await InsertAsync(fixture.ConnectionString, s.TenantA, s.Warden, branch: s.BranchA);
        var foreignRevoker = await Assert.ThrowsAsync<PostgresException>(
            () => RevokeAsync(fixture.ConnectionString, revoked, userB));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, foreignRevoker.SqlState);

        Assert.Equal(1L, await CountAsync("SELECT count(*) FROM \"UserAccessScopes\""));
    }

    [Theory]
    [InlineData("admin-a")]
    [InlineData("superadmin-a")]
    [InlineData("student-a")]
    public async Task Owner_and_student_roles_cannot_hold_a_scope(string username)
    {
        var s = await SetUpAsync();
        var user = fixture.Data.Users[username];

        foreach (var connection in new[] { fixture.RuntimeConnectionString, fixture.ConnectionString })
        {
            var refused = await Assert.ThrowsAsync<PostgresException>(() =>
                InsertAsync(connection, s.TenantA, user, branch: s.BranchA));
            Assert.Equal(PostgresErrorCodes.CheckViolation, refused.SqlState);
            Assert.Contains(RoleRefused, refused.MessageText);
        }

        Assert.Equal(0L, await CountAsync("SELECT count(*) FROM \"UserAccessScopes\""));
    }

    [Fact]
    public async Task Another_tenants_custom_role_and_a_global_custom_role_are_rejected()
    {
        var s = await SetUpAsync();
        var foreignRole = await AddRoleAsync(s.TenantB, "B_ROLE", isSystem: false);
        var globalNonSystem = await AddRoleAsync(null, "LOOSE_ROLE", isSystem: false);
        var globalUnknown = await AddRoleAsync(null, "GUARD", isSystem: true);

        foreach (var roleId in new[] { foreignRole, globalNonSystem, globalUnknown })
        {
            var refused = await Assert.ThrowsAsync<PostgresException>(() =>
                InsertAsync(fixture.ConnectionString, s.TenantA, s.Warden, branch: s.BranchA, roleId: roleId));
            Assert.Equal(PostgresErrorCodes.CheckViolation, refused.SqlState);
            Assert.Contains(RoleRefused, refused.MessageText);
        }

        Assert.Equal(0L, await CountAsync("SELECT count(*) FROM \"UserAccessScopes\""));
    }

    [Fact]
    public async Task A_scope_needs_exactly_one_target()
    {
        var s = await SetUpAsync();

        foreach (var (hostel, branch) in new (long?, long?)[] { (null, null), (s.HostelA, s.BranchA) })
        {
            var refused = await Assert.ThrowsAsync<PostgresException>(() =>
                InsertAsync(fixture.ConnectionString, s.TenantA, s.Warden, hostel: hostel, branch: branch));
            Assert.Equal(PostgresErrorCodes.CheckViolation, refused.SqlState);
            Assert.Equal(UserAccessScopeConfiguration.ExactlyOneTargetCheck, refused.ConstraintName);
        }
    }

    [Fact]
    public async Task Duplicate_active_scopes_are_rejected_but_a_revoked_scope_can_be_granted_again()
    {
        var s = await SetUpAsync();
        var hostelScope = await InsertAsync(fixture.RuntimeConnectionString, s.TenantA, s.Warden, hostel: s.HostelA);
        var branchScope = await InsertAsync(fixture.RuntimeConnectionString, s.TenantA, s.Warden, branch: s.BranchA);

        foreach (var (hostel, branch, index) in new (long?, long?, string)[]
        {
            (s.HostelA, null, UserAccessScopeConfiguration.ActiveHostelIndex),
            (null, s.BranchA, UserAccessScopeConfiguration.ActiveBranchIndex)
        })
        {
            var refused = await Assert.ThrowsAsync<PostgresException>(() =>
                InsertAsync(fixture.RuntimeConnectionString, s.TenantA, s.Warden, hostel: hostel, branch: branch));
            Assert.Equal(PostgresErrorCodes.UniqueViolation, refused.SqlState);
            Assert.Equal(index, refused.ConstraintName);
        }

        await RevokeAsync(fixture.RuntimeConnectionString, hostelScope, s.Admin.UserId);
        await RevokeAsync(fixture.RuntimeConnectionString, branchScope, s.Admin.UserId);
        await InsertAsync(fixture.RuntimeConnectionString, s.TenantA, s.Warden, hostel: s.HostelA);
        await InsertAsync(fixture.RuntimeConnectionString, s.TenantA, s.Warden, branch: s.BranchA);

        Assert.Equal(4L, await CountAsync("SELECT count(*) FROM \"UserAccessScopes\""));
        Assert.Equal(2L, await CountAsync("SELECT count(*) FROM \"UserAccessScopes\" WHERE \"RevokedAtUtc\" IS NULL"));
    }

    [Fact]
    public async Task History_cannot_be_deleted_rewritten_or_revoked_twice_even_by_the_owner()
    {
        var s = await SetUpAsync();
        var id = await InsertAsync(fixture.ConnectionString, s.TenantA, s.Warden, branch: s.BranchA);
        var before = await RowTextAsync(id);

        foreach (var sql in new[]
        {
            $"DELETE FROM \"UserAccessScopes\" WHERE \"UserAccessScopeId\" = {id}",
            $"UPDATE \"UserAccessScopes\" SET \"BranchId\" = NULL, \"HostelId\" = {s.HostelA} WHERE \"UserAccessScopeId\" = {id}",
            $"UPDATE \"UserAccessScopes\" SET \"GrantedAtUtc\" = now() - interval '1 day' WHERE \"UserAccessScopeId\" = {id}"
        })
        {
            var refused = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(fixture.ConnectionString, sql));
            Assert.Equal(PostgresErrorCodes.RestrictViolation, refused.SqlState);
        }

        // A revocation that also changes the target is refused as a whole.
        var mixed = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(fixture.ConnectionString, $"""
            UPDATE "UserAccessScopes" SET "RevokedAtUtc" = now(), "RevokedByUserId" = {s.Admin.UserId},
                "RoleId" = {s.Accountant.RoleId} WHERE "UserAccessScopeId" = {id}
            """));
        Assert.Contains(HistoryRefused, mixed.MessageText);
        Assert.Equal(before, await RowTextAsync(id));

        await RevokeAsync(fixture.ConnectionString, id, s.Admin.UserId);
        var revoked = await RowTextAsync(id);
        var twice = await Assert.ThrowsAsync<PostgresException>(() =>
            RevokeAsync(fixture.ConnectionString, id, s.Warden.UserId));
        Assert.Contains(HistoryRefused, twice.MessageText);
        var unrevoke = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(fixture.ConnectionString,
            $"UPDATE \"UserAccessScopes\" SET \"RevokedAtUtc\" = NULL, \"RevokedByUserId\" = NULL WHERE \"UserAccessScopeId\" = {id}"));
        Assert.Contains(HistoryRefused, unrevoke.MessageText);
        Assert.Equal(revoked, await RowTextAsync(id));
    }

    [Fact]
    public async Task The_runtime_role_may_only_insert_read_and_set_the_revocation_columns()
    {
        var s = await SetUpAsync();
        var id = await InsertAsync(fixture.RuntimeConnectionString, s.TenantA, s.Warden, branch: s.BranchA);

        foreach (var sql in new[]
        {
            $"DELETE FROM \"UserAccessScopes\" WHERE \"UserAccessScopeId\" = {id}",
            $"UPDATE \"UserAccessScopes\" SET \"BranchId\" = {s.BranchA} WHERE \"UserAccessScopeId\" = {id}",
            "TRUNCATE \"UserAccessScopes\""
        })
        {
            var refused = await Assert.ThrowsAsync<PostgresException>(() =>
                ExecuteAsync(fixture.RuntimeConnectionString, sql));
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, refused.SqlState);
        }

        Assert.Equal(1L, await CountAsync("SELECT count(*) FROM \"UserAccessScopes\""));
    }

    [Fact]
    public async Task A_revocation_must_be_complete_and_not_precede_the_grant()
    {
        var s = await SetUpAsync();
        var id = await InsertAsync(fixture.ConnectionString, s.TenantA, s.Warden, branch: s.BranchA);

        foreach (var set in new[]
        {
            "\"RevokedAtUtc\" = now()",
            $"\"RevokedByUserId\" = {s.Admin.UserId}, \"RevokedAtUtc\" = TIMESTAMPTZ '2000-01-01T00:00:00Z'"
        })
        {
            var refused = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(fixture.ConnectionString,
                $"UPDATE \"UserAccessScopes\" SET {set} WHERE \"UserAccessScopeId\" = {id}"));
            Assert.Equal(PostgresErrorCodes.CheckViolation, refused.SqlState);
            Assert.Equal(UserAccessScopeConfiguration.RevocationCheck, refused.ConstraintName);
        }

        Assert.Equal(0L, await CountAsync("SELECT count(*) FROM \"UserAccessScopes\" WHERE \"RevokedAtUtc\" IS NOT NULL"));
    }

    [Fact]
    public async Task A_hostel_scope_covers_a_branch_added_later()
    {
        var s = await SetUpAsync();
        await InsertAsync(fixture.ConnectionString, s.TenantA, s.Warden, hostel: s.HostelA);
        await using (var context = fixture.CreateDbContextForTenant(s.TenantA))
        {
            context.Branches.Add(new Branch
            {
                TenantId = s.TenantA, HostelId = s.HostelA, BranchCode = "LATER", BranchName = "Later",
                IsActive = true, CreatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        // Scopes store only the Hostel; its Branches are resolved when the scope is read.
        Assert.Equal(2L, await CountAsync($"""
            SELECT count(DISTINCT b."BranchId")
            FROM "UserAccessScopes" AS s
            JOIN branches AS b ON b."TenantId" = s."TenantId"
                AND (b."BranchId" = s."BranchId" OR b."HostelId" = s."HostelId")
            WHERE s."UserId" = {s.Warden.UserId} AND s."RevokedAtUtc" IS NULL
            """));
    }

    [Fact]
    public async Task A_role_or_user_that_has_scopes_cannot_be_deleted()
    {
        var s = await SetUpAsync();
        var custom = await AddCustomRoleUserAsync(s.TenantA, "NIGHT_WARDEN");
        await InsertAsync(fixture.ConnectionString, s.TenantA, custom, branch: s.BranchA);

        foreach (var sql in new[]
        {
            $"DELETE FROM users WHERE \"UserId\" = {custom.UserId}",
            $"DELETE FROM system_roles WHERE \"RoleId\" = {custom.RoleId}"
        })
        {
            var refused = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(fixture.ConnectionString, sql));
            Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, refused.SqlState);
        }

        Assert.Equal(1L, await CountAsync("SELECT count(*) FROM \"UserAccessScopes\""));
    }

    [Fact]
    public async Task Migration_preserves_existing_data_and_never_discards_scope_history()
    {
        var databaseName = $"user_access_scopes_{Guid.NewGuid():N}";
        await ExecuteAsync(fixture.ConnectionString, $"CREATE DATABASE {databaseName}");
        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            Database = databaseName, Pooling = false
        }.ConnectionString;
        const string fingerprint = """
            SELECT concat_ws('|',
                (SELECT md5(coalesce(string_agg(t::text, ',' ORDER BY t."TenantId"), '')) FROM tenants t),
                (SELECT md5(coalesce(string_agg(r::text, ',' ORDER BY r."RoleId"), '')) FROM system_roles r),
                (SELECT md5(coalesce(string_agg(u::text, ',' ORDER BY u."UserId"), '')) FROM users u),
                (SELECT md5(coalesce(string_agg(h::text, ',' ORDER BY h."HostelId"), '')) FROM "Hostels" h),
                (SELECT md5(coalesce(string_agg(b::text, ',' ORDER BY b."BranchId"), '')) FROM branches b),
                (SELECT md5(coalesce(string_agg(g::text, ',' ORDER BY g."Id"), '')) FROM "RolePermissionGrants" g))
            """;
        try
        {
            await using var context = new HostelDbContext(
                new DbContextOptionsBuilder<HostelDbContext>().UseNpgsql(connectionString).Options);
            var migrator = context.GetService<IMigrator>();
            var all = context.Database.GetMigrations().ToList();
            var current = Assert.Single(all, id => id.EndsWith("_" + Migration, StringComparison.Ordinal));
            var previous = all[all.IndexOf(current) - 1];
            await migrator.MigrateAsync(previous);
            await ExecuteAsync(connectionString, """
                INSERT INTO tenants ("TenantCode", "OrganizationName", "BusinessMode", "FlatModeEnabled",
                    "IsActive", "CreatedAt", "UpdatedAt")
                VALUES ('ONE', 'One', 'Hostel', FALSE, TRUE, now(), now());
                INSERT INTO system_roles ("TenantId", "RoleCode", "RoleName", "Permissions", "IsSystemRole", "CreatedAt")
                VALUES (NULL, 'WARDEN', 'Warden', '{}', TRUE, now());
                INSERT INTO users ("TenantId", "Username", "FullName", "PasswordHash", "RoleId", "IsActive", "CreatedAt")
                SELECT t."TenantId", r."RoleCode", 'User', 'x', r."RoleId", TRUE, now()
                FROM tenants t CROSS JOIN system_roles r WHERE r."RoleCode" IN ('ADMIN', 'WARDEN');
                INSERT INTO "Hostels" ("TenantId", "HostelName", "HostelCode", "Address", "IsActive", "CreatedAt")
                SELECT "TenantId", 'Hostel', 'H1', 'x', TRUE, now() FROM tenants;
                INSERT INTO branches ("TenantId", "HostelId", "IsMainBranch", "BranchCode", "BranchName", "IsActive", "CreatedAt")
                SELECT "TenantId", "HostelId", TRUE, 'MAIN', 'Main', TRUE, now() FROM "Hostels";
                """);
            var before = await ScalarTextAsync(connectionString, fingerprint);

            // Stop at this migration: later additive migrations have their own data checks.
            await migrator.MigrateAsync(current);

            Assert.Equal(before, await ScalarTextAsync(connectionString, fingerprint));
            Assert.Equal(2L, await CountAsync(connectionString, """
                SELECT count(*) FROM pg_trigger
                WHERE tgrelid = 'public."UserAccessScopes"'::regclass AND NOT tgisinternal
                """));
            Assert.Equal("INSERT,SELECT", await ScalarTextAsync(connectionString, """
                SELECT string_agg(privilege_type, ',' ORDER BY privilege_type)
                FROM information_schema.role_table_grants
                WHERE table_name = 'UserAccessScopes' AND grantee = 'maa_chhatralaya_app'
                """));
            Assert.Equal("RevokedAtUtc,RevokedByUserId", await ScalarTextAsync(connectionString, """
                SELECT string_agg(column_name, ',' ORDER BY column_name)
                FROM information_schema.column_privileges
                WHERE table_name = 'UserAccessScopes' AND grantee = 'maa_chhatralaya_app'
                  AND privilege_type = 'UPDATE'
                """));

            // With no scopes the change can be undone, leaving existing data as it was, and reapplied.
            await migrator.MigrateAsync(previous);
            Assert.Equal(0L, await CountAsync(connectionString,
                "SELECT count(*) FROM pg_proc WHERE proname IN ('reject_ineligible_access_scope_role', 'protect_user_access_scope_history')"));
            Assert.Equal(before, await ScalarTextAsync(connectionString, fingerprint));
            await migrator.MigrateAsync(current);

            await ExecuteAsync(connectionString, """
                INSERT INTO "UserAccessScopes" ("TenantId", "UserId", "RoleId", "BranchId", "GrantedByUserId", "GrantedAtUtc")
                SELECT w."TenantId", w."UserId", w."RoleId", b."BranchId", a."UserId", now()
                FROM users w
                JOIN users a ON a."TenantId" = w."TenantId" AND a."Username" = 'ADMIN'
                JOIN branches b ON b."TenantId" = w."TenantId"
                WHERE w."Username" = 'WARDEN'
                """);
            var refused = await Assert.ThrowsAsync<PostgresException>(() => migrator.MigrateAsync(previous));
            Assert.Contains("destroy delegation history", refused.MessageText);
            Assert.Equal(1L, await CountAsync(connectionString, "SELECT count(*) FROM \"UserAccessScopes\""));
            Assert.Equal(current, (await context.Database.GetAppliedMigrationsAsync()).Last());
        }
        finally
        {
            await ExecuteAsync(fixture.ConnectionString, $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)");
        }
    }

    private sealed record Setup(
        long TenantA, long TenantB, long BranchA, long BranchB, long HostelA,
        User Warden, User Accountant, User Admin);

    private async Task<Setup> SetUpAsync()
    {
        await fixture.ResetAndSeedAsync();
        var data = fixture.Data;
        var tenantA = data.TenantA.TenantId;
        var hostelA = await fixture.LinkBranchToHostelAsync(tenantA, data.StudentA.BranchId);
        return new Setup(
            tenantA, data.TenantB.TenantId, data.StudentA.BranchId, data.StudentB.BranchId, hostelA,
            data.Users["warden-a"], data.Users["accountant-a"], data.Users["admin-a"]);
    }

    private async Task<long> AddRoleAsync(long? tenantId, string code, bool isSystem)
    {
        await using var context = fixture.CreateDbContext();
        var role = new SystemRole
        {
            TenantId = tenantId, RoleCode = code, RoleName = code, IsSystemRole = isSystem, CreatedAt = DateTime.UtcNow
        };
        context.SystemRoles.Add(role);
        await context.SaveChangesAsync();
        return role.RoleId;
    }

    private async Task<User> AddCustomRoleUserAsync(long tenantId, string code)
    {
        var roleId = await AddRoleAsync(tenantId, code, isSystem: false);
        await using var context = fixture.CreateDbContextForTenant(tenantId);
        var user = new User
        {
            TenantId = tenantId, Username = code.ToLowerInvariant(), FullName = code, PasswordHash = "x",
            RoleId = roleId, IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }

    /// <summary>Inserts a scope for the user's own role unless another role is given.</summary>
    private async Task<long> InsertAsync(
        string connectionString, long tenantId, User user,
        long? hostel = null, long? branch = null, long? grantedBy = null, long? roleId = null)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("""
            INSERT INTO "UserAccessScopes"
                ("TenantId", "UserId", "RoleId", "HostelId", "BranchId", "GrantedByUserId", "GrantedAtUtc")
            VALUES (@tenant, @user, @role, @hostel, @branch, @grantedBy, now())
            RETURNING "UserAccessScopeId"
            """, connection);
        command.Parameters.AddWithValue("tenant", tenantId);
        command.Parameters.AddWithValue("user", user.UserId);
        command.Parameters.AddWithValue("role", roleId ?? user.RoleId);
        command.Parameters.AddWithValue("hostel", (object?)hostel ?? DBNull.Value);
        command.Parameters.AddWithValue("branch", (object?)branch ?? DBNull.Value);
        command.Parameters.AddWithValue("grantedBy", grantedBy ?? fixture.Data.Users["admin-a"].UserId);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    private static Task RevokeAsync(string connectionString, long id, long revokedBy) =>
        ExecuteAsync(connectionString, $"""
            UPDATE "UserAccessScopes" SET "RevokedAtUtc" = now(), "RevokedByUserId" = {revokedBy}
            WHERE "UserAccessScopeId" = {id}
            """);

    private Task<string> RowTextAsync(long id) =>
        ScalarTextAsync(fixture.ConnectionString,
            $"SELECT s::text FROM \"UserAccessScopes\" s WHERE \"UserAccessScopeId\" = {id}");

    private Task<long> CountAsync(string sql) => CountAsync(fixture.ConnectionString, sql);

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<long> CountAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    private static async Task<string> ScalarTextAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (string)(await command.ExecuteScalarAsync())!;
    }
}
