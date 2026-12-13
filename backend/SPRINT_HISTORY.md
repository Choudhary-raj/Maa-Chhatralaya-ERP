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

Completed: tenant-scoped prefix settings, ADMIN/SUPER_ADMIN authorization, configuration-version concurrency checks and transactional audit. Existing codes and counters are preserved when the prefix changes. The settings migration was tested in disposable databases and had not been applied to a persistent database at the last verified checkpoint.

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

- Added an application-level Staff creation service using `IdentifierType.Employee`, `BusinessIdentifierGenerator`, and the existing tenant transaction.
- Staff TenantId is derived from the current user context; EmployeeCode generation and Staff persistence commit or roll back together.
- Added authenticated `POST /api/staff`, restricted to existing `SUPER_ADMIN` and `ADMIN` roles. It accepts FullName and returns StaffId, EmployeeCode, FullName, and TenantId.
- Added a Development-only one-time provisioning command that uses each existing tenant's Student prefix, preserves existing Employee series/counters, and reports missing Student series. It does not add automatic provisioning for new tenants or an API.
- Integration coverage validates sequential EmployeeCode generation, tenant isolation, and composite per-tenant uniqueness.

Validation: Release solution build passed with 0 warnings and 0 errors. The focused Staff API, identifier, and tenant-isolation suite passed 43 tests; the provisioning suite passed 2 tests using disposable PostgreSQL. The guarded command created Tenant 1's `MCH` Employee series with counter 0 in the isolated Development database, and a repeat run confirmed it was unchanged.

## Staff Read MVP - 2026-12-13

- Added tenant-scoped `GET /api/staff` through the existing Staff controller, service, and repository.
- Reused the existing Staff response fields and API envelope; access is restricted to the approved `SUPER_ADMIN` and `ADMIN` roles.
- Added 5 integration cases covering both permitted roles, created-record readback, cross-tenant exclusion, empty results, and denied roles.
- No pagination, update/delete APIs, migrations, or persistent database changes were introduced.

Validation: Release build passed with 0 warnings and 0 errors; focused Staff API and identifier tests passed 12/12 using disposable PostgreSQL.

## Staff-Branch Foundation - 2026-12-13

- Added optional BranchId and a composite tenant-safe relationship with restrictive deletion; existing Staff remain unassigned.
- Validated supplied branches during Staff creation, preserving existing EmployeeCode generation and API contracts.
- Generated `20261213163608_AddStaffBranchAssignment` without applying it to a persistent database.
- Added integration coverage for valid assignment, foreign/missing branches without counter advancement, and database-level cross-tenant rejection. Existing unassigned Staff tests still pass.
- With explicit approval, updated only the disposable test fixture's Branch ownership prerequisite for the existing migration role.

Validation: Release build passed with 0 warnings/errors; focused Staff and database baseline tests passed 19/19. No transfer API or history table was added.

## Student Transfer Application Foundation - 2026-12-13

- Added a tenant-scoped application service using existing repositories and one UnitOfWork transaction; no API or migration was added.
- Transfers move Student Branch/Room/Bed references together, release source occupancy, allocate destination occupancy, retain allocation history, and preserve StudentCode/TenantId/CreatedAt.
- Source Student, ordered source/destination Beds, and source allocation are locked before authoritative state checks and writes.
- Audit logging commits or rolls back with the transfer.

Validation: Release build passed with 0 warnings/errors. Twelve new transfer cases cover same/cross-branch moves, identity/history preservation, occupied/inactive/foreign destination rejection, inconsistent source allocations, competing transfers, and rollback after an audit failure. Together with allocation concurrency and Student isolation regression tests, 42/42 passed in disposable PostgreSQL.

## Student Transfer API - 2026-12-13

- Added `POST /api/students/{id}/transfer` using the existing transfer service and approved `SUPER_ADMIN`, `ADMIN`, and `WARDEN` roles.
- Added request/response DTOs and positive destination-bed validation. Responses include unchanged StudentCode and transaction-captured old/new placement.
- Preserved existing Student routes, transfer locking, rollback, tenant isolation, and allocation history; no migration or schema change was introduced.

Validation: Release build passed with 0 warnings/errors; 57 focused tests passed in disposable PostgreSQL, including 14 new API cases. Live Swagger validation remains separate.

## Student Allocation History API - 2026-12-13

- Exposed `GET /api/students/{id}/allocation-history` through existing allocation services/repositories and approved `SUPER_ADMIN`/`ADMIN` authorization.
- Added a response DTO with StudentCode and chronological active/released allocation entries.
- Kept all joined locations tenant-scoped and retained entries with unavailable references as nullable details. No history table, schema changes, or migrations were added.

Validation: Release build passed with 0 warnings/errors; 70 focused tests passed using disposable PostgreSQL. Thirteen new history cases cover chronological/tie ordering, current and released records, tenant/student isolation, empty history, inactive/unavailable references, authorization, and invalid IDs. Transfer API tests also verify history readback after committed transfers.