# Integration Test Host Startup Review

**Review date:** 2026-12-11  
**Scope:** Read-only analysis of API startup, persistence registration and test-host configuration. No application or test code was changed, no migration was created or run, and no authentication behavior was changed.

## Root cause and startup path

1. [Program.cs](../../backend/MaaChhatralaya.API/Program.cs#L37) creates the web application builder. Its default configuration reads the tracked [appsettings.json](../../backend/MaaChhatralaya.API/appsettings.json#L2), where `ConnectionStrings:DefaultConnection` is the non-empty placeholder `...`, unless a higher-priority source overrides it.
2. Before building the application, [Program.cs](../../backend/MaaChhatralaya.API/Program.cs#L312) calls `AddPersistence` with the current configuration and production-environment flag.
3. [DependencyInjection.cs](../../backend/MaaChhatralaya.Persistence/DependencyInjection.cs#L22) immediately reads and checks the connection string, then constructs `NpgsqlConnectionStringBuilder`. The non-empty `...` passes the empty check but is not a valid Npgsql connection string, so parsing fails before the DbContext can be replaced. In Production, this same path also enforces `SSL Mode=VerifyFull`.
4. [ApiFactory.cs](../../backend/MaaChhatralaya.IntegrationTests/ApiFactory.cs#L50) registers its replacement DbContext inside `ConfigureTestServices`. This service override cannot undo an exception already thrown during application service registration. Its application-configuration callback currently supplies JWT settings, not the factory's database connection string.
5. The [PostgresFixture](../../backend/MaaChhatralaya.IntegrationTests/PostgresFixture.cs#L20) starts disposable PostgreSQL and exposes its actual connection string; normal PostgreSQL-backed callers pass that value to `ApiFactory`. The previously observed process-level connection-string override allows early parsing but is separate from the later test DbContext registration.

This is a **configuration timing and source mismatch**, not a need to change migrations or weaken production validation. The [operations readiness report](OPERATIONS_READINESS_REPORT.md#L56) records the local failure and workaround; this review did not rerun it.

## Affected paths

| File | Relevance / proposed impact |
|---|---|
| [Program.cs](../../backend/MaaChhatralaya.API/Program.cs#L312) | Calls persistence registration before `builder.Build`; no change recommended initially. |
| [DependencyInjection.cs](../../backend/MaaChhatralaya.Persistence/DependencyInjection.cs#L22) | Eager connection parsing and production TLS validation; preserve both safeguards. No change recommended initially. |
| [ApiFactory.cs](../../backend/MaaChhatralaya.IntegrationTests/ApiFactory.cs#L50) | Primary candidate: make the constructor-supplied connection available at the **early** configuration read, per host, and retain necessary test service overrides. |
| [PostgresFixture.cs](../../backend/MaaChhatralaya.IntegrationTests/PostgresFixture.cs#L28) | Supplies the disposable connection. No migration or fixture changes recommended. |
| [BackgroundWorkerIntegrationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/BackgroundWorkerIntegrationTests.cs#L24) | Separate `WorkerFactory` currently sets its own process-level and in-memory inert connection strings. It is not created by `ApiFactory`; assess separately rather than claiming the shared-factory fix removes all process-level placeholders. |
| [HealthCheckIntegrationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/HealthCheckIntegrationTests.cs#L9) and [RateLimitingTests.cs](../../backend/MaaChhatralaya.IntegrationTests/RateLimitingTests.cs#L59) | Some tests deliberately pass a nonfunctional local connection to test unavailable or database-independent behavior. Preserve these explicit test scenarios; they are not an external startup workaround. |
| [PostgreSqlTlsConfigurationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/PostgreSqlTlsConfigurationTests.cs#L10) | Existing coverage for production TLS and development registration must continue to pass. |

## Recommended implementation

1. In `ApiFactory`, supply its existing constructor connection string as the per-host `ConnectionStrings:DefaultConnection` **before** `AddPersistence` reads it, using a host-scoped configuration source. For PostgreSQL-backed callers this is the actual disposable container connection, not a temporary placeholder; for the existing unavailable-database tests it remains their explicitly supplied unreachable endpoint.
2. Evaluate the existing `ConfigureAppConfiguration` hook as the smallest candidate, but **prove its ordering** for this minimal-hosting `WebApplicationFactory` before adopting it. A callback running only after the eager read will not fix the issue. Verify that the factory's value wins over an inherited conflicting process setting without mutating process-wide environment variables.
3. Preserve `ConfigureTestServices` overrides for email/hosted services and any necessary DbContext replacement. If simplifying the DbContext registration, first verify [intercepted concurrency tests](../../backend/MaaChhatralaya.IntegrationTests/BedAllocationConcurrencyTests.cs#L321) and [refresh tests](../../backend/MaaChhatralaya.IntegrationTests/RefreshTokenIntegrationTests.cs#L428), which apply additional service overrides. Avoid unrelated authentication changes.
4. Treat the independent worker-host tests separately: their workers are stubbed and intentionally do not require a live database. Preserve their behavior; eliminating their own process-level placeholder is a separate scoped decision, not a prerequisite for fixing `ApiFactory` callers.

If no host-scoped hook supplies configuration early enough, do not claim the candidate works. Reassess startup composition so validation occurs after test configuration is applied but still **before serving requests**, preserving missing/invalid connection failures and Production `VerifyFull` enforcement. Such a production-startup change has wider impact and requires separate review and explicit approval before implementation.

## Validation for a future change

- With `ConnectionStrings__DefaultConnection` absent, start `ApiFactory` using the fixture connection and verify an actual database operation targets that disposable container. Verify an inherited conflicting value cannot redirect the factory to a persistent database; do not print connection strings or credentials.
- Run unavailable-database liveness/readiness tests and database-independent rate-limiting tests; preserve their deliberately unreachable connection.
- Run representative intercepted DbContext tests and the independent worker-host tests; ensure test factory instances do not interfere through process-global settings.
- Run the existing PostgreSQL TLS configuration tests to confirm production `VerifyFull` validation remains intact. Build Release and run the relevant integration suite with disposable PostgreSQL. Record actual results; a local pass alone is not CI acceptance.

## Risks and effort

| Risk | Mitigation |
|---|---|
| Test configuration callback runs too late, or a higher-priority source wins. | Verify the actual early read with absent and conflicting inherited settings; no process-global workaround. |
| Tests unexpectedly connect to a real database or leak credentials. | Use the factory-supplied disposable endpoint for database-backed tests, isolate deliberately unreachable cases, and avoid logging connection strings. |
| DbContext overrides or health tests change behavior. | Preserve explicit overrides and run the targeted interceptor and readiness tests. |
| Production validation is bypassed or deferred past request acceptance. | Prefer test-only configuration; retain and test fail-fast parsing and Production `VerifyFull`. |
| Separate worker factory or process-level environment affects parallel tests. | Treat it as a distinct path; test isolation and restore any test-owned environment changes. |

**Estimated effort:** 0.5-1.5 working days for a test-only fix and focused validation if the early host-scoped configuration hook works; a broader startup-composition change would need a separate estimate. This is an estimate, not a test result.
