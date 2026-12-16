# Host Startup Fix Proposal

**Date:** 2026-12-11  
**Status:** Analysis and proposal only. No code change, test execution, migration or database action was performed.

## Root cause and confidence

The reported `InvalidOperationException: The entry point exited without ever building an IHost` is a host-creation symptom, not the original exception. The strongest evidenced cause is early parsing of the tracked invalid connection-string placeholder before the test factory replaces the DbContext.

An existing local test log records the original exception for earlier failures:

> `System.ArgumentException: Format of the initialization string does not conform to specification starting at index 0.`

Its stack includes `NpgsqlConnectionStringBuilder`, [DependencyInjection.cs:31](../../backend/MaaChhatralaya.Persistence/DependencyInjection.cs#L31), and [Program.cs:312](../../backend/MaaChhatralaya.API/Program.cs#L312). The saved log's last-write time is 18:53:57 local time, before the newly reported failures. The 162-failure count is user-reported; the original exception and effective configuration from that particular run were not provided. **The same root cause is probable, not yet proven, for all 162 failures.** Other exceptions before host construction can produce the same wrapper.

## Startup and failure path

1. The PostgreSQL fixture starts its disposable container and exposes its connection string. [ApiFactory.cs](../../backend/MaaChhatralaya.IntegrationTests/ApiFactory.cs#L27) stores the supplied connection but does not publish it to the application's early configuration.
2. [ApiFactory.cs:38](../../backend/MaaChhatralaya.IntegrationTests/ApiFactory.cs#L38) calls the token helper with `Services` at line 39. Accessing `Services` starts host creation; the line identifies the trigger, not the underlying exception.
3. [Program.cs](../../backend/MaaChhatralaya.API/Program.cs#L37) calls `WebApplication.CreateBuilder`, then configures services and calls `AddPersistence` at line 312, before `builder.Build()` at line 322.
4. [AddPersistence](../../backend/MaaChhatralaya.Persistence/DependencyInjection.cs#L23) immediately reads and validates `ConnectionStrings:DefaultConnection`, then constructs `NpgsqlConnectionStringBuilder` at line 31. The tracked [appsettings.json](../../backend/MaaChhatralaya.API/appsettings.json#L2) contains `...`; absent a higher-priority valid setting, this produces the logged `ArgumentException`.
5. [ConfigureTestServices](../../backend/MaaChhatralaya.IntegrationTests/ApiFactory.cs#L61) supplies the fixture connection to the replacement DbContext too late to prevent the earlier parsing failure. The factory's existing configuration callback supplies JWT settings, not the early connection.
6. [Program's exception handler](../../backend/MaaChhatralaya.API/Program.cs#L382) logs the exception, sets an error exit code and exits without building the host. It explicitly excludes `HostAbortedException`. The framework surfaces the generic `IHost` message.

[DatabaseBaselineTests](../../backend/MaaChhatralaya.IntegrationTests/DatabaseBaselineTests.cs#L12) uses the fixture's PostgreSQL connections and directly created DbContexts rather than the API factory. Its reported success establishes neither API host startup nor this configuration path.

## What introduced the failure path

- Commit `4af2e85` introduced eager connection parsing and production TLS validation in persistence registration; its parent did not parse the tracked placeholder during registration.
- Commit `0d6289c` wired application configuration and the production flag into that registration in [Program.cs](../../backend/MaaChhatralaya.API/Program.cs#L312).
- The tracked placeholder existed before those changes. The currently inspected three startup files have no uncommitted changes.

The `VerifyFull` TLS check applies only in Production and occurs **after** parsing; it was not reached in the earlier logged failures. Do not remove or weaken it.

## Minimal proposed mitigation

For the immediate test failure, run tests in a **separate test process** with a syntactically valid, deliberately unreachable `ConnectionStrings__DefaultConnection` set before starting the process. Keep the existing factory DbContext replacement. This is the smallest non-production workaround supported by the earlier comparison recorded in the [operations readiness report](OPERATIONS_READINESS_REPORT.md#L56); it does not require code, schema, authentication or production configuration changes.

Example for a future approved run from the repository root:

```powershell
powershell -NoProfile -Command {
    $env:ConnectionStrings__DefaultConnection = 'Host=127.0.0.1;Port=1;Database=unused;Username=unused;Password=unused'
    dotnet test .\backend\MaaChhatralaya.IntegrationTests\MaaChhatralaya.IntegrationTests.csproj -c Release --filter "FullyQualifiedName~RefreshRateLimitingTests"
    exit $LASTEXITCODE
}
```

The value is an inert parsing placeholder, **not** the PostgreSQL fixture connection. It must remain confined to the child test process, and tests must verify that actual database operations use the disposable fixture, never a persistent database. This workaround does not eliminate the placeholder requirement or prove that all 162 failures share this cause.

## Permanent fix direction

Investigate a test-only bootstrap that supplies each factory's actual fixture or intentionally unavailable connection **before** the eager read, without changing production startup or using unsynchronized process-wide mutation. The exact mechanism and affected test bootstrap files are **not yet proven**. A previous attempt to add the connection through the existing `ConfigureAppConfiguration` callback failed all three selected tests because the callback was too late; do not repeat it as an established fix. See the [decision matrix](TEST_HOST_STARTUP_DECISION_MATRIX.md).

If a safe early test-only mechanism cannot be demonstrated, return for separate approval of a production-startup design change. A deferred validator would change failure timing and must still reject invalid configuration and enforce Production `SSL Mode=VerifyFull` before workers or requests can use the database. Do not bypass validation for a Testing environment.

## Validation plan after approval

1. Obtain the latest failing run's original startup exception and configuration **source**, without printing connection values; confirm whether it matches the earlier parser exception.
2. Obtain explicit approval before database-backed testing: the existing fixture applies migrations and creates roles in a disposable PostgreSQL container.
3. Run a Release build and the three database-independent `RefreshRateLimitingTests` in an isolated process with the temporary override. Compare with the failing setup, preserving its original diagnostic evidence.
4. Run representative authenticated API and tenant-isolation tests using disposable PostgreSQL; verify an actual query reaches the fixture. Then run the affected integration suite and record pass, fail and skip counts; do not assume all 162 failures disappear.
5. Run [PostgreSqlTlsConfigurationTests](../../backend/MaaChhatralaya.IntegrationTests/PostgreSqlTlsConfigurationTests.cs), unavailable-database health tests and derived-factory tests. Verify missing/malformed configuration and Production `VerifyFull` enforcement remain unchanged.

No fix is implemented or approved by this proposal. No production deployment, persistent database action or new migration is proposed.
