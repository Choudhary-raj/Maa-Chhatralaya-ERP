# Host Startup Root Cause

**Date:** 2026-12-11  
**Scope:** Read-only source, history and existing-log analysis. No code change, test execution, migration or database action was performed.

## Conclusion

The strongest supported cause is a test-host configuration mismatch: `AddPersistence` parses the application's connection string **before** `ApiFactory` can replace the DbContext. The tracked application setting is `...`, which is not a valid Npgsql connection string. A saved test log records this exact failure path, but it predates the newly reported failure; the supplied `IHost` message alone does **not** prove that the latest run had the same underlying exception.

**Confidence:** High for the previously recorded failures; probable but not confirmed for the newly reported run until its original startup exception or controlled comparison is obtained.

## Exact startup path

1. The fixture starts disposable PostgreSQL and exposes a connection string. [ApiFactory](../../backend/MaaChhatralaya.IntegrationTests/ApiFactory.cs#L27) stores the supplied value; its constructor sets JWT environment settings, not `ConnectionStrings__DefaultConnection`.
2. [CreateAuthenticatedClientAsync](../../backend/MaaChhatralaya.IntegrationTests/ApiFactory.cs#L36) accesses `Services` at line 39 while building the test token. This forces `WebApplicationFactory` to create the host. Line 38 is the call site, not the underlying cause.
3. [Program.cs](../../backend/MaaChhatralaya.API/Program.cs#L37) calls `WebApplication.CreateBuilder`, configures services and calls `AddPersistence` at line 312. The tracked [appsettings.json](../../backend/MaaChhatralaya.API/appsettings.json#L2) supplies `...` unless another configuration source overrides it.
4. [AddPersistence](../../backend/MaaChhatralaya.Persistence/DependencyInjection.cs#L23) immediately reads and checks the value. At line 31, `new NpgsqlConnectionStringBuilder(connectionString)` parses it. With `...`, parsing throws `System.ArgumentException`, before `AddDbContext` and before [builder.Build()](../../backend/MaaChhatralaya.API/Program.cs#L322).
5. [ApiFactory.ConfigureWebHost](../../backend/MaaChhatralaya.IntegrationTests/ApiFactory.cs#L52) selects `Testing` and configures test services. Its existing configuration callback adds JWT settings only. The test-specific DbContext registration at line 61 cannot repair an earlier exception in `AddPersistence`.
6. [Program's catch block](../../backend/MaaChhatralaya.API/Program.cs#L382) logs the startup exception, sets the process exit code and does not rethrow it; `HostAbortedException` is explicitly excluded from that catch. The entry point exits without reaching `builder.Build()`, so the test host reports the higher-level `InvalidOperationException`. Other pre-build exceptions can produce the same wrapper.

## Evidence and limits

- An existing, locally generated test log at `backend\MaaChhatralaya.IntegrationTests\bin\Release\net10.0\logs\app-20261211.txt`, lines 509-517 and repeated later in the file, records `Application startup failed`, `System.ArgumentException` for a malformed initialization string, an `NpgsqlConnectionStringBuilder` frame, [DependencyInjection.cs:31](../../backend/MaaChhatralaya.Persistence/DependencyInjection.cs#L31) and [Program.cs:312](../../backend/MaaChhatralaya.API/Program.cs#L312). The logged events were around 18:53 local time; the file's last-write time was 18:53:57. This is local generated evidence, not a committed artifact or proof of a later run. Logs can contain sensitive data and should not be published without review.
- The [operations readiness report](OPERATIONS_READINESS_REPORT.md#L56) records an earlier failing authentication test run without a valid startup override and a passing selected run with a process-scoped nonfunctional override and disposable PostgreSQL. These are historical observations, not current CI results.
- The [previous test-host experiment](TEST_HOST_STARTUP_FIX_PLAN.md#revision-after-test-only-experiment) reports that supplying the fixture connection in the existing `ConfigureAppConfiguration` callback was too late: all three selected database-independent tests failed without the ambient override. That experiment was removed.
- The process used for this analysis had no nonblank process-level `ConnectionStrings__DefaultConnection`. This does not establish the environment or effective configuration of the user's failing test process; user secrets and other configuration sources may also differ.
- The newly reported run's full original startup exception and effective configuration source were not supplied. **Evidence Not Found In Repository** for its exact exception. Capture its startup failure and sanitized configuration-source information before asserting it is identical to the earlier failures; do not capture or share connection values.

## Recent change

Git history identifies the introduction, not necessarily the cause of every subsequent failure:

- Commit `4af2e85` introduced the configuration-based `AddPersistence` signature, eager Npgsql parsing and Production `VerifyFull` check. Its parent registered a hard-coded connection in the DbContext options callback and did not eagerly parse the tracked placeholder.
- Commit `0d6289c` changed [Program.cs](../../backend/MaaChhatralaya.API/Program.cs#L312) to pass configuration and the Production flag to that registration. The placeholder in `appsettings.json` already existed before `4af2e85`.
- The current tracked `Program.cs`, `DependencyInjection.cs` and `ApiFactory.cs` have no uncommitted changes. The test-only experiment described above is not retained. The change to token creation at `ApiFactory` line 38 is a host-triggering call site, not evidence that token creation caused the parse failure.

## Why DatabaseBaselineTests can pass

[DatabaseBaselineTests](../../backend/MaaChhatralaya.IntegrationTests/DatabaseBaselineTests.cs#L12) uses the fixture's PostgreSQL connections and directly created DbContexts; it does not instantiate `ApiFactory` or require the API host. The fixture itself constructs [DbContext options from its container connection](../../backend/MaaChhatralaya.IntegrationTests/PostgresFixture.cs#L81). Its success supports container/database availability, but does not validate API startup or the test host's early configuration.

## Relationship to the requested areas

| Area | Assessment |
|---|---|
| Connection-string validation | **Direct cause in the saved failures:** eager Npgsql parsing rejects the malformed effective value. A missing or blank value would fail at the preceding explicit check instead. |
| TLS validation | **Not the cause in the saved failures:** parsing fails first. `VerifyFull` is checked only when `isProduction` is true; the factory requests the `Testing` environment. Confirm the environment of the newly reported run rather than inferring it from the wrapper. |
| AddPersistence registration | **Directly involved:** registration validates immediately, before `builder.Build()` and the test DbContext replacement. |
| Test-host configuration | **Directly involved:** the fixture connection is supplied to the later service replacement, not the earlier configuration read. The previously attempted configuration callback did not resolve that timing. |

## Minimal fix and verification

**Immediate, temporary workaround:** In an isolated test process, provide a syntactically valid, nonfunctional test-only `ConnectionStrings__DefaultConnection` before launching tests. Keep the existing factory DbContext override and verify the actual database-backed test uses the disposable container. This is a workaround, not a permanent fix; do not use a production or persistent endpoint and do not print connection strings.

**Preferred permanent direction:** Investigate a test-only, per-host or isolated-process bootstrap that supplies the factory's actual connection **before** the eager read. No such mechanism has yet been proven in this repository. Do not retry the already-failed late callback as an established fix, introduce shared process-global mutation without isolation, or weaken production validation. If no suitable test-only mechanism exists, separately review and obtain approval for any production startup change. The [decision matrix](TEST_HOST_STARTUP_DECISION_MATRIX.md#recommended-decision-and-validation-gates) records the constraints.

Before implementation, obtain explicit approval for security-related changes and for database-backed test execution. Validation should compare the failing process with and without the isolated override, verify a real query reaches the disposable fixture, preserve explicitly unreachable-connection tests, and run existing [TLS configuration tests](../../backend/MaaChhatralaya.IntegrationTests/PostgreSqlTlsConfigurationTests.cs). The existing fixture applies migrations and creates roles in its disposable database; no persistent database or new migration is needed. No validation was executed for this report.
