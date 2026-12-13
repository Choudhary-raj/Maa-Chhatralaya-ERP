# Test Host Startup Fix Plan

**Date:** 2026-12-11  
**Status:** Revised plan only; no retained implementation, migration or commit. Based on the [startup review](TEST_HOST_STARTUP_REVIEW.md).

## Revision after test-only experiment

The proposed `ApiFactory.ConfigureAppConfiguration` hook was tried and is too late for the current eager `AddPersistence` parse. With the ambient connection setting absent, the Release build passed but all three database-independent `RefreshRateLimitingTests` failed during startup. The experimental lines were removed with user approval. No database or migration was touched.

The original test-only steps below are **superseded** by this proposed alternative; no production modification has been approved or implemented:

1. In [DependencyInjection.cs](../../backend/MaaChhatralaya.Persistence/DependencyInjection.cs#L18), evaluate deferring connection-string retrieval and validation to host startup, after test configuration is applied, using the existing .NET options/startup-validation mechanism. Configure the DbContext from that validated value. Validate missing and malformed strings for every environment, and enforce `SSL Mode=VerifyFull` in Production.
2. Ensure validation runs **before any hosted worker or request can use the database**. Do not log connection strings. This changes validation timing from service registration to host startup, so it is a production-startup behavior change even if valid deployments behave the same.
3. In [ApiFactory.cs](../../backend/MaaChhatralaya.IntegrationTests/ApiFactory.cs#L50), use the per-host configuration callback to supply its constructor connection after confirming it reaches the deferred validator. Keep existing service overrides.
4. Update [PostgreSqlTlsConfigurationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/PostgreSqlTlsConfigurationTests.cs#L10), whose current assertions expect `AddPersistence` itself to throw, to test the new startup boundary. Add focused tests for missing, malformed and insecure Production values, accepted `VerifyFull`, and rejection before a hosted service starts. Add the planned disposable-database startup regression to [HealthCheckIntegrationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/HealthCheckIntegrationTests.cs#L35).
5. Before proceeding, confirm that application startup and derived `WithWebHostBuilder` factories use the final configuration source with the intended precedence. If the startup-validation mechanism cannot preserve fail-fast safety and test isolation, stop for another design review.

**Approval required:** This alternative changes production persistence startup and security validation timing. Obtain separate explicit approval before editing production files; obtain explicit approval before database-backed validation, which applies existing migrations only to a disposable container. No new or modified migrations, authentication changes or persistent database actions are proposed.

**Revised estimate:** 1-2 working days, subject to validating startup ordering and test isolation. Roll back only task-owned changes with approval if validation fails.

## 1. Root cause summary

[Program.cs](../../backend/MaaChhatralaya.API/Program.cs#L312) calls `AddPersistence` before the test factory replaces the DbContext. [Persistence registration](../../backend/MaaChhatralaya.Persistence/DependencyInjection.cs#L22) immediately parses `ConnectionStrings:DefaultConnection`; the tracked `...` value is not a valid Npgsql connection string. The later [ApiFactory service override](../../backend/MaaChhatralaya.IntegrationTests/ApiFactory.cs#L61) cannot prevent that earlier failure.

The fixture already supplies the disposable PostgreSQL connection to `ApiFactory`. The intended fix is to make that connection available **at the early configuration read**, not to add a process-wide placeholder or relax Production TLS checks.

## 2. Exact files to modify

| File | Planned change |
|---|---|
| [ApiFactory.cs](../../backend/MaaChhatralaya.IntegrationTests/ApiFactory.cs#L50) | Supply the constructor-provided connection through a per-host configuration mechanism early enough for `AddPersistence`. First evaluate the existing `ConfigureAppConfiguration` hook; its timing is not yet proven. Preserve current test-service overrides. |
| [HealthCheckIntegrationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/HealthCheckIntegrationTests.cs#L35) | Add focused regression coverage for startup and the resolved disposable database, including configuration precedence where feasible without affecting other tests. |

No changes are planned to `Program.cs`, persistence registration, authentication, migrations or the fixture. The separate [worker-host tests](../../backend/MaaChhatralaya.IntegrationTests/BackgroundWorkerIntegrationTests.cs#L24) have their own process-level and in-memory inert connection values and are **outside this fix**; their behavior must be preserved. Explicit unreachable connections in health and database-independent tests also remain intentional.

If a host-scoped configuration hook cannot run early enough, **stop and request separate approval** for a revised plan. Do not silently change production startup or weaken validation.

## 3. Implementation and expected behavior

1. Provide the factory's connection as `ConnectionStrings:DefaultConnection` through the candidate host-scoped configuration source.
2. Verify it is visible to the eager persistence read and takes precedence over an inherited conflicting process value. If `ConfigureAppConfiguration` runs too late, do not treat it as a fix.
3. Keep the existing DbContext, email and worker test overrides unless focused testing establishes a safe simplification.

Afterward, PostgreSQL-backed `ApiFactory` tests start without an externally supplied placeholder and use the fixture's disposable database. Tests explicitly supplying an unreachable connection retain that behavior. Production must continue to reject missing/invalid connection strings and require `SSL Mode=VerifyFull`.

## 4. Risks

| Risk | Mitigation |
|---|---|
| Callback timing or configuration precedence leaves the startup failure unresolved. | Prove the early read with no inherited value and a conflicting inert value. Stop for a revised design if the callback is too late. |
| An inherited setting redirects tests to a real database. | Verify the resolved connection targets the disposable fixture. Never use a persistent endpoint as the conflicting test value; do not log connection strings. |
| Existing health, interceptor or worker tests change behavior. | Preserve explicit overrides; run targeted health, intercepted DbContext and separate worker-host tests. |
| Production startup validation changes. | Keep production files unchanged; run the existing TLS tests and preserve fail-fast validation. |
| Process-wide environment changes cause test interference. | Prefer per-host configuration; run environment-precedence validation in an isolated test process rather than introducing a shared process-global workaround. |

## 5. Validation plan

After separate approval to implement and run the database-backed tests:

1. Build the solution in Release.
2. In an isolated test process with `ConnectionStrings__DefaultConnection` absent, start `ApiFactory` against the existing disposable fixture; assert a database operation uses that fixture. Repeat with a conflicting **nonfunctional** inherited value and verify the factory connection wins.
3. Run focused available/unavailable health checks, database-independent rate-limiting tests, representative intercepted DbContext tests and the independent worker-host tests.
4. Run [PostgreSqlTlsConfigurationTests.cs](../../backend/MaaChhatralaya.IntegrationTests/PostgreSqlTlsConfigurationTests.cs) to verify Production TLS enforcement, then run the relevant integration suite against disposable PostgreSQL.
5. Record exact pass/fail/skip counts and limitations. A local pass does not establish CI acceptance.

The existing fixture applies its existing migrations **only to its disposable Testcontainers database**. Do not create or alter migrations or connect tests to a persistent database; any test execution involving database actions requires prior approval.

## 6. Rollback plan

If validation fails, do not merge or deploy. With the user's approval, reverse only the changes made for this fix in the two planned files, preserving unrelated work. Do not use a blanket reset, modify migrations or fall back to a persistent database. Reassess the startup design before retrying.

## 7. Estimated effort

**0.5-1.5 working days** for the test-only change and focused validation if the host-scoped hook works. A broader startup-composition change requires a separate plan and estimate.
