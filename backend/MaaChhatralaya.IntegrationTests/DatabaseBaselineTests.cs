using System.Text.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class DatabaseBaselineTests
{
    private const string VerificationSchema = "s0_04_verification";
    private readonly PostgresFixture _fixture;

    public DatabaseBaselineTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Migration_roles_and_enum_catalog_match_the_baseline_manifest()
    {
        await using (var migrator = new NpgsqlConnection(_fixture.MigrationConnectionString))
        {
            await migrator.OpenAsync();
            Assert.Equal(
                "maa_chhatralaya_migrator",
                await ExecuteScalarAsync<string>(
                    migrator,
                    null,
                    "SELECT current_user;"));

            Assert.True(await ExecuteScalarAsync<bool>(
                migrator,
                null,
                """
                SELECT EXISTS (
                    SELECT 1
                    FROM "__EFMigrationsHistory"
                    WHERE "MigrationId" = '20261211155730_AddS004DatabaseBaseline');
                """));
        }

        await using var runtime = new NpgsqlConnection(_fixture.RuntimeConnectionString);
        await runtime.OpenAsync();
        Assert.Equal(
            "maa_chhatralaya_app",
            await ExecuteScalarAsync<string>(runtime, null, "SELECT current_user;"));

        var runtimePrivilegesAreRestricted = await ExecuteScalarAsync<bool>(
            runtime,
            null,
            """
            SELECT r.rolcanlogin
                AND NOT r.rolsuper
                AND NOT r.rolcreatedb
                AND NOT r.rolcreaterole
                AND NOT r.rolinherit
                AND NOT r.rolreplication
                AND NOT r.rolbypassrls
                AND NOT has_schema_privilege(current_user, 'public', 'CREATE')
                AND NOT EXISTS (
                    SELECT 1
                    FROM pg_catalog.pg_auth_members AS membership
                    WHERE membership.member = r.oid)
                AND NOT EXISTS (
                    SELECT 1
                    FROM pg_catalog.pg_class AS owned
                    WHERE owned.relowner = r.oid)
                AND NOT EXISTS (
                    SELECT 1
                    FROM pg_catalog.pg_class AS relation
                    JOIN pg_catalog.pg_namespace AS schema
                        ON schema.oid = relation.relnamespace
                    WHERE schema.nspname = 'public'
                      AND relation.relkind IN ('r', 'p', 'v', 'm', 'f')
                      AND (
                          has_table_privilege(
                              current_user,
                              relation.oid,
                              'DELETE')
                          OR has_table_privilege(
                              current_user,
                              relation.oid,
                              'TRUNCATE')))
            FROM pg_catalog.pg_roles AS r
            WHERE r.rolname = current_user;
            """);
        Assert.True(runtimePrivilegesAreRestricted);

        await using (var setup = new NpgsqlConnection(_fixture.ConnectionString))
        {
            await setup.OpenAsync();
            var bothRolesAreRestricted = await ExecuteScalarAsync<bool>(
                setup,
                null,
                """
                SELECT count(*) = 2
                FROM pg_catalog.pg_roles AS r
                WHERE r.rolname IN (
                    'maa_chhatralaya_app',
                    'maa_chhatralaya_migrator')
                  AND r.rolcanlogin
                  AND NOT r.rolsuper
                  AND NOT r.rolcreatedb
                  AND NOT r.rolcreaterole
                  AND NOT r.rolbypassrls
                  AND NOT r.rolinherit
                  AND NOT r.rolreplication
                  AND NOT EXISTS (
                      SELECT 1
                      FROM pg_catalog.pg_auth_members AS membership
                      WHERE membership.member = r.oid);
                """);
            Assert.True(bothRolesAreRestricted);
        }

        var manifestPath = Path.Combine(
            AppContext.BaseDirectory,
            "S0-04_ENUM_MANIFEST.json");
        using var manifestDocument = JsonDocument.Parse(
            await File.ReadAllTextAsync(manifestPath));
        var manifestRoot = manifestDocument.RootElement;
        var manifestSchema = manifestRoot.GetProperty("schema").GetString();
        var enumTypes = manifestRoot
            .GetProperty("types")
            .EnumerateArray()
            .Select(type => new EnumType(
                type.GetProperty("name").GetString()!,
                type.GetProperty("labels")
                    .EnumerateArray()
                    .Select(label => label.GetString()!)
                    .ToArray()))
            .ToList();
        Assert.Equal("public", manifestSchema);
        Assert.Equal(35, enumTypes.Count);

        var extensionSchema = await ExecuteScalarAsync<string>(
            runtime,
            null,
            """
            SELECT n.nspname
            FROM pg_catalog.pg_extension AS e
            JOIN pg_catalog.pg_namespace AS n
                ON n.oid = e.extnamespace
            WHERE e.extname = 'btree_gist';
            """);
        Assert.Equal("public", extensionSchema);

        foreach (var enumType in enumTypes)
        {
            var actualLabels = new List<string>();
            await using var command = new NpgsqlCommand(
                """
                SELECT e.enumlabel::text
                FROM pg_catalog.pg_enum AS e
                JOIN pg_catalog.pg_type AS t
                    ON t.oid = e.enumtypid
                JOIN pg_catalog.pg_namespace AS n
                    ON n.oid = t.typnamespace
                WHERE n.nspname = @schema
                  AND t.typname = @type_name
                ORDER BY e.enumsortorder;
                """,
                runtime);
            command.Parameters.AddWithValue("schema", manifestSchema!);
            command.Parameters.AddWithValue("type_name", enumType.Name);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                actualLabels.Add(reader.GetString(0));
            }

            Assert.Equal(enumType.Labels, actualLabels);
        }

        Assert.True(await ExecuteScalarAsync<bool>(
            runtime,
            null,
            "SELECT to_regprocedure('public.s0_04_increment_row_version()') IS NOT NULL;"));
        Assert.True(await ExecuteScalarAsync<bool>(
            runtime,
            null,
            "SELECT to_regprocedure('public.s0_04_reject_append_only_mutation()') IS NOT NULL;"));
    }

    [Fact]
    public async Task Unit_of_work_sets_tenant_context_locally_and_clears_it_after_commit_and_rollback()
    {
        await using var context = _fixture.CreateDbContext(_fixture.RuntimeConnectionString);
        await context.Database.OpenConnectionAsync();
        var unitOfWork = new UnitOfWork(context, new TestCurrentUserService(1001));

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            Assert.Equal("1001", await ReadTenantContextAsync(context));
        });

        Assert.Null(await ReadTenantContextAsync(context));

        foreach (var tenantId in new long[] { 0, -1 })
        {
            var noTenantWork =
                new UnitOfWork(context, new TestCurrentUserService(tenantId));

            await noTenantWork.ExecuteInTransactionAsync(async () =>
            {
                Assert.Null(await ReadTenantContextAsync(context));
            });

            Assert.Null(await ReadTenantContextAsync(context));
        }

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                Assert.Equal("1001", await ReadTenantContextAsync(context));
                throw new InvalidOperationException("Rollback verification.");
            }));

        Assert.Null(await ReadTenantContextAsync(context));
    }

    [Fact]
    public async Task Tenant_policy_row_version_and_append_only_contracts_hold_on_disposable_relations()
    {
        await CreateDisposableRelationsAsync();

        try
        {
            await VerifyRlsAsync();
            await VerifyForceRlsOwnerAsync();
            await VerifyRowVersionAsync();
            await VerifyAppendOnlyAsync();
        }
        finally
        {
            await DropDisposableRelationsAsync();
        }
    }

    private async Task CreateDisposableRelationsAsync()
    {
        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();

        await ExecuteNonQueryAsync(
            connection,
            null,
            $"""
            DROP SCHEMA IF EXISTS {VerificationSchema} CASCADE;
            CREATE SCHEMA {VerificationSchema} AUTHORIZATION postgres;
            GRANT USAGE ON SCHEMA {VerificationSchema} TO maa_chhatralaya_app;
            GRANT USAGE, CREATE ON SCHEMA {VerificationSchema}
                TO maa_chhatralaya_migrator;

            CREATE TABLE {VerificationSchema}.tenant_rows
            (
                id bigint PRIMARY KEY,
                tenant_id bigint NOT NULL,
                value text NOT NULL,
                row_version bigint NULL DEFAULT 1
            );

            CREATE TABLE {VerificationSchema}.append_only_rows
            (
                id bigint PRIMARY KEY,
                tenant_id bigint NOT NULL,
                payload text NOT NULL
            );

            INSERT INTO {VerificationSchema}.tenant_rows (id, tenant_id, value)
            VALUES (1, 1001, 'tenant one'), (2, 2002, 'tenant two');
            INSERT INTO {VerificationSchema}.tenant_rows
                (id, tenant_id, value, row_version)
            VALUES (3, 3003, 'null row version', NULL);

            ALTER TABLE {VerificationSchema}.append_only_rows
                ENABLE ROW LEVEL SECURITY;
            ALTER TABLE {VerificationSchema}.append_only_rows
                FORCE ROW LEVEL SECURITY;
            CREATE POLICY s0_04_append_tenant_isolation
                ON {VerificationSchema}.append_only_rows
                USING (
                    tenant_id =
                    NULLIF(current_setting('app.tenant_id', true), '')::bigint)
                WITH CHECK (
                    tenant_id =
                    NULLIF(current_setting('app.tenant_id', true), '')::bigint);

            CREATE TRIGGER s0_04_row_version
                BEFORE UPDATE ON {VerificationSchema}.tenant_rows
                FOR EACH ROW
                EXECUTE FUNCTION public.s0_04_increment_row_version();

            CREATE TRIGGER s0_04_append_only
                BEFORE UPDATE OR DELETE ON {VerificationSchema}.append_only_rows
                FOR EACH ROW
                EXECUTE FUNCTION public.s0_04_reject_append_only_mutation();

            GRANT SELECT, INSERT, UPDATE
                ON {VerificationSchema}.tenant_rows TO maa_chhatralaya_app;
            GRANT SELECT, INSERT
                ON {VerificationSchema}.append_only_rows TO maa_chhatralaya_app;
            """);

        var policyTemplate = await File.ReadAllTextAsync(
            Path.Combine(
                AppContext.BaseDirectory,
                "s0_04_rls_policy_template.sql"));
        await ExecuteNonQueryAsync(connection, null, policyTemplate);
    }

    private async Task VerifyRlsAsync()
    {
        await using var connection = new NpgsqlConnection(_fixture.RuntimeConnectionString);
        await connection.OpenAsync();

        await using (var transaction = await connection.BeginTransactionAsync())
        {
            var visibleRows = await ExecuteScalarAsync<long>(
                connection,
                transaction,
                $"SELECT count(*) FROM {VerificationSchema}.tenant_rows;");
            Assert.Equal(0, visibleRows);
            await transaction.RollbackAsync();
        }

        await using (var transaction = await connection.BeginTransactionAsync())
        {
            await SetTenantContextAsync(connection, transaction, 1001);
            var visibleId = await ExecuteScalarAsync<long>(
                connection,
                transaction,
                $"SELECT id FROM {VerificationSchema}.tenant_rows WHERE id = 1;");
            var visibleTenantId = await ExecuteScalarAsync<long>(
                connection,
                transaction,
                $"SELECT tenant_id FROM {VerificationSchema}.tenant_rows WHERE id = 1;");
            Assert.Equal(1, visibleId);
            Assert.Equal(1001, visibleTenantId);
            await transaction.CommitAsync();
        }

        await using (var transaction = await connection.BeginTransactionAsync())
        {
            await SetTenantContextAsync(connection, transaction, 2002);
            Assert.Null(await ExecuteNullableInt64Async(
                connection,
                transaction,
                $"SELECT id FROM {VerificationSchema}.tenant_rows WHERE id = 1;"));

            var affectedRows = await ExecuteNonQueryAsync(
                connection,
                transaction,
                $"""
                UPDATE {VerificationSchema}.tenant_rows
                SET value = 'unauthorized tenant update'
                WHERE id = 1;
                """);
            Assert.Equal(0, affectedRows);
            await transaction.RollbackAsync();
        }

        await using (var transaction = await connection.BeginTransactionAsync())
        {
            await SetTenantContextAsync(connection, transaction, 1001);
            await AssertPostgresErrorAsync(
                () => ExecuteNonQueryAsync(
                    connection,
                    transaction,
                    $"""
                    INSERT INTO {VerificationSchema}.tenant_rows
                        (id, tenant_id, value)
                    VALUES (4, 2002, 'foreign insert');
                    """),
                PostgresErrorCodes.InsufficientPrivilege);
            await transaction.RollbackAsync();
        }

        await using (var transaction = await connection.BeginTransactionAsync())
        {
            await SetTenantContextAsync(connection, transaction, 1001);
            await AssertPostgresErrorAsync(
                () => ExecuteNonQueryAsync(
                    connection,
                    transaction,
                    $"""
                    UPDATE {VerificationSchema}.tenant_rows
                    SET tenant_id = 2002
                    WHERE id = 1;
                    """),
                PostgresErrorCodes.InsufficientPrivilege);
            await transaction.RollbackAsync();
        }

        await using var setupConnection = new NpgsqlConnection(_fixture.ConnectionString);
        await setupConnection.OpenAsync();
        Assert.Equal(
            "tenant one",
            await ExecuteScalarAsync<string>(
                setupConnection,
                null,
                $"SELECT value FROM {VerificationSchema}.tenant_rows WHERE id = 1;"));
        Assert.Null(await ExecuteNullableInt64Async(
            setupConnection,
            null,
            $"SELECT id FROM {VerificationSchema}.tenant_rows WHERE id = 4;"));
        var forceRls = await ExecuteScalarAsync<bool>(
            setupConnection,
            null,
            """
            SELECT c.relrowsecurity AND c.relforcerowsecurity
            FROM pg_catalog.pg_class AS c
            JOIN pg_catalog.pg_namespace AS n
                ON n.oid = c.relnamespace
            WHERE n.nspname = 's0_04_verification'
              AND c.relname = 'tenant_rows';
            """);
        Assert.True(forceRls);
    }

    private async Task VerifyForceRlsOwnerAsync()
    {
        await using var owner = new NpgsqlConnection(_fixture.MigrationConnectionString);
        await owner.OpenAsync();
        Assert.Equal(
            "maa_chhatralaya_migrator",
            await ExecuteScalarAsync<string>(owner, null, "SELECT current_user;"));
        Assert.True(await ExecuteScalarAsync<bool>(
            owner,
            null,
            """
            SELECT NOT r.rolsuper AND NOT r.rolbypassrls
            FROM pg_catalog.pg_roles AS r
            WHERE r.rolname = current_user;
            """));

        await ExecuteNonQueryAsync(
            owner,
            null,
            $"""
            CREATE TABLE {VerificationSchema}.owner_rows
            (
                id bigint PRIMARY KEY,
                tenant_id bigint NOT NULL
            );
            INSERT INTO {VerificationSchema}.owner_rows (id, tenant_id)
            VALUES (1, 1001), (2, 2002);
            ALTER TABLE {VerificationSchema}.owner_rows
                ENABLE ROW LEVEL SECURITY;
            CREATE POLICY s0_04_owner_tenant_isolation
                ON {VerificationSchema}.owner_rows
                USING (
                    tenant_id =
                    NULLIF(current_setting('app.tenant_id', true), '')::bigint)
                WITH CHECK (
                    tenant_id =
                    NULLIF(current_setting('app.tenant_id', true), '')::bigint);
            """);

        await using (var transaction = await owner.BeginTransactionAsync())
        {
            await SetTenantContextAsync(owner, transaction, 1001);
            Assert.Equal(2, await ExecuteScalarAsync<long>(
                owner,
                transaction,
                $"SELECT count(*) FROM {VerificationSchema}.owner_rows;"));
            await transaction.CommitAsync();
        }

        await ExecuteNonQueryAsync(
            owner,
            null,
            $"ALTER TABLE {VerificationSchema}.owner_rows FORCE ROW LEVEL SECURITY;");

        await using (var transaction = await owner.BeginTransactionAsync())
        {
            await SetTenantContextAsync(owner, transaction, 1001);
            Assert.Equal(1, await ExecuteScalarAsync<long>(
                owner,
                transaction,
                $"SELECT count(*) FROM {VerificationSchema}.owner_rows;"));
            Assert.Equal(1001, await ExecuteScalarAsync<long>(
                owner,
                transaction,
                $"SELECT tenant_id FROM {VerificationSchema}.owner_rows WHERE id = 1;"));
            await transaction.CommitAsync();
        }

        Assert.True(await ExecuteScalarAsync<bool>(
            owner,
            null,
            $"""
            SELECT c.relrowsecurity
                AND c.relforcerowsecurity
                AND c.relowner = (
                    SELECT r.oid
                    FROM pg_catalog.pg_roles AS r
                    WHERE r.rolname = current_user)
            FROM pg_catalog.pg_class AS c
            JOIN pg_catalog.pg_namespace AS n
                ON n.oid = c.relnamespace
            WHERE n.nspname = '{VerificationSchema}'
              AND c.relname = 'owner_rows';
            """));
    }

    private async Task VerifyRowVersionAsync()
    {
        await using var connection = new NpgsqlConnection(_fixture.RuntimeConnectionString);
        await connection.OpenAsync();

        await using (var transaction = await connection.BeginTransactionAsync())
        {
            await SetTenantContextAsync(connection, transaction, 1001);
            var initialVersion = await ExecuteScalarAsync<long>(
                connection,
                transaction,
                $"SELECT row_version FROM {VerificationSchema}.tenant_rows WHERE id = 1;");
            Assert.Equal(1, initialVersion);
            await transaction.CommitAsync();
        }

        await using (var transaction = await connection.BeginTransactionAsync())
        {
            await SetTenantContextAsync(connection, transaction, 1001);
            await ExecuteNonQueryAsync(
                connection,
                transaction,
                $"UPDATE {VerificationSchema}.tenant_rows SET value = 'updated' WHERE id = 1;");
            var version = await ExecuteScalarAsync<long>(
                connection,
                transaction,
                $"SELECT row_version FROM {VerificationSchema}.tenant_rows WHERE id = 1;");
            Assert.Equal(2, version);
            await transaction.CommitAsync();
        }

        await using (var transaction = await connection.BeginTransactionAsync())
        {
            await SetTenantContextAsync(connection, transaction, 1001);
            await ExecuteNonQueryAsync(
                connection,
                transaction,
                $"UPDATE {VerificationSchema}.tenant_rows SET value = 'rolled back' WHERE id = 1;");
            var version = await ExecuteScalarAsync<long>(
                connection,
                transaction,
                $"SELECT row_version FROM {VerificationSchema}.tenant_rows WHERE id = 1;");
            Assert.Equal(3, version);
            await transaction.RollbackAsync();
        }

        await using var verifyConnection = new NpgsqlConnection(_fixture.RuntimeConnectionString);
        await verifyConnection.OpenAsync();
        await using var verifyTransaction = await verifyConnection.BeginTransactionAsync();
        await SetTenantContextAsync(verifyConnection, verifyTransaction, 1001);
        var storedVersion = await ExecuteScalarAsync<long>(
            verifyConnection,
            verifyTransaction,
            $"SELECT row_version FROM {VerificationSchema}.tenant_rows WHERE id = 1;");
        Assert.Equal(2, storedVersion);
        await verifyTransaction.CommitAsync();

        await using var nullVersionTransaction = await connection.BeginTransactionAsync();
        await SetTenantContextAsync(connection, nullVersionTransaction, 3003);
        Assert.Null(await ExecuteNullableInt64Async(
            connection,
            nullVersionTransaction,
            $"SELECT row_version FROM {VerificationSchema}.tenant_rows WHERE id = 3;"));
        await ExecuteNonQueryAsync(
            connection,
            nullVersionTransaction,
            $"UPDATE {VerificationSchema}.tenant_rows SET value = 'repaired' WHERE id = 3;");
        Assert.Equal(1, await ExecuteScalarAsync<long>(
            connection,
            nullVersionTransaction,
            $"SELECT row_version FROM {VerificationSchema}.tenant_rows WHERE id = 3;"));
        await nullVersionTransaction.CommitAsync();
    }

    private async Task VerifyAppendOnlyAsync()
    {
        await using (var runtime = new NpgsqlConnection(_fixture.RuntimeConnectionString))
        {
            await runtime.OpenAsync();
            await using var transaction = await runtime.BeginTransactionAsync();
            await SetTenantContextAsync(runtime, transaction, 1001);
            await ExecuteNonQueryAsync(
                runtime,
                transaction,
                $"""
                INSERT INTO {VerificationSchema}.append_only_rows
                    (id, tenant_id, payload)
                VALUES (1, 1001, 'append');
                """);
            await transaction.CommitAsync();

            await AssertPostgresErrorAsync(
                () => ExecuteNonQueryAsync(
                    runtime,
                    null,
                    $"DELETE FROM {VerificationSchema}.append_only_rows WHERE id = 1;"),
                PostgresErrorCodes.InsufficientPrivilege);
            await AssertPostgresErrorAsync(
                () => ExecuteNonQueryAsync(
                    runtime,
                    null,
                    $"TRUNCATE TABLE {VerificationSchema}.append_only_rows;"),
                PostgresErrorCodes.InsufficientPrivilege);
        }

        await using var admin = new NpgsqlConnection(_fixture.ConnectionString);
        await admin.OpenAsync();
        await AssertPostgresErrorAsync(
            () => ExecuteNonQueryAsync(
                admin,
                null,
                $"UPDATE {VerificationSchema}.append_only_rows SET payload = 'mutated' WHERE id = 1;"),
            "55000");
        await AssertPostgresErrorAsync(
            () => ExecuteNonQueryAsync(
                admin,
                null,
                $"DELETE FROM {VerificationSchema}.append_only_rows WHERE id = 1;"),
            "55000");
    }

    private async Task DropDisposableRelationsAsync()
    {
        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await ExecuteNonQueryAsync(
            connection,
            null,
            $"DROP SCHEMA IF EXISTS {VerificationSchema} CASCADE;");
    }

    private static async Task SetTenantContextAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long tenantId)
    {
        await using var command = new NpgsqlCommand(
            "SELECT set_config('app.tenant_id', @tenant_id, true);",
            connection,
            transaction);
        command.Parameters.AddWithValue(
            "tenant_id",
            tenantId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<string?> ReadTenantContextAsync(
        Microsoft.EntityFrameworkCore.DbContext context)
    {
        await using var command = context.Database.GetDbConnection().CreateCommand();
        command.Transaction = context.Database.CurrentTransaction?.GetDbTransaction();
        command.CommandText = "SELECT NULLIF(current_setting('app.tenant_id', true), '');";
        var value = await command.ExecuteScalarAsync();
        return value is DBNull or null ? null : Convert.ToString(value);
    }

    private static async Task<T> ExecuteScalarAsync<T>(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        var result = await command.ExecuteScalarAsync();
        return (T)Convert.ChangeType(result!, typeof(T));
    }

    private static async Task<long?> ExecuteNullableInt64Async(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        var result = await command.ExecuteScalarAsync();
        return result is null or DBNull
            ? null
            : Convert.ToInt64(result);
    }

    private static async Task<int> ExecuteNonQueryAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        return await command.ExecuteNonQueryAsync();
    }

    private static async Task AssertPostgresErrorAsync(
        Func<Task> operation,
        string expectedSqlState)
    {
        var exception = await Assert.ThrowsAsync<PostgresException>(operation);
        Assert.Equal(expectedSqlState, exception.SqlState);
    }

    private sealed record EnumType(string Name, string[] Labels);

    private sealed class TestCurrentUserService(long tenantId) : ICurrentUserService
    {
        public long UserId => 1;
        public long TenantId => tenantId;
        public long RoleId => 1;
        public long SessionId => 1;
        public string Username => "s0-04-test";
    }
}
