# Maa Chhatralaya ERP - Sprint History

---

# v1.0 Foundation

Status: ✅ Completed

Start Date: 2026-12-05
Completion Date: 2026-12-05

Completed:

- Clean Architecture Setup
- API Layer
- Application Layer
- Domain Layer
- Persistence Layer
- Infrastructure Layer

---

# v1.1 Multi Tenant Foundation

Status: ✅ Completed

Completion Date: 2026-12-05

Completed:

- Tenant Management
- Tenant Repository
- Tenant Service
- Tenant Controller

---

# v1.2 Role Management

Status: ✅ Completed

Completion Date: 2026-12-05

Completed:

- System Roles
- RBAC Foundation

---

# v1.3 Authentication

Status: ✅ Completed

Completion Date: 2026-12-06

Completed:

- JWT Authentication
- Login API
- Token Generation

---

# v1.4 User Management

Status: ✅ Completed

Completion Date: 2026-12-06

Completed:

- User CRUD
- Role Assignment
- User Activation / Deactivation

---

# v1.5 Branch Management

Status: ✅ Completed

Completion Date: 2026-12-06

Completed:

- Branch CRUD

---

# v1.6 Hostel Management

Status: ✅ Completed

Completion Date: 2026-12-06

Completed:

- Hostel
- Room
- Bed

---

# v1.7 Student Management

Status: ✅ Completed

Completion Date: 2026-12-06

Completed:

- Student CRUD

---

# v1.8 Bed Allocation

Status: ✅ Completed

Completion Date: 2026-12-06

Completed:

- Allocate Bed
- Deallocate Bed

---

# v2.0 Finance Module

Status: ✅ Completed

Completion Date: 2026-12-06

Completed:

- Fee Structure
- Fee Transactions

---

# v3.0 Operational Modules

Status: ✅ Completed

Completion Date: 2026-12-07

Modules:

- Attendance
- Visitor
- Complaint
- Inventory
- Notification
- Audit Log

---

# v4.0 Reporting Layer

Status: ✅ Completed

Completion Date: 2026-12-07

Reports:

- Student Report
- Occupancy Report
- Fee Collection Report
- Complaint Summary Report

---

# v4.1 Database Completion Sprint

Status: ✅ Completed

Completion Date: 2026-12-07

Completed:

- AddComplaintModule
- AddRemainingModules
- AddOperationalModules

Created Tables:

- Complaints
- Attendances
- Visitors
- InventoryItems
- Notifications
- AuditLogs

---

# v5.0 Dashboard Module

Status: 🔄 In Progress

Start Date: 2026-12-08

Completed:

- DashboardRepository
- DashboardService
- DashboardController

Pending:

- Occupancy Percentage
- Transaction Count
- Total Complaints
- Dashboard Testing

---

# Release Timeline

| Version | Date | Status |
|----------|----------|----------|
| v1.x Core Modules | 2026-12-05 to 2026-12-06 | ✅ |
| v2.0 Finance | 2026-12-06 | ✅ |
| v3.0 Operations | 2026-12-07 | ✅ |
| v4.0 Reports | 2026-12-07 | ✅ |
| v4.1 Database Completion | 2026-12-07 | ✅ |
| v5.0 Dashboard | 2026-12-08 | 🔄 |

---

Last Updated: 2026-12-08
Author: Guruji & Team Maa Chhatralaya

# Sprint v7.7

Goal:
Implement production-grade global exception handling.

Completed:
- Added NotFoundException
- Added BusinessRuleException
- Enhanced ExceptionMiddleware
- Added ErrorCode support
- Added TraceId support

Outcome:
All APIs now return structured error responses.

Build Status:
SUCCESS


# Sprint v7.8

Goal:
Implement structured request logging.

Completed:
- Created RequestLoggingMiddleware
- Added RequestLoggingMiddlewareExtensions
- Registered logging middleware in Program.cs
- Added request duration logging
- Added status code logging
- Added TraceId logging

Outcome:
Every request can now be traced and monitored.

Build Status:
SUCCESS

Commit:
e86b718

v7.7
- Global Exception Framework

v7.8
- Structured Logging Foundation

Next Candidate Sprint
- v8.0 Security Hardening

# Planned Sprint

## v8.0 Security Hardening

Planned:
- JWT Secret Migration
- Rate Limiting
- Account Lockout
- Security Headers

Status:
Planned

---

# Sprint v8.1 - Security Settings

Date: 2026-12-09

Completed:
- Added tenant-scoped user sessions tied to rotating refresh-token families
- Added security profile, password change, session listing, single-session revoke, and revoke-all-except-current APIs
- Enforced session validity for session-bound access JWTs
- Integrated security actions with the existing AuditLogService
- Added SecuritySettingsIntegrationTests
- Generated `AddUserSessions` migration without applying it to a persistent database

Validation:
- Release build succeeded
- Integration tests passed
- `git diff --check` passed

Status: ✅ Implemented; migration deployment remains pending

# Subscription Foundation

Status: ✅ Implemented; migration generated and not applied

Completed:
- Added subscription plans, tenant subscription state, live tenant-scoped usage/limits, and audited SUPER_ADMIN management APIs.
- Migration backfills pre-existing tenants as `Unassigned` with no plan; their access and resource creation remain unrestricted until explicit plan activation/assignment.
- New tenants receive an unrestricted 30-day Starter Trial.
- Added integration coverage for unassigned tenants, automatic trials, plan assignment, and quota enforcement after activation.

Validation:
- Solution build succeeded using an isolated output directory because a running API process held the default build output files.
- Integration tests passed: 50 passed, 0 failed.
- `git diff --check` passed.

The generated `AddSubscriptionFoundation` migration has not been applied to a persistent database.


## Sprint: Security Hardening & SaaS Foundation

Completed:

- Account Lockout
- Refresh Tokens
- Password Reset Flow
- Security Settings
- Reverse Proxy Hardening
- Security Headers
- Subscription Foundation

Results:

Build:
✅ Pass

Tests:
✅ 50/50 Pass

## Security Hardening Update

Date: 2026-12-10

Commit: 57202e2

Completed:
- Added per-IP rate limiting to refresh requests.
- Made login, refresh, and password-reset limits configurable.
- Added structured HTTP 429 responses and Retry-After.
- Added focused rate-limiting integration tests.

Validation:
- Release solution build succeeded.
- Three database-independent HTTP tests passed.
- PostgreSQL-backed rate-limiting validation was blocked because Docker
  was unavailable.

## Tenant Isolation Hardening - Phase 1

Date: 2026-12-10

Status: Implemented and validated; not yet deployed.

Completed:
- Scoped hostel reads, updates, and deactivation to the authenticated tenant while preserving SUPER_ADMIN hostel creation.
- Added tenant-ownership checks for student branch, room, and bed references and room branch references.
- Added HostelTenantIsolationTests, StudentTenantIsolationTests, and RoomTenantIsolationTests.

Validation:
- Release solution build succeeded with 0 warnings and 0 errors.
- Focused tenant-isolation tests: 10 passed, 0 failed.
- Full integration suite: 69 passed, 0 failed, using a disposable PostgreSQL container.
- No migration files were created; existing migrations ran only in the disposable test database.

Remaining at that milestone: bed-to-room ownership validation, student and hostel role-policy review, hierarchy consistency and existing-data review, and broader tenant isolation. Bed ownership and student role restrictions were completed subsequently.

## Security and Allocation Hardening Follow-up

Date: 2026-12-10

Completed:
- Financial authorization restrictions and student endpoint role matrix, with RBAC tests.
- Atomic role-change session and refresh-token revocation, same-role no-op, and login/refresh race protection.
- Required session claims and active-session validation for authenticated JWTs.
- Bed-to-room tenant ownership validation and transactional row locking for allocation and checkout.

Validation:
- Session-claim enforcement: Release build succeeded; 45 targeted and 101 full integration cases passed.
- Bed ownership and allocation: Release build succeeded with 0 warnings and 0 errors; 30 focused concurrency and tenant-isolation cases passed using a disposable PostgreSQL container. The full suite was not rerun for this change.
- No migration was created for these changes. Deployment status was not verified during documentation synchronization.

Remaining: review historical data and hostel role policy, broader tenant isolation, and database-level allocation uniqueness.

# Documentation Synchronization Sprint

Date: 2026-12-10

Status: ✅ Completed

Goal:
Synchronize project documentation with the latest completed implementation and operational evidence.

Completed:
- Closed the Authorization Chapter across Student, Hostel, Bed Allocation, Bed, Room, Attendance, Visitor, Complaint, Inventory, User, and Notification controllers.
- Completed session-bound JWT validation, role-change session revocation, and session claim enforcement.
- Completed student ownership, room ownership, and bed-to-room ownership tenant-isolation validation.
- Completed Postmark email delivery, production provider startup validation, and email configuration hardening.
- Added `/health/live` and `/health/ready` health checks.
- Completed worker exception isolation, multi-tenant reminder coverage, and `BackgroundWorkers__Enabled`.
- Updated `Microsoft.Bcl.Cryptography` and `System.Text.Json` dependencies.
- Executed and documented the restore drill, including backup verification, restore verification, data validation, RPO measurement, and RTO measurement.
- Implemented API, security, email, worker, and database-readiness monitoring signals.
- Verified 171 integration tests passing, 0 failing, 0 skipped.

Preserved:
- All prior sprint history and historical implementation status.

Outstanding operational readiness:
- Development database migration alignment
- Grafana Cloud deployment
- Monitoring dashboard deployment
- Staging environment deployment
- Pilot-customer onboarding readiness
- Notification recipient ownership validation
- Production backup automation

# Sprint 0 Progress Update

Date: 2026-12-11

Completed:
- ✅ S0-10 Gap Analysis. Persisted the repository/specification comparison at `Docs/REFERENCE/S0-10_GAP_ANALYSIS_REPORT.md`.
- ✅ S0-04 Database Baseline artifacts. Generated the additive baseline migration, role/bootstrap and RLS template artifacts without modifying historical migrations or applying a migration to a persistent database.
- ✅ S0-06 Evidence Hardening. Added disposable PostgreSQL fixture and assertions for tenant row identity, cross-tenant read/update denial, runtime-role privileges, and FORCE RLS owner behavior.
- ✅ S0-08 Secrets Governance remediation. Removed development credential defaults, restricted Compose ports to loopback, and enforced Production PostgreSQL `VerifyFull` TLS. Focused TLS tests and Compose configuration validation passed.

Pending acceptance:
- 🟡 S0-05 Pipeline implemented, acceptance pending. PR validation workflow jobs and the disabled staging placeholder are present. CI execution, required-check enforcement, and complete acceptance evidence remain pending.
- 🟡 S0-06 Runtime execution pending. The PostgreSQL-backed baseline/isolation tests have not been run; runtime acceptance evidence remains outstanding.

Sprint-0 exit is not declared complete until pipeline acceptance and S0-06 runtime verification are recorded.

# Sprint-0 Closure

Date: 2026-12-11

Status: ✅ Completed

Completed:
- S0-04 Database Baseline
- S0-05 Pipeline Skeleton
- S0-06 Runtime Verification
- S0-08 Secrets Governance
- S0-10 Gap Analysis

Validation:
- PR Validation succeeded.
- Build succeeded.
- Secret scan succeeded.
- NuGet audit succeeded.
- PostgreSQL integration tests succeeded.
- Migration safety succeeded.
- PR gate succeeded.

# Sprint-1 Security Hardening

Date: 2026-12-11

Status: ✅ Completed

Completed:
- JWT claim alignment.
- Notification recipient ownership validation.
- Tenant isolation evidence review.
- Host startup stabilization.
- Gitleaks false-positive handling.
- Dependency vulnerability remediation.

Validation:
- DatabaseBaselineTests: 3/3 passed.
- Authentication tests passed.
- Host startup tests passed.
- EmailDeliveryTests passed.
- Full integration suite: 189 passed, 0 failed, 0 skipped.
- PR Validation: succeeded.
- PR #1 merged into main.

Current focus:
- Sprint-1 foundation implementation.

# Local Foundation and Reliability Follow-up

Date: 2026-12-12

Status: implemented and validated locally; not a deployment record.

Completed:
- Added tenant execution context and fail-closed EF filters for 16 business entities.
- Made both reminder workers process active tenants in separate tenant scopes.
- Added transactional conditional claims for fee-due and promise-to-pay reminders, retaining notification recipient validation.
- Removed the duplicate Infrastructure JWT token service while retaining the registered Application implementation.
- Consolidated the design-time DbContext factory and required `ConnectionStrings__MigrationConnection`.
- Removed three empty CI workflow placeholders; preserved the PR validation workflow.

Validation:
- Latest solution build: 0 warnings and 0 errors.
- Latest reminder tests: 12 passed.
- Latest full integration suite: 204 passed, 0 failed, 0 skipped.
- Design-time EF tooling was verified with configured and missing migration connections; no persistent migration was applied.
- Remaining workflows passed actionlint with the intentionally disabled staging condition excluded; the cleanup has not yet been validated by GitHub CI.

PostgreSQL application-table RLS and deployment remain separate work. Mixed old and new reminder worker versions require coordinated rollout.

# Development Database and Authentication Validation Closure

Date: 2026-12-12

Status: **Development login blocker CLOSED.**

Completed:
- Isolated Docker PostgreSQL on host port 5433 from Windows PostgreSQL on port 5432.
- Created `maa_chhatralaya_ef_development` and configured Development User Secrets to target it, preserving legacy `maa_chhatralaya` and `compose_pgdata`.
- Applied and verified all 23 existing migrations only in the new database, through `20261211155730_AddS004DatabaseBaseline`.
- Implemented the opt-in Development Authentication Seeder with environment/database guards, current password hashing, normal tenant/trial creation and no existing-account resets.

Validation:
- Solution build: passed, 0 warnings and 0 errors.
- Seed safety guards and existing JWT login regression: 8 passed, 0 failed.
- Live login: HTTP 200; JWT and refresh token issued.
- JWT and active-session validation: `/api/security/profile` returned HTTP 200 using the issued JWT.
- SUPER_ADMIN authorization: `/api/User/admin-test` returned HTTP 200.
- Database readiness: `/health/ready` returned HTTP 200 `Healthy`.
- Verified one active matching refresh-token/session pair and unchanged seed counts on repeat startup.

Evidence references:
- [Development Authentication Seeder](MaaChhatralaya.API/Development/DevelopmentAuthenticationSeeder.cs)
- [Development seed guard tests](MaaChhatralaya.IntegrationTests/DevelopmentAuthenticationSeedTests.cs)
- [JWT login regression](MaaChhatralaya.IntegrationTests/AuthenticationJwtIntegrationTests.cs)
- [Existing migration inventory](MaaChhatralaya.Persistence/Migrations)

No legacy data, credentials, Staging or Production configuration were changed. Seed enablement was process-local, and temporary API processes were stopped. Earlier unseeded/unapplied statements remain historical milestones, not the current state of the new Development database.

# Student Identifier Workstream - 2026-12-13

The following workstream labels preserve the earlier sprint records and do not renumber the project-wide sprint history.

## Sprint-1: Student Identifier Foundation

Completed: NumberSeries, BusinessIdentifierGenerator, StudentCode generation and storage, and the StudentCode backfill migration. The approved local Development backfill produced `MCH-STU-000001` for the existing student.

## Sprint-2: Student Identifier Settings

Completed: tenant-scoped prefix settings, ADMIN/SUPER_ADMIN authorization, configuration-version concurrency checks and transactional audit. Existing codes and counters are preserved when the prefix changes. The settings migration was initially tested in disposable databases and was later applied to the isolated Development database during admission validation below; other environments require separate verification.

## Sprint-3: Student Search by StudentCode

Completed: tenant-scoped, case-insensitive exact lookup, identical 404 responses for foreign and missing codes, existing Student read authorization and Swagger documentation.

Validation: the latest solution build passed with 0 warnings and 0 errors; the full suite passed 290 tests. The user reported that Swagger `GET /api/Student/by-code/MCH-STU-000001` returned HTTP 200; this was not independently rerun during documentation updates.

## Student Admission End-to-End Validation - 2026-12-13

Completed in the isolated Development database:
- Applied and verified the approved `AddNumberSeriesConfigurationVersion` migration.
- Restored Development admin authentication and created vacant Bed 2 (`A2`) in Room 101.
- Created Student 2 with generated StudentCode `MCH-STU-000002`, then allocated Bed 2.
- Verified the Student's Branch, Room, and Bed references, the active BedAllocation, and the Bed's occupied state.
- Added Student creation checks for Room-to-Branch and Bed-to-Room consistency, with focused integration regression cases.

Validation: the live admission and allocation workflow succeeded, readiness returned HTTP 200, and the solution build passed with 0 warnings and 0 errors. The full integration suite was not rerun for the hierarchy-validation changes. These results apply only to the isolated Development database and are not deployment evidence for other environments.

## Staff EmployeeCode Integration - 2026-12-13

- Completed: Staff Foundation, EmployeeCode Platform, Employee NumberSeries Provisioning, and Staff Create API. `AddStaffFoundation` was applied and verified in the isolated Development database.
- Added an application-level Staff creation service using `IdentifierType.Employee`, `BusinessIdentifierGenerator`, and the existing tenant transaction.
- Staff TenantId is derived from the current user context; EmployeeCode generation and Staff persistence commit or roll back together.
- Added authenticated `POST /api/staff`, restricted to existing `SUPER_ADMIN` and `ADMIN` roles. It accepts FullName and returns StaffId, EmployeeCode, FullName, and TenantId.
- Added a Development-only one-time provisioning command that uses each existing tenant's Student prefix, preserves existing Employee series/counters, and reports missing Student series. It does not add automatic provisioning for new tenants or an API.
- Integration coverage validates sequential EmployeeCode generation, tenant isolation, and composite per-tenant uniqueness.

Validated: EmployeeCode generation produced `MCH-EMP-000001`, `MCH-EMP-000002`, and `MCH-EMP-000003`; Staff Create Swagger validation was reported successful by the user. Release solution build passed with 0 warnings and 0 errors. Earlier Staff API, identifier, and tenant-isolation validation passed 43 tests; provisioning passed 2 tests using disposable PostgreSQL. The guarded command created Tenant 1's `MCH` Employee series with counter 0, and a repeat run confirmed it was unchanged before subsequent Staff creation.

Business decisions: Staff and User are separate entities. EmployeeCode format is `{TenantPrefix}-EMP-{Sequence}` with a maximum length of 44; future branch transfers never change it.

## Staff Read MVP - 2026-12-13

- Added tenant-scoped `GET /api/staff` through the existing Staff controller, service, and repository.
- Reused the existing Staff response fields and API envelope; access is restricted to the approved `SUPER_ADMIN` and `ADMIN` roles.
- Added 5 integration cases covering both permitted roles, created-record readback, cross-tenant exclusion, empty results, and denied roles.
- No pagination, update/delete APIs, migrations, or persistent database changes were introduced.

Completed and validated: Staff Read API, including user-reported successful Swagger validation. Release build passed with 0 warnings and 0 errors; earlier focused Staff API and identifier tests passed 12/12 using disposable PostgreSQL.

## Staff-Branch Foundation - 2026-12-13

- Added optional BranchId and a composite tenant-safe relationship with restrictive deletion; existing Staff remain unassigned.
- Validated supplied branches during Staff creation, preserving existing EmployeeCode generation and API contracts.
- Generated `20261213163608_AddStaffBranchAssignment` without applying it to a persistent database.
- Added integration coverage for valid assignment, foreign/missing branches without counter advancement, and database-level cross-tenant rejection. Existing unassigned Staff tests still pass.
- With explicit approval, updated only the disposable test fixture's Branch ownership prerequisite for the existing migration role.

Validation: Release build passed with 0 warnings/errors; focused Staff and database baseline tests passed 19/19. No transfer API or history table was added.

Completed: Staff Branch Foundation implementation. Deferred: rollout of the generated migration to Development or another persistent database. One Staff has at most one current Branch; existing Staff remain valid and unassigned. Future Staff transfers may change the Branch but never EmployeeCode.

## Student Transfer Application Foundation - 2026-12-13

- Completed the tenant-scoped application foundation using existing repositories and one UnitOfWork transaction; the later API milestone reuses it. No migration was added.
- Transfers move Student Branch/Room/Bed references together, release source occupancy, allocate destination occupancy, retain allocation history, and preserve StudentCode/TenantId/CreatedAt.
- Source Student, ordered source/destination Beds, and source allocation are locked before authoritative state checks and writes.
- Audit logging commits or rolls back with the transfer.

Validation: Release build passed with 0 warnings/errors. Twelve new transfer cases cover same/cross-branch moves, identity/history preservation, occupied/inactive/foreign destination rejection, inconsistent source allocations, competing transfers, and rollback after an audit failure. Together with allocation concurrency and Student isolation regression tests, 42/42 passed in disposable PostgreSQL.

## Student Transfer API - 2026-12-13

- Added `POST /api/students/{id}/transfer` using the existing transfer service and approved `SUPER_ADMIN`, `ADMIN`, and `WARDEN` roles.
- Added request/response DTOs and positive destination-bed validation. Responses include unchanged StudentCode and transaction-captured old/new placement.
- Preserved existing Student routes, transfer locking, rollback, tenant isolation, and allocation history; no migration or schema change was introduced.

Completed and validated: Student Transfer API; a transfer executed successfully with unchanged StudentCode and correctly preserved allocation history. Swagger validation was reported successful by the user. Release build passed with 0 warnings/errors; this incremental milestone passed 57/57 focused tests in disposable PostgreSQL, including 14 new API cases.

Business decisions: Student transfers are allowed, including cross-branch moves. StudentCode never changes; Branch/Room/Bed must move atomically. Existing BedAllocation records remain the placement-history foundation, with no StudentTransferHistory table at this stage.

## Student Allocation History API - 2026-12-13

- Exposed `GET /api/students/{id}/allocation-history` through existing allocation services/repositories and approved `SUPER_ADMIN`/`ADMIN` authorization.
- Added a response DTO with StudentCode and chronological active/released allocation entries.
- Kept all joined locations tenant-scoped and retained entries with unavailable references as nullable details. No history table, schema changes, or migrations were added.

Completed and validated: Student Allocation History API and correct allocation-history readback. The user explicitly confirmed successful live Swagger validation during documentation reconciliation. Release build passed with 0 warnings/errors; this incremental milestone passed 70/70 focused tests using disposable PostgreSQL. Thirteen new history cases cover chronological/tie ordering, current and released records, tenant/student isolation, empty history, inactive/unavailable references, authorization, and invalid IDs. Transfer API tests also verify history readback after committed transfers.

Final validation of the 13-Dec-2026 work: 91/91 combined focused package tests passed; Release build had 0 warnings and 0 errors. The earlier 70/70 and 57/57 runs overlap with this package and are not additive or a new full-suite result. Staff Create, Staff Read, Student Transfer, and Student Allocation History Swagger checks are complete based on user-reported evidence, not independently rerun during this documentation update.

Deferred: Staff Branch migration rollout (generated, not applied to a persistent database) and full-suite/CI validation of the package. Allocation History Swagger validation is no longer pending following the user's explicit confirmation.

Future Backlog: Staff transfer history, Student transfer history beyond allocation records, Staff transfer API, and additional ownership/operational workflows; no new history tables at this stage.

## Staff Branch Assignment Workflow - 2026-12-14

- Applied and verified the previously generated `20261213163608_AddStaffBranchAssignment` migration in the isolated Development database only; other environments remain unverified.
- Enabled optional BranchId on Staff Create, added tenant-scoped Staff Edit for FullName and BranchId, and added branch filtering to Staff Read. Null or omitted BranchId on edit clears the current assignment.
- Responses include BranchId, BranchCode, and BranchName. Missing/foreign assignment targets are rejected, while missing/foreign branch filters return an empty list. ADMIN and SUPER_ADMIN may create, read, and edit; no assignment history or dedicated transfer endpoint was added.
- Validation: Release build passed with 0 warnings/errors; full local suite passed 360 tests, 0 failed, 0 skipped. No new migration was created. CI and deployment for this workflow were not verified.
- This milestone supersedes earlier Development migration and Staff edit deferrals without changing their historical results.

## Hostel → Branch Foundation Phase 3A - Main Branch Identity

- Added persistent `IsMainBranch` identity, a Hostel-required check constraint, a filtered unique index, and a PostgreSQL trigger protecting designation and Hostel ownership while allowing renames.
- Exposed the flag in Branch read responses and verified that the create API ignores caller-supplied designation.
- Added disposable-PostgreSQL coverage for uniqueness, required Hostel, false default/backfill, permanent designation, move prevention, and rename behavior.
- Validation: Release solution build passed with 0 warnings and 0 errors; 20 targeted integration/API tests passed. EF reported no pending model changes. The migration was not applied to Development or another persistent database.
- Deferred: automatic Main Branch creation, exactly-one enforcement through creation/mapping, default name/code use, quota exemption, manual deactivation protection, and Development mapping.

## Hostel → Branch Foundation Phase 3B - Auto Create Main Branch - 2026-12-15

- Hostel creation now creates an active `MAIN` / `Main Branch` with `IsMainBranch = true` inside the existing subscription-protected Unit of Work transaction.
- Main Branches are excluded from Branch quota usage; additional user-created Branches remain quota-counted and enforced.
- Disposable PostgreSQL tests verify cross-tenant SUPER_ADMIN creation, rollback when Main Branch insertion fails, and quota behavior.
- Validation: Release solution build passed with 0 warnings and 0 errors; the full integration suite passed 483/483 with 0 skipped in 2m 6s. No migration was applied to Development or another persistent database.
- Deferred: mapping existing Hostels/Branches, manual Main Branch deactivation protection, quota rollout verification, and Hostel/Branch reactivation.

## Hostel → Branch Foundation Phase 3D - Main Branch Deactivation Guard - 2026-12-15

- Added tenant-scoped `PATCH /api/Branch/{id}/deactivate` for SUPER_ADMIN and ADMIN. Parent Hostel locking serializes manual deactivation with branch creation and Hostel cascade deactivation.
- Active Main Branch deactivation requires another active Branch in the same Hostel. Non-Main deactivation and repeated requests for an inactive Branch remain allowed; successful transitions are audited.
- The Hostel cascade continues to use its direct bulk update path and bypasses the manual guard.
- Validation: Release solution build passed with 0 warnings/errors; focused Branch/Hostel tests passed 25/25. The first full run had one unrelated concurrent balance-transfer failure; that test passed alone and the full rerun passed 489/489, 0 skipped.
- No migration was created or applied to Development or another persistent database. Existing Main Branch mapping and Hostel/Branch reactivation remain deferred.

## HostelCode Uniqueness Foundation - 2026-12-15

- Added tenant-scoped HostelCode validation for Hostel creation and update; inactive Hostels reserve their codes.
- Added unique index `UX_Hostels_TenantId_HostelCode` and migration `20261215170026_AddHostelCodeUniqueness`.
- Integration tests verify cross-tenant reuse, inactive-hostel reservation, and database-level duplicate rejection.
- Validation: Release solution build passed with 0 warnings and 0 errors; full disposable-PostgreSQL integration suite passed 493/493 with 0 skipped.
- The migration was applied only by the disposable integration-test fixture, not to Development or another persistent database. Duplicate Development codes must be resolved before rollout. `HOSTELCODE-MAIN` generation remains deferred. (Update 2026-12-16: the duplicate was resolved and the migration applied to Development; see 'Hostel → Branch Development Rollout - 2026-12-16'.)

## HOSTELCODE-MAIN Generation - 2026-12-15

- New application-created Main Branches now use `${HostelCode}-MAIN`; existing Branch codes remain unchanged, including Branch 1's legacy `MAIN`.
- HostelCode is limited to 45 characters to fit the generated BranchCode within the existing 50-character column. Create and update requests reject longer codes.
- Generated migration `20261215175111_LimitHostelCodeForMainBranchCode` changes the HostelCode column length only and preserves nullability.
- Validation: Release solution build passed with 0 warnings and 0 errors; full disposable-PostgreSQL integration suite passed 494/494 with 0 skipped.
- The migration was applied only by the disposable integration-test fixture, not to Development or another persistent database. Existing duplicate or overlength values must be resolved before rollout. No mapping or cleanup was performed. (Update 2026-12-16: the Development duplicate was resolved; see 'Duplicate HostelCode Resolution - 2026-12-16'.) (Update 2026-12-16: applied to Development; see 'Hostel → Branch Development Rollout - 2026-12-16'.)

## Inactive Hostel Main Branch Provisioning - 2026-12-15

- Added a tenant-scoped provisioning operation that locks the parent Hostel and checks for an existing Main Branch, including inactive Main Branches.
- When missing, it creates `${HostelCode}-MAIN` / `Main Branch` transactionally, with `IsActive` matching the Hostel. Existing branches are not changed, and repeated calls are no-ops after creation.
- Integration coverage verifies active and inactive Hostels, rerun idempotency, preservation of existing branches, tenant isolation, and rollback on insert failure.
- Validation: Release solution build passed with 0 warnings and 0 errors; the full disposable-PostgreSQL integration suite passed 499/499 with 0 skipped.
- No migration was created or applied to Development or another persistent database; no mapping or rollout was executed.

## End-of-Day Summary - 2026-12-15

- Completed: HostelCode uniqueness foundation (application validation, create/update checks, repository support); HostelCode unique-index migration created and validated; `HOSTELCODE-MAIN` generation with Branch 1 `MAIN` kept as the legacy exception; HostelCode limited to 45 characters so the generated code fits BranchCode(50); transactional, idempotent, tenant-scoped Main Branch provisioning for active and inactive Hostels.
- Validation: Release build passed; 499/499 integration tests passed.
- Development database untouched: no rollout, no mapping, no migration applied. Nothing committed or pushed. (Update 2026-12-16: superseded; committed, pushed and rolled out to Development. See 'Hostel → Branch Development Rollout - 2026-12-16'.)
- Carried forward: commit scope isolation on a dedicated feature branch (current branch `main`, 177 worktree entries, 80 untracked files); Development HostelCode duplicate `string` (Hostels 1 and 2) to be corrected before the unique index can be applied; proven Development backup; push and CI approval. (Update 2026-12-16: the HostelCode duplicate was resolved by deleting dummy HostelId 1, and backups were created before the deletion.) (Update 2026-12-16: commit isolation, the duplicate and the backup proof are resolved, and the branch was pushed; CI results are not recorded. See 'Hostel → Branch Development Rollout - 2026-12-16'.)
- Next session starts with Pre-Commit Verification: create `feature/hostel-branch-foundation`, isolate Hostel → Branch files, review staged changes, commit that stream, no push without approval. (Update 2026-12-16: completed.)

## Duplicate HostelCode Resolution - 2026-12-16

- After Raj's business approval, dummy HostelId 1 (inactive, HostelCode `string`) was deleted from the Development database, replacing the earlier rename plan. Development contains dummy/test data only.
- Backups were created first and stored outside the repository (restore not yet test-verified). Hostels now holds HostelId 2 and 3; duplicate HostelCode checks return zero rows; migration history still 35 rows. (Update 2026-12-16: HostelId 2 was later deleted, a later backup set passed a restore test, and history is now 39 rows.)
- The HostelCode duplicate blocker is resolved. No code, migration or schema changed, and the four Hostel → Branch migrations are still not applied to Development. (Update 2026-12-16: applied later that day.)

## Hostel → Branch Development Rollout - 2026-12-16

Development database `maa_chhatralaya_ef_development` only (dummy/test data). Raj approved each step.

1. Pushed `feature/hostel-branch-foundation` with docs commit `71a5419` (9 stacked commits over `main` `30862db`); no force push, rebase or amend.
2. Read-only rollout readiness review, then a mapping script draft; a read-only dependency check found no references to dummy HostelId 2 (active, `string`).
3. Took three backups (HostelId 2 INSERT, Hostels table INSERTs, full dump), then deleted HostelId 2 in one guarded single-row delete. Hostel 3 (`MCMH001`) is the only hostel. The mapping script was revised to v2 (Branch 1 → Hostel 3 only).
4. Restore test passed: the full dump and both SQL backups restored into scratch databases (dropped afterwards) and matched Development, apart from the expected Hostels difference.
5. Applied the four Hostel → Branch and HostelCode migrations one at a time, each without error; migration history went from 35 to 39 rows and the new schema objects were verified.
6. Ran mapping script v2 after a further full dump: a rolled-back dry run, then one committed guarded UPDATE setting Branch 1 to HostelId 3 with `IsMainBranch = true`. All post-checks passed; the row counts of all 33 tables were unchanged.

No code changed. Validation at `0ade724`: Release build 0 warnings/errors, 499/499 tests. Remaining work is tracked in `TECHNICAL_DEBT.md`.

## Wing/Floor Foundation - 2026-12-16

Branch `feature/wing-floor-structure`. Raj, Product Owner, approved the scope and each commit. Decisions: `DECISIONS_LOG.md`, 'Wing and Floor Optional Hierarchy Levels', 'Wing and Floor Foundation Implementation Complete' and 'Branch and Hostel Lifecycle Protection for Active Wings/Floors'.

Status: implementation complete and committed. The local branch matches its remote-tracking ref `origin/feature/wing-floor-structure`, based on local refs without a fetch. No PR, not merged, not deployed. (Update 2026-12-17: merged through PR #4 `eafdf21` and PR #5 `87da31b`, and rolled out to Development only; see 'Wing/Floor Development Rollout and Lifecycle Validation - 2026-12-17'.)

Commits, in order:
1. `0b86356` docs: design, implementation plan and the optional Wing/Floor decision.
2. `3e5f142` schema: `Wings`, `Floors`, nullable `Rooms.FloorId`, tenant/branch composite foreign keys, uniqueness indexes, runtime-role grants and tenant filters. Migration `20261216094311_AddWingFloorStructure`.
3. `2fa21cb` permissions: 10 `structure.*` codes with one policy per code. Migration `20261216103129_AddStructurePermissions` adds 10 catalog rows and 20 grants (SUPER_ADMIN, ADMIN).
4. `28a67a5`: shared `NameNormalizer`, Wing and Floor repositories, duplicate checks and unique-violation translation.
5. `452768d`: `WingService` and `FloorService` (lifecycle rules, idempotency, audit on state change).
6. `ba4788e`: DTOs, validators, `WingController` and `FloorController` with permission policies and no role gates.
7. `ceefb2f` fix: `AsNoTracking` on Wing and Floor `GetByIdAsync`.
8. `92948ee`: `PATCH api/Room/{id}/floor`, structure fields on `RoomResponse`, `floorId`/`wingId` room-list filters, and `WingName`/`FloorName` in the student report.
9. `349c14b`: concurrency and tenant-isolation hardening. Branch and Hostel deactivation return 409 while active Wings or Floors exist.
10. `edbe760` docs: completion and lifecycle rules.
11. `21f3fe4` fix: ordering moved before the `RoomStructureView` projection in `RoomRepository.cs`. This resolves the HTTP 500 on `GET /api/Room` and the 4 `RbacIntegrationTests` role-matrix failures introduced by `92948ee` (631/635 at `92948ee`).

Validation (tests only):
- Release build: 0 warnings, 0 errors.
- Full integration suite: 669/669 passed on disposable Testcontainers PostgreSQL databases.
- Progression: 543 → 591 → 610 → 632 → 669.
- The 669/669 run used the working tree that already contained the `RoomRepository.cs` fix later committed as `21f3fe4`. The `21f3fe4` commit message also reports a full-suite pass.
- The documentation synchronization that added this entry did not re-run the build or tests.
- Coverage includes tenant isolation (composite foreign keys reject direct cross-tenant writes with 23503), permission policies, idempotency, the Hostel and Branch blocks, and concurrency without deadlock.

Persistent database deployment: none.
- `20261216094311_AddWingFloorStructure` and `20261216103129_AddStructurePermissions` are NOT APPLIED to Development or any other persistent database. The Development database was not touched.
- Development remains at 39 applied migrations (latest `20261215175111_LimitHostelCodeForMainBranchCode`). Staging and Production do not exist.
- (Update 2026-12-17: superseded for Development. Both migrations are applied; Development is at 41/41 with 0 pending. See the entry below.)

Remaining (each needs Raj's approval):
- PR and merge.
- Apply the two migrations to Development, after a `pg_dump` backup.
- D3 Room/Bed foreign-key hardening.
- Open questions: moving Rooms with occupied beds; deactivating a Floor whose Rooms are all inactive.
- Runtime-role and RLS validation.
- Permission-code migration of the Hostel and Branch endpoints.
- Wing- and Floor-based reports and UI.
- Commit the `Docs/REFERENCE` → `Docs/WORKING` move.
- (Update 2026-12-17: PR and merge done (PR #4 `eafdf21`, PR #5 `87da31b`); both migrations applied to Development after a verified backup; the `Docs/REFERENCE` → `Docs/WORKING` move committed as `ff96aa9`. The other items remain open.)

See `PROJECT_STATUS.md`, 'Status Update 2026-12-16 - Wing/Floor Foundation' and 'Wing/Floor Documentation Synchronization - 2026-12-16'.

## Wing/Floor Development Rollout and Lifecycle Validation - 2026-12-17

Development database `maa_chhatralaya_ef_development` only (dummy/test data). Raj approved each step. Not a Production or Staging deployment.

1. Merges: PR #3 `95bd381` (hostel-branch-foundation), PR #4 `eafdf21` (reactivation and Wing/Floor implementation), PR #5 `87da31b` (documentation).
2. Backup: fresh full dump `maa_chhatralaya_ef_development-before-wing-floor-20261217-000113.dump` (119,303 bytes, SHA-256 `61f11024…c1e8db`), verified with `pg_restore -l`. Not restore-tested.
3. Migrations: `20261216094311_AddWingFloorStructure`, then `20261216103129_AddStructurePermissions`, one at a time, each exit 0. History 39 → 41; pending 0. Schema, foreign keys, indexes and application-role grants verified; existing row counts unchanged.
4. Permissions: 10 `structure.*` definitions added (catalog 3 → 13); 10 grants to the existing SUPER_ADMIN role (grants 3 → 13). Development has no ADMIN role, so no ADMIN grants exist there.
5. Runtime tests through the Development API (existing SUPER_ADMIN; seeding and background workers disabled; each write sent once):
   - Read-only smoke test: endpoints registered, `GET /api/Wing/branch/1` 200 with an empty list, unauthenticated requests 401.
   - Wing creation: Wing 1 "Test Wing A" (`TEST-WA`), 200, audit entry 9.
   - Floor creation: Floor 1 "Test Floor 1" under Wing 1, 200, audit entry 10.
   - Room 101 first-time floor assignment: `FloorId` NULL → 1, 200, audit entry 11; Beds, BedAllocations and Students unchanged (full-record comparison).
   - Floor 1 deactivation: 409 `BUSINESS_RULE` "Floor cannot be deactivated while it has active rooms (1)."; no change.
   - Wing 1 deactivation: 409 `BUSINESS_RULE` "Wing cannot be deactivated while it has active floors (1)."; no change.
6. Automated lifecycle validation: `WingFloorHardeningTests` 34/34 passed, 0 failed, 0 skipped, on disposable Testcontainers databases (Main Branch guard order, Wing and Floor blocks, Branch and Hostel 409, Hostel cascade, tenant isolation, concurrency). Development was identical before and after the run.

Distinction: items 3-5 changed or exercised the persistent Development database; item 6 ran only on disposable test databases. Branch and Hostel Wing/Floor protection was validated by automated tests, not by live Development requests (Branch 1 is the only and Main Branch, so its Main Branch guard answers first).

Remaining limitations: ADMIN grants untested in persistent Development; moving an occupied Room between Floors is undecided; a full restore drill of the pre-migration backup is not completed; `AddStructurePermissions` can be rolled back only by restoring the backup. Development test data (Wing 1, Floor 1, Room 1 on Floor 1) remains; keeping or deactivating it is open.

Later on 2026-12-17:
- PR #6 merged as `aac49c8` (documentation of this rollout, commit `bfaf145`); local `main` fast-forwarded to `origin/main` at `aac49c8`.
- Governance: the Guruji-Raj Continuity Protocol was recorded in `AI_CONTEXT.md` (roles, Verify → Implement → Build → Test → Validate → Close, anti-loop, document authority, Git rules, session startup), with a dated clarification of 'Team Role Definitions' in `DECISIONS_LOG.md`.
- Wing/Floor lifecycle stream: CLOSED. Open items carried forward are listed in `PROJECT_STATUS.md`, 'Documentation and Governance Reconciliation - 2026-12-17'.

## E1/D1 Negative Fee Assignment Amount Fix - 2026-12-17

- Found in a read-only audit and reproduced on a disposable clone: a negative fee assignment was accepted and then broke financial reads.
- Added the application guard, the `20261217055901_AddAssignedAmountCheckConstraint` migration and regression tests. Release build passed with 0 warnings/errors; full integration suite 675/675.
- Development backup taken and restore-verified; migration applied after Raj's authorization (42/42). Zero amount remains accepted.
- Recorded Raj's Annual Fee Structure principles (not implemented).
- Not committed or pushed. No Production deployment.

## PR #7 - Attendance, Time Zones and RBAC Protection - 2026-12-17

- Merged as `68b0f28`: `ddc2cc7` (negative fee assignment amount), `656959e` (SUPER_ADMIN protection), `9505df5` (attendance date 500 fix, Hostel time zones, dashboard attendance figures), `1bbc01c` (one attendance record per student per day). This supersedes 'Not committed or pushed' in the E1/D1 entry above.
- Full integration suite 801/801 on disposable databases; CI results not verified.
- Development: 44 migrations; time zone update, attendance marking and duplicate rejection validated through the API.
- Pending: attendance correction. (Update 2026-12-18: completed; see below.)

## PR #9 and PR #10 - Attendance Correction and Primary ADMIN - 2026-12-18

- PR #9 (`3cc0b60`, merge `5ef0e83`): audited attendance correction with mandatory reason, append-only history and version-based concurrency protection.
- PR #10 (`cf22f6c`, merge `7e7e37a`): built-in ADMIN provisioning, one Primary ADMIN per tenant with SUPER_ADMIN-only designation and history, and a tenant-safe composite foreign key.
- A deadlock between Primary ADMIN replacement and a concurrent sign-in was reproduced in a test and fixed before merge.
- Release build passed; 870/870 integration tests on `7e7e37a`. PR #10 validation succeeded in CI.
- Development: 47/47 migrations; existing users and data preserved. Backup verified as readable; restore drill not performed.
- Pending: first ADMIN user and runtime designation, account recovery decision, scoped RBAC, role-change deadlock review.
