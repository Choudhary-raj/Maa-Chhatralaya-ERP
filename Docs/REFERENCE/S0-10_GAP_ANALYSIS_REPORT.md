# S0-10 Gap Analysis Report

**Project:** Maa Chhatralaya ERP  
**Review date:** 2026-12-11  
**Scope:** Repository comparison against PRD, DDS, AAS, and API Specification v1.0. This is a review document; it does not authorize implementation, migration execution, or deployment.

## Executive Summary

The repository is a functioning .NET 10 multi-tenant hostel application with authentication, tenant and role management, hostel/student/bed allocation, fees, operations, subscriptions, health checks, and integration tests. Several security and operational controls have been added during the Sprint-0 work, including session-bound JWT validation, refresh-token rotation, additive database-baseline artifacts, local credential hardening, and production PostgreSQL TLS validation.

The implementation is **partially aligned** with the frozen specifications. The largest differences are:

- The existing business schema and API are not yet normalized to the DDS and API Specification conventions.
- The database-baseline migration and RLS template exist, but repository evidence does not show RLS, standard DDS columns, composite tenant keys, and row-version enforcement applied across the existing business tables.
- Authentication behavior is substantially present, but the specified Argon2id password-hash contract and `user_type` JWT claim are not evidenced; refresh tokens are stored in a separate table rather than solely in `user_sessions`.
- The API uses an unversioned controller route convention and does not implement the specified idempotency and `If-Match` contracts.
- The CI workflow definitions and evidence-hardening tests exist, but their required runtime execution and the formal Sprint-0 exit checks are not evidenced.

Features explicitly scheduled for Sprint 1 or later are listed as deferred work, not treated as defects merely because they are not yet implemented.

## Documents Reviewed

### Frozen specifications and plan

- [PRD v1.0](../MASTER/PRD_v1.0.md)
- [DDS v1.0](../MASTER/DDS_v1.0.md)
- [AAS v1.0](../MASTER/AAS_v1.0.md)
- [API Specification v1.0](../MASTER/API_SPECIFICATION_v1.0.md)
- [Implementation Plan v1.0](../MASTER/IMPLEMENTATION_PLAN_v1.0.md)

### Project context and working papers

- [AI_CONTEXT.md](../../backend/AI_CONTEXT.md)
- [PROJECT_STATUS.md](../../backend/PROJECT_STATUS.md)
- [ARCHITECTURE.md](../../backend/ARCHITECTURE.md)
- [SPRINT_HISTORY.md](../../backend/SPRINT_HISTORY.md)
- [DECISIONS_LOG.md](../../backend/DECISIONS_LOG.md)
- [TECHNICAL_DEBT.md](../../backend/TECHNICAL_DEBT.md)
- [DEPLOYMENT_GUIDE.md](../../backend/DEPLOYMENT_GUIDE.md)
- [S0-10_GAP_ANALYSIS_PROMPT.md](S0-10_GAP_ANALYSIS_PROMPT.md)

The API Specification explicitly states that Phase 2 is in progress and that only selected sections have endpoint detail. Absence of endpoints in sections not yet specified is therefore not classified as an implementation defect.

## Repository Baseline

- The backend contains API, Application, Domain, Infrastructure, Persistence, Shared, and IntegrationTests projects, with EF Core migrations and PostgreSQL Testcontainers coverage.
- The existing application is organized largely by technical layer and controller/service/repository patterns. The AAS’s module ownership boundaries and architecture-test enforcement are not evidenced.
- Historical migrations use a mix of PascalCase and snake_case table names. The S0-04 baseline migration is additive and preserves those migrations.
- Existing code and project documents describe authentication, tenant management, RBAC, hostel/property operations, student records, fees, attendance, visitors, complaints, inventory, notifications, audit logs, reporting, and subscriptions.
- [PROJECT_STATUS.md](../../backend/PROJECT_STATUS.md) reports a prior 171-test passing baseline. That historical result does not prove execution of the newly added S0-04/S0-06 tests.

## Repository vs PRD

**Status: PARTIALLY COMPLIANT**

### Evidence of alignment

- The repository implements several PRD foundation and operational areas: tenants, users/roles, hostel/property records, student and bed-allocation workflows, fees, attendance, visitors, complaints, notifications, and reporting.
- Session-bound authentication, refresh-token rotation, account security controls, and tenant-aware authorization have been added; the project status documents describe integration-test evidence for multiple hardening steps.
- The repository contains subscription functionality, which supports the PRD’s SaaS rollout direction.

### Gaps and boundaries

- PRD workflows such as customer/guardian/admission lifecycles, academic sessions, documents and consents, meals and delivery, security deposits/PDC, full voucher-based accounting, staff governance, and controlled support access are not all evidenced as complete in the current implementation.
- These features are scheduled across Sprint 1 and later sprints in the [Implementation Plan](../MASTER/IMPLEMENTATION_PLAN_v1.0.md). Their absence is therefore deferred scope, not by itself a Sprint-0 defect.
- The PRD’s tenant/branch/floor authorization, governed support access, append-only audit, and financial lifecycle rules require broader implementation and verification than the current module set demonstrates.

## Repository vs DDS

**Status: PARTIALLY COMPLIANT**

### Closed or prepared

- The additive [S0-04 baseline migration](../../backend/MaaChhatralaya.Persistence/Migrations/20261211155730_AddS004DatabaseBaseline.cs) defines the approved PostgreSQL enum set and baseline trigger functions.
- [s0_04_role_bootstrap.sql](../SQL/s0_04_role_bootstrap.sql) defines separate application and migration roles with restrictive role attributes.
- [s0_04_rls_policy_template.sql](../SQL/s0_04_rls_policy_template.sql) provides an ENABLE/FORCE RLS policy template.
- [DatabaseBaselineTests.cs](../../backend/MaaChhatralaya.IntegrationTests/DatabaseBaselineTests.cs) and [PostgresFixture.cs](../../backend/MaaChhatralaya.IntegrationTests/PostgresFixture.cs) contain disposable-database evidence checks.

### Gaps

- The baseline adds shared functions and enum types; it does not convert legacy business tables or activate RLS on them. Existing EF migrations still contain mixed naming conventions and do not uniformly use the DDS standard columns, plural snake_case names, PostgreSQL enum mappings, composite `(tenant_id, id)` foreign keys, or soft-delete/version fields.
- The application has tenant-scoped query and transaction-context logic, but the database’s tenant-isolation contract is not established across all business tables by the additive baseline alone.
- The row-version trigger exists as a function, but the legacy business tables are not shown to have the DDS row-version column, trigger, and EF concurrency-token contract applied consistently.
- Audit services and audit tables exist, but the technical-debt register states that automatic audit generation remains pending. The append-only trigger function is not evidence that every audit table has the required trigger and privilege restrictions.
- The AAS/DDS outbox pattern is not evidenced in application code. An enum definition alone is not an outbox implementation.
- The baseline migration and disposable runtime tests have not been executed as part of this review. Role and RLS artifacts are therefore prepared, not runtime-verified here.

These are implementation gaps against the target DDS. The S0-04 scope explicitly limited the baseline to additive objects and disposable verification relations; it did not authorize converting legacy business tables.

## Repository vs AAS

**Status: PARTIALLY COMPLIANT**

### Closed or prepared

- The project-reference direction is broadly consistent with Clean Architecture: Domain has no project dependency; Application references Domain; Persistence references Application and Domain; Infrastructure references Application; API composes the outer projects.
- JWT authentication, refresh-token rotation, session revocation, RBAC, health checks, FluentValidation, Serilog, email integration, and background workers are present in the repository.
- Session-bound access tokens and session validation are documented as implemented in [PROJECT_STATUS.md](../../backend/PROJECT_STATUS.md).

### Gaps

- The AAS requires Argon2id password hashing, with PBKDF2 retained only for compatibility. [PasswordHasher.cs](../../backend/MaaChhatralaya.Application/Security/PasswordHasher.cs) currently uses BCrypt, so the hash algorithm conflicts with the specified contract.
- [JwtTokenService.cs](../../backend/MaaChhatralaya.Infrastructure/Services/JwtTokenService.cs) issues user, tenant, role, and session claims, but no `user_type` claim is evidenced.
- Refresh tokens are hashed, rotated, and limited to a seven-day lifetime with a 30-day family maximum, and reuse revokes the family. They are stored in a separate `refresh_tokens` table rather than solely as a hash in `user_sessions` as specified.
- [UnitOfWork.cs](../../backend/MaaChhatralaya.Persistence/UnitOfWork.cs) sets transaction-local tenant context. Repository evidence does not establish that the hook covers every write and read path or that all business tables enforce it with RLS.
- Automatic same-transaction audit/outbox behavior is not consistently established. The technical-debt register explicitly lists automatic audit generation as pending.
- The AAS calls for module boundaries and architecture tests. No architecture-test project or module-ownership enforcement is evidenced; the current test project is integration-focused.
- The current request logger records trace, path, status, duration, and client IP. AAS-required tenant/user log scope and an explicit, repository-wide guarantee against sensitive log fields are not demonstrated.

## Repository vs API Specification

**Status: PARTIALLY COMPLIANT**

### Closed or prepared

- Swagger/OpenAPI generation, FluentValidation registration, a shared success response type, exception middleware, trace identifiers, and `/health/live` and `/health/ready` endpoints exist.
- The API Specification itself identifies some endpoint sections as still in progress; un-written endpoint details are not used as evidence of a defect.

### Gaps

- Controllers use routes such as `api/[controller]`, rather than the specified `/api/v1` base path and plural kebab-case resource names.
- State-changing endpoints include PATCH-based status actions. The common API contract specifies POST action endpoints for state transitions.
- The success response resembles `{ success, message, data }`, but the specified metadata contract is not consistently represented. The current [ErrorResponse.cs](../../backend/MaaChhatralaya.API/Models/ErrorResponse.cs) is a flat `errorCode`/`traceId` shape rather than the specified nested `error.code`, `details`, and `correlationId` envelope. Current generic error codes also do not demonstrate the specified `GEN-` catalogue.
- No implementation of `Idempotency-Key`, `If-Match`, or ETag handling was found in the API code.
- Swagger is generated, but no contract-test evidence compares the generated OpenAPI document against the API Specification on each build.
- Endpoint-by-endpoint parity cannot be conclusively scored while API Specification Phase 2 remains incomplete for some sections.

## Consolidated Checklist

Statuses refer to current repository evidence, not merely to the existence of a plan or artifact.

| # | Requirement | Status | Repository evidence / gap |
|---|---|---|---|
| 1 | JWT user, tenant, role, user type, session claims | **Partial** | User, tenant, role, and session claims are issued; `user_type` is not evidenced in [JwtTokenService.cs](../../backend/MaaChhatralaya.Infrastructure/Services/JwtTokenService.cs). |
| 2 | Access/refresh token lifetime and rotation | **Compliant for lifetime/rotation** | Access expiry is configured for 15 minutes; refresh lifetime is 7 days with a 30-day family maximum and rotation on use. |
| 3 | Hashed refresh storage and reuse-family revocation | **Partial** | Hashing, rotation, and family revocation exist; storage uses `refresh_tokens`, not only `user_sessions`. |
| 4 | Session revocation checked on every request | **Compliant per project evidence** | Session-bound JWT validation and active-session checks are documented and covered by authentication integration tests. |
| 5 | Argon2id password hashing | **Conflicts** | Current implementation uses BCrypt; the AAS specifies Argon2id (and PBKDF2 compatibility). |
| 6 | Token-derived tenant and transaction-local context | **Partial** | `CurrentUserService` reads claims and `UnitOfWork` uses `set_config`; coverage of every data path and RLS enforcement remains unverified. |
| 7 | Forced RLS and restricted application role | **Partial** | Role bootstrap and policy-template artifacts exist; application tables are not shown to have RLS enabled/forced, and runtime verification has not been run. |
| 8 | DDS standard columns on every table | **Partial** | Baseline artifacts define parts of the contract; historical entities and tables are not uniformly converted. |
| 9 | Plural snake_case tables and PostgreSQL enums | **Partial** | The approved baseline enum manifest exists; legacy migrations retain mixed/PascalCase table names and are not uniformly mapped to DDS enums. |
| 10 | Composite tenant foreign keys | **Partial** | Not consistently evidenced in legacy configurations/migrations. |
| 11 | Row-version trigger, EF concurrency token, HTTP 409 | **Partial** | Trigger function and disposable verification code exist; uniform business-table mappings and `If-Match` behavior are not evidenced. |
| 12 | Same-transaction, append-only audit | **Partial** | Audit services/logs exist and some workflows are transactional; automatic coverage and append-only enforcement across audit tables remain incomplete. |
| 13 | Outbox for after-commit events | **Missing** | No application outbox implementation was found. |
| 14 | Specified success/error envelope and GEN codes | **Partial** | Success envelope is similar; error shape and code catalogue differ from the API contract. |
| 15 | `/api/v1`, plural paths, POST state transitions | **Conflicts** | Current controller routes are unversioned; some state changes use PATCH rather than POST action routes. |
| 16 | `Idempotency-Key` and `If-Match` | **Missing** | No API implementation was found. |
| 17 | Correlation and structured logging without sensitive fields | **Partial** | Trace/duration/status logging exists; tenant/user fields and full sensitive-data assurance are not evidenced. |
| 18 | Validator for every command | **Partial** | FluentValidation is wired and selected validators exist; one validator per use case is not demonstrated. |
| 19 | Swagger agrees with API Specification | **Partial** | Swagger generation exists; automated OpenAPI contract comparison is not evidenced. |
| 20 | Expand-then-contract migrations and separate migration role | **Partial** | Separate role/bootstrap artifacts exist; production-pipeline execution and migration-policy evidence are incomplete. |
| 21 | Inward project-reference direction | **Compliant at project level** | Project references follow the intended outer-to-inner direction; architecture-test enforcement and module boundaries remain gaps. |
| 22 | UTC timestamps and decimal money | **Partial** | UTC usage and PostgreSQL timestamptz mappings are present; repository-wide conformance across every table is not verified. |

## Identified Gaps

1. **Identity contract:** missing `user_type` claim and password-hashing algorithm mismatch; refresh-token storage differs from the DDS table contract.
2. **Tenant/database enforcement:** legacy tables are not consistently shown to have forced RLS, standard DDS columns, composite tenant foreign keys, or row-version enforcement.
3. **Audit and event delivery:** automatic audit coverage and the transactional outbox/dispatcher are not evidenced as complete.
4. **API contract:** unversioned route structure, inconsistent action verbs/error envelopes, and absent idempotency/concurrency headers.
5. **Architecture and verification:** no architecture-test enforcement or API contract test is evidenced; newly added database-baseline tests have not been run.
6. **Sprint-0 pipeline proof:** workflow definitions exist, but no successful PR run, required-check enforcement, secret-scan result, or controlled failing isolation-test run is evidenced.
7. **Repository status documentation:** the project status and sprint history describe the earlier v5 dashboard timeline and do not record S0 milestones, making current Sprint-0 completion difficult to audit from the repository alone.

## Closed Gaps and Implemented Controls

### Implemented and documented

- Session-bound JWT validation, refresh-token rotation, token-family reuse handling, session revocation, and rate limiting on refresh are implemented and have focused integration-test coverage in the existing project history.
- Tenant ownership checks have been added for selected hostel, student, room, and bed operations. The project status explicitly says broader tenant-isolation review remains.
- Health endpoints, global exception handling, structured request timing, email integration, background-worker reliability, and monitoring instrumentation are documented as implemented.
- S0-04 additive artifacts include the enum manifest, role bootstrap, RLS template, row-version and append-only functions, and disposable test scaffolding.
- S0-05 PR-validation and disabled staging-placeholder workflow files exist. The PR workflow defines build, integration, migration-safety, secret-scan, dependency-scan, and aggregate-gate jobs.
- S0-08 local Compose credentials no longer have defaults, local service ports are loopback-bound, and production PostgreSQL requires full TLS verification. Focused TLS tests and Compose configuration validation were reported as passing.

### Implemented but acceptance evidence is pending

- S0-04 migration artifacts and S0-06 Testcontainers assertions exist, but the S0-04 baseline/runtime isolation tests have not been executed in this review state.
- The S0-05 workflows have not been shown running on GitHub. They are not yet tracked in the repository at review time, and external branch-protection settings are not verifiable from repository files.
- The secret-scan workflow exists, but no completed full-history scan result is present. Production secret-store provisioning is not evidenced.

## Deferred Sprint-1 and Later Work

The following work is explicitly scheduled after Sprint 0 by the [Implementation Plan](../MASTER/IMPLEMENTATION_PLAN_v1.0.md). It is not classified as a defect solely because it is not complete now:

### Sprint 1 — Foundation

- Reconcile existing authentication and tenant foundations with the AAS/DDS, including refresh-token/session schema, tenant claims and RLS context.
- Identity, tenant provisioning, users/roles, academic sessions, and session/password-reset foundation.
- Audit writer, outbox/dispatcher, idempotency, tenant context, permission policies, and shared error handling.
- Implement the approved Sprint-1 API sections and acceptance flow.

Some of these capabilities already exist in the repository; the Sprint-1 work is to close specification differences and complete missing enforcement, not necessarily recreate existing services or tables.

### Subsequent planned sprints

- Property expansion, admissions/customers/guardians/documents, attendance/leave and parent alerts, meals/delivery, and fees/deposits/accounting are phased across Sprints 2–7. CRM, workflow, support access, and offline synchronization are later or explicitly deferred in the PRD/API plan.
- These planned modules are not pulled into the Sprint-0 implementation scope by this report.

## Sprint-0 Findings

- **S0-04:** baseline artifact generation is complete; runtime application and disposable verification are pending.
- **S0-05:** a useful workflow skeleton exists, but the implementation-plan acceptance also calls for unit tests, architecture tests, a container build, and successful PR evidence. These are not established by the current workflow files.
- **S0-06:** tenant isolation and FORCE RLS test assertions have been prepared. Passing runtime evidence and proof that a deliberately broken isolation test fails the CI gate are missing.
- **S0-08:** local credential and Production PostgreSQL TLS controls have been improved. Full-history secret-scan evidence and secret-store deployment evidence are missing.
- **S0-10:** this report now supplies the required persisted gap-analysis document. The former repository artifact was the prompt, not the completed report.
- **Other formal exit checks:** current Compose configuration is not evidence of the full planned one-command environment (API, PostgreSQL, Redis, storage emulator, fake notification gateway, and seed tenant). No PR-to-staging execution is evidenced; provisioning staging is explicitly not in Sprint 0, but the Implementation Plan’s end-to-end exit language should be reconciled with that constraint.

## Final Status

**S0-10 Gap Analysis: COMPLETE as a review deliverable.** The repository/specification comparison identifies confirmed mismatches, controls already implemented, and work deliberately deferred by the approved plan.

**Overall specification alignment: PARTIAL.** This report does not certify full PRD, DDS, AAS, or API Specification compliance. Findings with missing runtime evidence remain unverified rather than passed.

**Sprint-0 exit: NO-GO on the available evidence.** The remaining blockers are execution and acceptance evidence for the database isolation harness and CI pipeline, missing S0-05 checks, unresolved secret-scan evidence, and incomplete proof of the formal local-environment and end-to-end exit criteria. No code, migration, database, or deployment changes were made to produce this report.
