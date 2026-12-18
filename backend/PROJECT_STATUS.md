# Maa Chhatralaya ERP

## Technology Stack

- .NET 10
- ASP.NET Core Web API
- Entity Framework Core
- PostgreSQL
- JWT Authentication
- Role Based Authorization (RBAC)
- Clean Architecture

---

# Architecture

## API Layer

MaaChhatralaya.API

## Application Layer

MaaChhatralaya.Application

## Domain Layer

MaaChhatralaya.Domain

## Persistence Layer

MaaChhatralaya.Persistence

## Infrastructure Layer

MaaChhatralaya.Infrastructure

---

# Database Status

## Tables

✅ tenants
✅ system_roles
✅ users
✅ branches
✅ staff (Staff Foundation applied to the isolated Development database; BranchId rollout pending)

✅ Hostels
✅ Rooms
✅ Beds
✅ Students

✅ BedAllocations

✅ FeeStructures
✅ FeeTransactions

✅ Complaints
✅ Attendances
✅ Visitors
✅ InventoryItems
✅ Notifications
✅ AuditLogs

✅ __EFMigrationsHistory

---

# Authentication

✅ JWT Authentication
✅ Refresh Token Rotation and Revocation
✅ Password Reset and Authenticated Password Change
✅ Password Strength Validation

## Roles

✅ SUPER_ADMIN
✅ ADMIN
✅ WARDEN
✅ ACCOUNTANT
✅ STUDENT

---

# Core Modules

## User Management

✅ Tenant
✅ Role
✅ User

## Hostel Management

✅ Hostel
✅ Room
✅ Bed

## Student Management

✅ Student CRUD

## Bed Allocation

✅ Allocate Bed
✅ Deallocate Bed

---

# Finance Module

## Fee Structure

✅ Create
✅ Get
✅ Update

## Fee Collection

✅ Create Transaction
✅ Finance Report

---

# Operations Modules

## Attendance

✅ Mark Attendance
✅ Student Attendance History
✅ Date Wise Attendance

## Visitor

✅ Check In
✅ Check Out
✅ Visitor History

## Complaint

✅ Raise Complaint
✅ Complaint History
✅ Resolve Complaint

## Inventory

✅ Create Item
✅ Get All Items
✅ Get By Id

## Notification

✅ Create Notification
✅ My Notifications
✅ Mark As Read

## Audit Log

✅ Recent Audit Logs

---

# Reports

## Student Report

✅ Student
✅ Branch
✅ Room
✅ Bed

Endpoint:

GET /api/Report/students

---

## Occupancy Report

✅ Total Beds
✅ Occupied Beds
✅ Vacant Beds
✅ Occupancy %

Endpoint:

GET /api/Report/occupancy

---

## Fee Collection Report

✅ Total Collection
✅ Transaction Count
✅ Average Transaction

Endpoint:

GET /api/Report/fees

---

## Complaint Summary Report

✅ Total Complaints
✅ Open Complaints
✅ Resolved Complaints

Endpoint:

GET /api/Report/complaints

---

# Dashboard

Status: IN PROGRESS

## Current KPIs

✅ Total Students
✅ Total Beds
✅ Occupied Beds
✅ Vacant Beds
✅ Open Complaints
✅ Visitors Inside Campus
✅ Total Collection

Endpoint:

GET /api/Dashboard/summary

---

# EF Core

## Applied Migrations

✅ InitialCreate
✅ AddRooms
✅ AddBeds
✅ AddStudents
✅ AddBedAllocation
✅ AddFeeTransactions
✅ AddFeeStructure
✅ AddHostelModule
✅ AddComplaintModule
✅ AddRemainingModules
✅ AddOperationalModules

---

# Current Sprint

v5.0 Dashboard Module

### Completed

✅ Security Hardening Phase

✅ SaaS Subscription Foundation

✅ Trial System

✅ Subscription Quota Enforcement

✅ Tenant Subscription Management

✅ Session Management

✅ 50 Integration Tests Passing
---

# Next Roadmap

## Dashboard Improvements

- Occupancy Percentage
- Transaction Count
- Total Complaints

## Advanced Reports

- Attendance Report
- Visitor Analytics
- Inventory Report
- Audit Report

## Frontend

- React Admin Panel
- Dashboard Widgets
- Charts & KPI Cards

---

# Project Status

Backend Completion: ~90%

Database Completion: 100%

Reporting Completion: 100%

Dashboard Completion: 70%

Frontend Completion: 0%

## Latest Completed Milestones

### Security Status

Completed:
- JWT Authentication
- RBAC
- Multi-Tenant Isolation
- Audit Trail
- Global Exception Framework
- Structured Request Logging
- Configurable IP-based rate limiting for login, refresh, and password reset (commit 57202e2)
- Structured HTTP 429 responses with Retry-After

Pending:
- JWT Secret Migration
- Rate-limiting deployment review for shared IPs and multiple instances
- Account Lockout
- Security Headers

### v7.7 - Global Exception Framework

Completed:
- Custom NotFoundException
- Custom BusinessRuleException
- Enhanced Global Exception Middleware
- ErrorCode support in API responses
- TraceId support for troubleshooting
- Structured error response format

Impact:
- Consistent API error handling
- Better debugging and production diagnostics
- Foundation for standardized error management

### v7.8 - Structured Logging Foundation

Completed:
- RequestLoggingMiddleware
- Request logging extension
- Request execution time tracking
- HTTP status code logging
- TraceId logging
- Serilog integration enhancement

Impact:
- Improved observability
- Faster troubleshooting
- Production monitoring foundation

---

# Security Settings Module

Status: ✅ Implemented and integration-tested

Completed:
- Security profile and active-session endpoints
- Password change with current-password verification and session invalidation
- Session-specific and all-other-session revocation
- Session-bound JWT validation and audit events
- `AddUserSessions` migration generated; pending controlled deployment

The migration has not been applied to a persistent database.

## Reverse Proxy and Security Headers

Status: ✅ Implemented

- Added allowlist-based forwarded-header handling for configured proxy IPs and CIDRs; empty allowlists do not trust forwarded headers.
- Forwarded client IP processing occurs before rate limiting.
- Added warning logs for malformed forwarded headers and forwarded headers from untrusted peers.
- Enabled HTTPS redirection, one-year HSTS outside Development, and configurable CSP plus standard security headers.
- Added integration coverage for all configured security headers.

Deployment must populate the proxy allowlist with the actual ingress peer addresses before relying on forwarded client IPs or forwarded HTTPS scheme.

## Subscription Foundation

Status: ✅ Implemented; migration generated, not applied

- Existing tenants are backfilled to `Unassigned` with no plan and continue normal operation without quota enforcement or feature restrictions.
- New tenants receive a 30-day Starter Trial; trial resource creation is unrestricted.
- SUPER_ADMIN can review tenant usage, assign plans, manage trial duration, and change subscription status. Quotas are enforced only after explicit SUPER_ADMIN activation/assignment.
- Subscription usage is calculated from live, tenant-scoped counts.
- `AddSubscriptionFoundation` has not been applied to a persistent database. Billing/payment processing is not included.

## Tenant Isolation Hardening - Phase 1

Status: Implemented and validated; not yet deployed.

- Hostel list, lookup, update, and deactivation are scoped to the current tenant; foreign hostels return not found. SUPER_ADMIN hostel creation for a specified tenant remains available.
- Student creation checks that the specified branch, room, and bed belong to the current tenant. Room creation checks branch ownership. Foreign and nonexistent references receive the same not-found response.
- Release build succeeded with no warnings. The 10 focused tenant-isolation cases and all 69 integration cases passed using a disposable PostgreSQL container.
- Subsequent work completed bed-to-room ownership validation and student role restrictions. Hostel role-policy review, relationship consistency checks, existing-data review, and broader tenant-isolation review remain.

## Student Authorization

Student endpoint role restrictions are implemented: SUPER_ADMIN, ADMIN, and WARDEN can create and update; SUPER_ADMIN, ADMIN, ACCOUNTANT, and WARDEN can read; and only SUPER_ADMIN and ADMIN can deactivate. Student self-service and ownership mapping are not implemented. Existing tenant isolation remains in effect.

## Financial Authorization

SUPER_ADMIN, ADMIN, and ACCOUNTANT can access fee assignment, collection, and finance ledger endpoints. They can also create and update recovery cases; WARDEN may additionally read recovery cases and their dashboard. STUDENT is denied these endpoints. Fee structure endpoints use the same financial roles, while report and dashboard controllers remain SUPER_ADMIN-only. RBAC integration tests cover the role matrix, anonymous requests, and denied writes.

## Session and Bed Allocation Hardening

- Role changes lock the user and atomically update the role and revoke that user's active refresh tokens and sessions; assigning the same role does not revoke sessions. Login issuance checks the authenticated role against the locked database row.
- Authenticated JWTs require a positive session ID and an active session belonging to the current user and tenant. Missing, malformed, inactive, or foreign sessions are rejected.
- Bed creation checks room ownership, with the same not-found response for foreign and missing rooms.
- Bed allocation and checkout use the existing unit of work and tenant-scoped PostgreSQL row locks. Allocation, occupancy, and audit changes commit or roll back together. Bed updates do not restore stale occupancy.
- New bed allocations reject inactive students after the tenant-scoped Student row is locked. Existing allocations and checkout behavior are unchanged. Release build passed with 0 warnings/errors and the full local suite passed 372/372 tests.
- The session-claim change passed 45 targeted and 101 full integration tests. The later bed-allocation change passed a Release build and 30 focused concurrency and tenant-isolation tests; the full suite was not rerun for that change.
- These changes do not add database uniqueness constraints or repair historical data. Deployment status must be confirmed independently.

## Next Priority

Super Admin SaaS Portal

Planned Features:

- Tenant Registry
- Subscription Administration
- Trial Management
- Usage Analytics
- Suspend / Activate Tenant

## Documentation Synchronization Status - 2026-12-10

Status: Implementation baseline significantly complete; operational readiness work remains.

### Completed

- Authorization Chapter closed across Student, Hostel, Bed Allocation, Bed, Room, Attendance, Visitor, Complaint, Inventory, User, and Notification controllers.
- Session Security Hardening completed: session-bound JWT validation, role-change session revocation, and session claim enforcement.
- Tenant Isolation Hardening completed for student ownership, room ownership, and bed-to-room ownership validation.
- Email delivery completed with `PostmarkEmailService`, production provider selection, and startup configuration validation.
- Health endpoints completed: `/health/live` and `/health/ready`.
- Worker reliability completed with exception isolation, multi-tenant reminder coverage, and `BackgroundWorkers__Enabled`.
- Dependency security remediation completed for `Microsoft.Bcl.Cryptography` and `System.Text.Json`.
- Restore drill completed with backup verification, restore verification, data validation, RPO measurement, and RTO measurement.
- Monitoring implementation completed for API, security, email, worker, and database readiness signals.
- Verified integration test baseline: 171 passing, 0 failing, 0 skipped.

### Outstanding Operational Readiness

1. Development database migration alignment
2. Grafana Cloud deployment
3. Monitoring dashboard deployment
4. Staging environment deployment
5. Pilot-customer onboarding readiness
6. Notification recipient ownership validation
7. Production backup automation

## Sprint 0 Status - 2026-12-11

- ✅ **Sprint-0 Complete.** Database baseline, pipeline skeleton, runtime verification, secrets governance, and gap analysis are complete.
- ✅ S0-04 Database Baseline.
- ✅ S0-05 Pipeline Skeleton.
- ✅ S0-06 Runtime Verification.
- ✅ S0-08 Secrets Governance.
- ✅ S0-10 Gap Analysis.

## Sprint-1 Security Hardening - Complete

Status: ✅ Completed and merged through PR #1

Completed:
- JWT claim alignment across tenant and role checks.
- Notification recipient ownership validation for same-tenant recipients.
- Tenant isolation evidence review.
- Host startup stabilization.
- Gitleaks false-positive handling.
- Dependency vulnerability remediation.

Validation evidence:
- DatabaseBaselineTests: 3/3 passing.
- Authentication tests passing.
- Host startup tests passing.
- EmailDeliveryTests passing.
- Full integration suite: 189 passed, 0 failed, 0 skipped.
- Build, secret scan, NuGet audit, PostgreSQL integration tests, migration safety, PR validation, and PR gate all succeeded.

## Current Sprint Focus

**Sprint-1 foundation implementation**

Operational delivery now continues with the Sprint-1 implementation foundation, while the open architectural, backup, and test-host debt items remain tracked separately.

Sprint-0 exit remains pending S0-05 acceptance and S0-06 runtime evidence.

## Local Foundation Update - 2026-12-12

Status: implemented and validated locally; these changes are not evidence of deployment.

- Tenant isolation: tenant execution context and fail-closed EF query filters cover 16 business entities. Authentication and platform entities retain their existing handling; PostgreSQL RLS on application tables remains separate work.
- Worker isolation: reminder workers enumerate active tenants and process each tenant in a separate scope with its own tenant context.
- Reminder concurrency: fee-due and promise-to-pay reminders use conditional claims and a tenant transaction so notification writes and claims commit or roll back together. Same-tenant active-recipient validation remains in place.
- JWT cleanup: the duplicate Infrastructure token service was removed; the registered Application implementation remains in use.
- Design-time database factory: one factory remains and requires `ConnectionStrings__MigrationConnection`; runtime configuration is unchanged.
- CI cleanup: the three empty workflow placeholders were removed locally. The existing PR validation workflow is unchanged; GitHub validation of this cleanup remains pending.

Latest local validation: solution build passed with 0 warnings and 0 errors; the full integration suite passed 204/204. No RLS migration was created for these changes. Coordinate worker rollout because older instances do not use the new claim protocol.

## Development Database Alignment - 2026-12-12

- Docker PostgreSQL is isolated on `127.0.0.1:5433` from Windows PostgreSQL on port 5432.
- Development User Secrets now target `maa_chhatralaya_ef_development`. The legacy `maa_chhatralaya` database and `compose_pgdata` volume were preserved.
- All 23 existing migrations were applied only to the new database, through `20261211155730_AddS004DatabaseBaseline`. Login/security tables and user lockout/password-change columns were verified.
- The baseline prerequisite role `maa_chhatralaya_app` was created with NOLOGIN and no administrative privileges; no legacy-database grants were added.
- Solution build passed with 0 warnings/errors, and the Development API returned HTTP 200 `Healthy` from `/health/ready`.
- No users were seeded. Successful user login remains unverified and requires separately approved development seed data. These results do not establish Staging or Production alignment.

## Development Authentication Seed - 2026-12-12

- Added explicit opt-in authentication seeding restricted to Development and `127.0.0.1:5433/maa_chhatralaya_ef_development`.
- Seeded one `DEV_AUTH` tenant with the normal Starter trial, one global `SUPER_ADMIN` role, and one active `dev-admin` user through the existing tenant and user services.
- The password is generated privately and held in Development User Secrets as `DevelopmentSeed:Password`; no credentials are stored in source or logged.
- Validation: build passed without warnings/errors; 7 seed guard tests passed; login, authenticated security profile, SUPER_ADMIN authorization and readiness returned HTTP 200. One active matching refresh-token/session pair was verified.
- Repeating opt-in startup left one user, tenant, SUPER_ADMIN role and session. No existing account was reset or elevated.
- Seed enablement was process-local for validation only, and the temporary API was stopped. Legacy, Staging and Production databases were not seeded.

## Development Login Blocker Closure - 2026-12-12

Status: **Development login blocker CLOSED.**

- Development database alignment is complete: Docker PostgreSQL uses `127.0.0.1:5433`, and Development User Secrets target the new EF-aligned `maa_chhatralaya_ef_development` database.
- All 23 existing migrations were successfully applied and verified in that database, through `20261211155730_AddS004DatabaseBaseline`. The legacy database and its volume were preserved.
- The opt-in Development Authentication Seeder supplies one tenant with its normal Starter trial, one global SUPER_ADMIN role and one active development admin, using current password hashing and service behavior.
- Live validation succeeded: login returned HTTP 200 and issued JWT/refresh tokens; the issued JWT passed session-backed authentication at `/api/security/profile` and SUPER_ADMIN authorization at `/api/User/admin-test`, both HTTP 200.
- `/health/ready` returned HTTP 200 `Healthy`. One active matching refresh-token/session pair was verified; repeating seed startup created no duplicates.
- Build passed with 0 warnings/errors. Focused validation passed 8/8 tests: 7 seed guards and the existing JWT login regression test. This is not a new full-suite result.

Evidence references: [DevelopmentAuthenticationSeeder](MaaChhatralaya.API/Development/DevelopmentAuthenticationSeeder.cs), [seed guard tests](MaaChhatralaya.IntegrationTests/DevelopmentAuthenticationSeedTests.cs), and [JWT login regression test](MaaChhatralaya.IntegrationTests/AuthenticationJwtIntegrationTests.cs). Validation was local only; Staging and Production readiness are not established by this closure.

## Student Identifier Platform - 2026-12-13

### Current Completed Features

- Student Identifier Foundation: tenant/type NumberSeries, BusinessIdentifierGenerator, StudentCode generation and storage.
- Student Identifier Settings: authenticated tenant prefix read/update, concurrency protection and transactional audit.
- Student Search: exact, case-insensitive StudentCode lookup scoped to the authenticated tenant.

The identifier lifecycle supports **Generate → Store → Configure → Search**. The StudentCode backfill migration was completed in the approved local Development database; the existing student was verified as `MCH-STU-000001`.

Earlier Student Identifier validation: solution build passed with 0 warnings and 0 errors; 290 tests passed. The user reported Swagger validation of `GET /api/Student/by-code/MCH-STU-000001` returning HTTP 200. This report was not independently rerun during documentation updates.

## Student Admission Validation - 2026-12-13

- Applied and verified `AddNumberSeriesConfigurationVersion` in the isolated Development database only. Do not infer migration state for other environments.
- Restored Development admin authentication and completed one live admission: Bed 2 (`A2`), Student 2 (`MCH-STU-000002`), and active BedAllocation 2. Readback confirmed the Student references the expected Branch, Room, and Bed, and the allocated Bed is occupied.
- Validated the separate API operations for Bed creation, Student creation, and Bed allocation, plus the resulting records and readiness. Solution build passed with 0 warnings and 0 errors.
- Student creation now rejects a Room outside the selected Branch and a Bed outside the selected Room. Focused integration regression cases were added; the full integration suite was not rerun for this update.

This evidence is local to the isolated Development database; it does not establish Staging or Production readiness.

## Staff Foundation API - 2026-12-13

- Completed: Staff Foundation, EmployeeCode Platform, Employee NumberSeries Provisioning, and Staff Create API.
- Implemented authenticated `POST /api/staff` using the existing Staff service and EmployeeCode generation flow.
- Request input is limited to required `FullName` (maximum 200 characters); response data includes `StaffId`, `EmployeeCode`, `FullName`, and the authenticated `TenantId`.
- Creation is restricted to existing `SUPER_ADMIN` and `ADMIN` roles. No update/delete endpoints or schema changes were added.
- Added a guarded, Development-only provisioning command for missing Employee NumberSeries. It uses each existing tenant's Student prefix, preserves existing series/counters, and reports tenants without a Student series.
- The command ran against the isolated Development database: Tenant 1 (`DEV_AUTH`) was created with prefix `MCH` and `LastNumber=0`; a repeat run verified `AlreadyExists` without changing the counter.
- Applied and verified `20261213104045_AddStaffFoundation` in the isolated Development database. Automatic provisioning for newly created tenants remains deferred.

Validated: EmployeeCode generation produced `MCH-EMP-000001`, `MCH-EMP-000002`, and `MCH-EMP-000003`; Staff Create Swagger validation was reported successful by the user. Release solution build passed with 0 warnings and 0 errors. Earlier focused Staff API, identifier, and tenant-isolation tests passed 43/43; provisioning tests passed 2/2 against disposable PostgreSQL.

Business decisions: Staff and User are separate entities. EmployeeCode uses `{TenantPrefix}-EMP-{Sequence}`, with a maximum length of 44, and never changes after a future branch transfer.

### Staff Read MVP

- Completed: Staff Read API.
- Added `GET /api/staff` for `SUPER_ADMIN` and `ADMIN`, returning StaffId, EmployeeCode, FullName, and TenantId in the existing response envelope.
- Results are limited to the authenticated tenant, including SUPER_ADMIN requests. Empty results return an empty array.
- No pagination, update/delete APIs, or schema changes were added.

Validated: Staff Read Swagger validation was reported successful by the user. Release solution build passed with 0 warnings and 0 errors. Earlier focused Staff API and identifier tests passed 12/12, including 5 new read cases covering created-record readback, cross-tenant exclusion, empty results, and role denial.

### Staff-Branch Foundation

- Completed: Staff Branch Foundation implementation and disposable-database validation; persistent migration rollout remains open.
- Added nullable Staff BranchId; unassigned records and existing Staff API payloads remain valid.
- Staff creation validates any supplied BranchId through the tenant-scoped Branch repository before generating EmployeeCode.
- Added a composite `(TenantId, BranchId)` foreign key, Branch alternate key, and Staff lookup index with restrictive deletion.
- Generated `20261213163608_AddStaffBranchAssignment`; it has not been applied to Development or another persistent database. No transfer API, history, or automatic assignment was added. (Update: applied to Development on 14-Dec-2026; see 'Staff Branch Assignment Workflow - 2026-12-14'.)

Validation: Release build passed with 0 warnings/errors. Staff API, identifier/branch relationship, and database baseline tests passed 19/19 in disposable PostgreSQL, including 4 new branch cases.

Business decisions: One Staff has at most one current Branch; existing Staff may remain unassigned. Future transfers may change BranchId but must preserve EmployeeCode.

### Student Transfer Application Foundation

- Completed: application-level `IStudentTransferService.TransferAsync(studentId, destinationBedId)`; the API was exposed in the next milestone below.
- One tenant transaction releases the source allocation/bed, creates the destination allocation, updates Student BranchId/RoomId/BedId, and records the audit event.
- StudentCode, TenantId, CreatedAt, and prior allocation records are preserved. Student locks precede ordered bed locks and the source allocation lock.
- Rejects inconsistent source allocations, foreign references, inactive destination hierarchy, occupied destinations, and transfer to the current bed.
- No migration, transfer-history table, or persistent database changes were introduced.

Validation: Release build passed with 0 warnings/errors; 42 focused transfer, bed-allocation concurrency, and Student tenant-isolation tests passed, including 12 new transfer cases.

### Student Transfer API

- Completed: Student Transfer API.
- Exposed `POST /api/students/{id}/transfer`, restricted to `SUPER_ADMIN`, `ADMIN`, and `WARDEN`, without changing existing Student routes.
- Accepts positive `destinationBedId`; tenant identity comes from authentication.
- Reuses the transfer service, returning permanent StudentCode and old/new BranchId, RoomId, and BedId in the existing API response envelope.
- Placement snapshots are captured inside the locked transaction and returned only after commit. No schema, migration, or transfer-history changes were added.

Validated: Student transfer executed successfully with unchanged StudentCode and correct allocation history; Student Transfer Swagger validation was reported successful by the user. Release build passed with 0 warnings/errors; the earlier focused milestone passed 57/57 tests. Fourteen new API cases cover successful same/cross-branch transfers, unchanged StudentCode, occupied destinations, tenant isolation, authorization, and invalid input.

Business decisions: Student transfers, including cross-branch moves, are allowed. Branch/Room/Bed must move atomically; StudentCode never changes. Existing BedAllocation records are the current placement-history foundation; no StudentTransferHistory table is included.

### Student Allocation History API

- Completed: Student Allocation History API.
- Added read-only `GET /api/students/{id}/allocation-history` for the approved `SUPER_ADMIN` and `ADMIN` roles.
- Returns StudentCode with active and released allocations ordered by AllocatedDate, then AllocationId, including Bed/Room/Branch identifiers and display names.
- Reuses the allocation repository and service. Tenant-filtered left joins preserve records with unavailable location references; details are nullable rather than exposing another tenant's data.
- Location details reflect current referenced entities, not historical snapshots. The response is allocation history, not a guaranteed transfer-only ledger.
- No schema, migration, or persistent database changes were introduced.

Validated: allocation history correctly includes active and released placements. Student Allocation History Swagger validation was explicitly confirmed successful by the user during documentation reconciliation.

Validation evidence for the 13-Dec-2026 work: Release build passed with 0 warnings and 0 errors; the final combined focused package passed 91/91 tests. Earlier incremental Student milestones passed 70/70 and 57/57; these overlapping runs must not be added together or described as a new full-suite result. Swagger validation of Staff Create, Staff Read, Student Transfer, and Student Allocation History is user-reported and was not independently rerun during this documentation update.

Deferred: Staff Branch migration rollout (`AddStaffBranchAssignment`, generated but not applied to a persistent database), automatic Employee series provisioning for new tenants, and full-suite/CI validation of this package. Allocation History Swagger validation is complete on the user's confirmation, not inferred from integration tests. (Update: the Staff Branch migration was applied to Development on 14-Dec-2026; see 'Staff Branch Assignment Workflow - 2026-12-14'.)

Future Backlog: Staff transfer history, Student transfer history beyond the existing allocation timeline, Staff transfer API, and additional ownership/operational workflows. No new history tables are approved for this stage.

## Staff Branch Assignment Workflow - 2026-12-14

- Completed: optional same-tenant branch assignment on Staff creation; `PUT /api/staff/{id}` edits FullName and BranchId, with null or omitted BranchId clearing the assignment; and `GET /api/staff?branchId={id}` filters within the tenant. Foreign or missing branch filters return an empty list.
- Responses include BranchId, BranchCode, and BranchName. Create, Read, and Edit require ADMIN or SUPER_ADMIN. Foreign or missing assigned branches are rejected; EmployeeCode, TenantId, and CreatedAt are preserved on edit.
- The existing Staff Branch migration was applied and verified in the isolated Development database; no new migration was created. Rollout to other environments remains separately controlled.
- Validation: Release build passed with 0 warnings/errors; full local test suite passed 360/360 with 0 skipped. CI and deployment of the new workflow were not verified.
- This update supersedes earlier Development migration and Staff edit deferrals. Assignment history and a dedicated Staff transfer API remain future work.

## Staff Deactivation - 2026-12-14

- Implemented tenant-scoped, ADMIN/SUPER_ADMIN `PATCH /api/staff/{id}/deactivate`; deactivation is idempotent and writes one transactional audit entry on the first change.
- Existing and newly created Staff default to active. Responses include IsActive; lists support `isActive=true`, `isActive=false`, or omission for all, alongside the existing branch filter.
- Deactivated Staff remain visible in the list and retain EmployeeCode and current branch. Name edits and retaining or clearing the branch are allowed, but new branch assignments are rejected. No dedicated assignment history is added.
- `20261214042430_AddStaffDeactivation` was applied and verified in the isolated Development database on 14-Dec-2026. All 3 existing Staff records remained active. Other environments remain unverified and require separate rollout approval.
- Validation: Release build passed with 0 warnings/errors; full local suite passed 370 tests, 0 failed, 0 skipped. CI and deployment have not been verified.

## Student Deactivation and Bed Allocation

- Student deactivation now requires checkout first when an active bed allocation exists. Deactivation does not perform checkout or change bed occupancy, and allocation history remains intact.
- Deactivation and its audit entry share a transaction and use the same tenant-scoped Student lock as allocation. Profile edits cannot restore a stale active status or placement.
- Validation: Release build passed with 0 warnings/errors; the full local suite passed 380 tests, 0 failed, 0 skipped. No schema changes or migrations were introduced for this rule. CI and deployment have not been verified.

## Student Reactivation - 2026-12-14

- Added tenant-scoped `PATCH /api/Student/{id}/reactivate` for ADMIN and SUPER_ADMIN. An inactive Student becomes active; an already active Student succeeds without a duplicate audit event.
- Reactivation preserves StudentCode, placement references, allocation history and bed occupancy. It does not allocate a bed or transfer the Student. The status change and audit entry share a transaction and Student row lock.
- Validation: Release build passed with 0 warnings/errors; the full local suite passed 389 tests, 0 failed, 0 skipped, using disposable PostgreSQL test databases. No schema changes or new migrations were introduced. CI and deployment have not been verified.

## FIFO Payment Allocation Foundation - 2026-12-14

- New payments allocate to Payable assignments in EffectiveFrom/assignment-ID order, including inactive Payable assignments. Partial and multi-assignment allocations are supported; excess remains unallocated. Payment, allocation and audit writes share a transaction and Student row lock.
- The additive `AddPaymentAllocationFoundation` migration marks existing assignments Unknown and leaves historical payments unallocated and unmarked. New assignments default to Payable and new payments are version-marked, including fully unallocated payments. No historical allocations are inferred.
- Existing Unknown assignments require a separately approved reconciliation/status-management workflow before allocation. At foundation delivery, ledger, reports and dashboard retained their prior balance calculations; the subsequent unified balance work below supersedes that limitation.
- Validation: Release build passed with 0 warnings/errors; full local suite passed 397 tests, 0 failed, 0 skipped, using disposable PostgreSQL databases. The migration has not been applied to a persistent database; CI and deployment have not been verified.

## Unified Balance Calculation - 2026-12-14

- Ledger, outstanding dashboard and defaulter report use the same tenant-scoped Payable assignment balances and exclude Unknown, Waived, WrittenOff and Cancelled assignments. Inactive Payable assignments remain eligible.
- Unknown assignment amounts/counts, version-1 unallocated credit and historical payment amounts are presented separately. Legacy payments and Unknown assignments are not reconciled; allocation-based outstanding is not verified total debt. Defaulters are distinct students with positive allocation-based outstanding.
- Dashboard recovery percentage uses allocations against Payable assigned amounts, while collection and paid totals remain gross payments. Invalid over-allocations and tenant/student allocation references are rejected explicitly.
- No schema changes, new migrations, historical payment changes or transfer changes. The existing allocation-foundation migration must be applied through a separately approved rollout before these reads are deployed.
- Validation: Release build passed with 0 warnings/errors; full local suite passed 402 tests, 0 failed, 0 skipped, using disposable PostgreSQL databases. CI and deployment have not been verified.

## Branch Financial Ownership Foundation - 2026-12-14

- New fee assignments require an explicit active same-tenant BranchId. An AssignmentOwnership record and the assignment audit commit atomically with the assignment under the tenant-scoped Student row lock. The financial branch may differ from placement.
- The additive `AddAssignmentOwnershipFoundation` migration adds the ownership table and tenant-aware keys without attributing existing assignments. Older writers and direct database writes can bypass automatic capture; coordinated rollout is required.
- At foundation delivery, transfer execution, approval and eligibility checks were deferred; the subsequent workflow below implements them. FIFO and historical payments are unchanged.
- Validation: Release build passed with 0 warnings/errors; 409 tests passed, 0 failed, 0 skipped in disposable PostgreSQL databases. EF reports no pending model changes. The migration has not been applied to a persistent database; CI and deployment have not been verified.

## Transfer Balance Workflow Foundation - 2026-12-14

- Implemented permission-authorized, tenant-scoped preview and full financial transfer APIs, separate from placement transfers. Transfers reject mixed owners, unattributed Payable outstanding, stale previews, zero balances and inactive destinations.
- Added immutable transfer headers/lines, same-actor idempotent retries, Student-lock coordination with payment and assignment writes, and transactional audit. Original assignments, placement, allocations and unified balances remain unchanged. Branch financial reports remain deferred.
- `20261214092453_AddBalanceTransferFoundation` adds the ledger and role-permission grants, seeding existing global ADMIN/SUPER_ADMIN system roles only. Tenant-specific grants can support future delegation; permission administration is not included.
- Release build passed with 0 warnings/errors; the full local suite passed 425 tests, 0 failed, 0 skipped in disposable PostgreSQL databases. EF reports no pending model changes. No persistent migration was applied; CI and deployment remain unverified.

## Financial Reporting Integrity - 2026-12-14

- Added a repeatable-read branch outstanding snapshot using unified balances and replayed current ownership. Unattributed Payable outstanding, Unknown assignments, legacy payments and unallocated credit are disclosed separately; transfers do not create or duplicate outstanding.
- Financial ledger, dashboard, collection, defaulter and branch reports now require `finance.reporting.read`. Existing global ADMIN/SUPER_ADMIN system roles are seeded; ACCOUNTANT requires an explicit grant. ADMIN can now access dashboard summary metrics. Other report endpoints retain their previous authorization.
- The data-only `20261214095108_GrantFinancialReportPermission` migration has been tested only in disposable PostgreSQL. There are no schema changes or historical financial data updates. Transfer-history reporting and historical payment ownership remain deferred.
- Release build passed with 0 warnings/errors; the full local suite passed 428 tests, 0 failed, 0 skipped. EF reports no pending model changes. No persistent migration was applied; CI and deployment remain unverified.

## RBAC Administration Foundation - 2026-12-14

- Added a permission catalog, tenant custom-role creation, rename and clone, grant/revoke, effective-permission views, transactional audit and tenant isolation. A manager cannot delegate permissions outside their current authority; shared system roles remain immutable.
- One active system ADMIN is protected once present. Administrator-free tenants are temporarily permitted; controlled SUPER_ADMIN cross-tenant bootstrap creates only the first active ADMIN, with authority and quota checks.
- `20261214113141_AddRbacAdministrationFoundation` adds the catalog, tenant-role uniqueness, initial permissions, management grants and tenant-scoped runtime write policies. No persistent migration or deployment has been performed. Existing legacy role-gated endpoints and single-role users remain unchanged.
- Validation: Release build passed with 0 warnings/errors; full local suite passed 435 tests, 0 failed, 0 skipped, using disposable PostgreSQL. EF reports no pending model changes. CI and deployment remain unverified.

## Hostel Name Uniqueness Assessment - 2026-12-14

- At assessment time, the rule was approved and enforcement was not implemented. That assessment introduced no code, migration or data changes and is superseded by the implementation status below.
- Verified duplicate, from read-only queries on the isolated Development database `maa_chhatralaya_ef_development`: Tenant 1 has HostelId 1 "string" (inactive, code "string") and HostelId 2 "string" (active, code "string"). HostelId 3 "Maa Chhatralaya Main Hostel" is unique. The table holds 3 rows, all in Tenant 1.
- Resolved after explicit approval on 2026-12-14: inactive HostelId 1 was renamed to "string-renamed"; active HostelId 2 retained "string". IDs, code, active status, and row count were preserved. A normalized duplicate scan returned zero Tenant 1 conflicts. (Superseded 2026-12-16: HostelId 1 was later deleted after business approval; see 'Duplicate HostelCode Resolution - 2026-12-16' in PROJECT_STATUS.md.)
- No duplicates found: the legacy `maa_chhatralaya` database has no hostel table, and the repository has no hostel seed data.
- Not checked: Windows PostgreSQL on port 5432 and disposable integration-test databases. Staging and Production do not exist.
- Other persistent environments have not been checked for normalized duplicate names.

## Development Database Migration State - 2026-12-14

- Verified by a read-only query of `__EFMigrationsHistory` in `maa_chhatralaya_ef_development`: the latest applied migration is `20261214042430_AddStaffDeactivation`.
- Not applied there: `20261214092453_AddBalanceTransferFoundation`, `20261214095108_GrantFinancialReportPermission` and `20261214113141_AddRbacAdministrationFoundation`.
- RBAC Administration Foundation is therefore built and locally tested (435 tests, as recorded above) but not validated in a persistent database. CI and deployment remain unverified.

## Approved ERP Organizational Hierarchy - 2026-12-14

- Raj, Product Owner, approved the target hierarchy: Tenant → Hostel → Branch → Wing (Future) → Floor (Future) → Room → Bed → Student.
- Hostel is the parent organizational unit within a Tenant; Branch is a child operational location within a Hostel. Wing and Floor are future levels.
- Documentation completed. No implementation has started.
- No database, migration, or application logic changes were made for this decision.

## Hostel Name Uniqueness Implementation - 2026-12-14

- Added shared whitespace/case normalization and tenant-scoped duplicate checks on create and update. Update checks exclude the current HostelId; inactive hostels remain included.
- Added the generated normalized-name column and unique `(TenantId, NormalizedHostelName)` index in migration `20261214161110_AddHostelNameUniqueness`.
- Unique-index violations map to the existing HTTP 409 `BUSINESS_RULE` response.
- Release build passed with 0 warnings and 0 errors. Focused Hostel tests passed 13/13; the full suite passed 444/444 on rerun. The first full run had one unrelated concurrent balance-transfer test failure; that test passed both in isolation and on the full-suite rerun.
- Migration was applied only by the disposable PostgreSQL integration-test fixture. It was not applied to Development or another persistent database. The known Development conflict is resolved; scan each target database and resolve any remaining conflicts before persistent rollout. (Update 2026-12-16: the HostelCode duplicate was also resolved; see 'Duplicate HostelCode Resolution - 2026-12-16'.)

## Approved Hostel-to-Branch Foundation - 2026-12-14

- Raj, Product Owner, approved the Hostel-to-Branch foundation decisions recorded in `DECISIONS_LOG.md`.
- Branch creation requires an existing Hostel. The approved Development mapping is Maa Chhatralaya Main Hostel → Main Branch.
- Student transfers between Hostels are allowed while preserving Tenant isolation.
- Balance transfers between Hostels are allowed only within the same Tenant; full audit trail must record source and destination Branch.
- Hostel deactivation automatically deactivates child Branches; historical data is preserved and future reactivation is allowed.
- Documentation completed. No implementation had started at the time of this entry; see the Phase 1 and Phase 2 entries below.
- No application logic, database, or migrations were changed for these decisions.

## Hostel → Branch Foundation Phase 1 - 2026-12-14

- Completed: `Branch.HostelId` (nullable), the `Hostels (TenantId, HostelId)` alternate key, the composite foreign key to `Hostels` with ON DELETE RESTRICT, and the `(TenantId, HostelId)` index, in migration `20261214181747_AddHostelBranchFoundation`.
- Validated in disposable PostgreSQL databases: existing Branch rows are preserved with `HostelId` NULL; cross-tenant references and deletes of referenced Hostels are rejected by the database; EF reports no pending model changes.
- Not applied to Development or another persistent database. (Update 2026-12-16: applied to Development; see 'Hostel → Branch Development Rollout Complete - 2026-12-16'.)

## Hostel → Branch Foundation Phase 2 - 2026-12-14

- Completed: Branch creation requires an active Hostel of the caller's Tenant; Hostel deactivation cascades to active child Branches in one transaction with audit entries; repeated deactivation is a no-op.
- Tests added: 11 API integration tests (missing or invalid HostelId, unknown and cross-tenant Hostel, inactive Hostel, cascade, repeated deactivation, historical data preserved, cross-tenant deactivation).
- Not implemented: Hostel reactivation, manual Branch reactivation, Branch read responses with `HostelId`. (Update 2026-12-16: all three implemented; see 'Hostel and Branch Reactivation Complete - 2026-12-16'.)

## Hostel → Branch Foundation Phase 3A - Main Branch Identity

- Added persistent `Branch.IsMainBranch`, defaulting to false, and exposed it in Branch read responses. The create API does not accept caller-controlled Main Branch designation.
- Added a database check requiring a Hostel for a Main Branch, a filtered unique index allowing at most one Main Branch per `(TenantId, HostelId)`, and a PostgreSQL trigger preventing an existing Main Branch from being demoted or moved. Renaming remains allowed.
- Migration `20261215141408_AddMainBranchIdentity` is generated and validated only in disposable PostgreSQL integration databases; it has not been applied to Development or another persistent database. (Update 2026-12-16: applied to Development; see 'Hostel → Branch Development Rollout Complete - 2026-12-16'.)
- Automatic creation and default name/code application were completed in Phase 3B. Existing Hostel mapping and Development rollout remain deferred. (Update 2026-12-16: Development rollout and mapping completed; Branch 1 is the Main Branch of Hostel 3.)

## Hostel → Branch Foundation Phase 3B - Auto Create Main Branch

- Hostel creation now creates one active Main Branch (`MAIN` / `Main Branch`, `IsMainBranch = true`) inside the existing quota-protected Unit of Work transaction. Hostel and Main Branch creation commit or roll back together.
- Main Branches are excluded from Branch quota usage; additional user-created Branches continue to count and use the existing quota enforcement.
- Integration tests cover the defaults, cross-tenant SUPER_ADMIN creation, rollback when Main Branch insertion fails, and quota exemption/additional-Branch enforcement.
- Both Hostel-to-Branch and Main Branch identity migrations remain unapplied to Development and other persistent databases. Existing Hostels still require the approved mapping before the database can guarantee a Main Branch for every Hostel. (Update 2026-12-16: both migrations are applied to Development, and its only Hostel, Hostel 3, has Main Branch 1; other persistent databases are unchanged.)

## Hostel → Branch Foundation Phase 3D - Main Branch Deactivation Guard

- Added `PATCH /api/Branch/{id}/deactivate`, restricted to SUPER_ADMIN and ADMIN like Branch creation.
- Manual deactivation locks the parent Hostel and Branch, then rejects an active Main Branch unless another active Branch exists in that same Hostel and Tenant. Non-Main Branches are unaffected; repeated deactivation of an inactive Branch is a no-op.
- Successful manual deactivation writes a Branch audit entry. Hostel cascade deactivation continues to update Branches directly and bypasses the manual guard.
- Validation: Release solution build passed with 0 warnings and 0 errors. Full disposable-PostgreSQL integration suite passed 489/489 with 0 skipped on rerun; an unrelated concurrent balance-transfer test failed once, passed in isolation, and the full rerun passed.
- No migration was created or applied to Development or another persistent database.

## HostelCode Uniqueness Foundation

- Added application-level tenant-scoped HostelCode validation for create and update. Inactive Hostels continue to reserve their codes.
- Added the unique index `UX_Hostels_TenantId_HostelCode` on `(TenantId, HostelCode)` and migration `20261215170026_AddHostelCodeUniqueness`.
- Integration coverage verifies tenant scoping, inactive Hostel reservation, and database rejection of duplicate codes.
- Release solution build passed with 0 warnings and 0 errors; the full disposable-PostgreSQL integration suite passed 493/493 with 0 skipped.
- The migration was not applied to Development or another persistent database. Existing duplicate HostelCodes must be resolved before rollout. `HOSTELCODE-MAIN` generation remains deferred. (Update 2026-12-16: the Development duplicate was resolved by deleting dummy HostelId 1; scan other target databases before rollout.) (Update 2026-12-16: applied to Development; see 'Hostel → Branch Development Rollout Complete - 2026-12-16'.)

## HOSTELCODE-MAIN Generation

- New application-created Main Branches use `${HostelCode}-MAIN`; existing branch codes are not rewritten, preserving Branch 1's `MAIN` legacy exception.
- HostelCode is limited to 45 characters so the generated BranchCode fits the existing 50-character limit. Create and update requests reject longer values.
- Generated migration `20261215175111_LimitHostelCodeForMainBranchCode` changes only the HostelCode column length and preserves its existing nullability.
- Release solution build passed with 0 warnings and 0 errors; full disposable-PostgreSQL integration suite passed 494/494 with 0 skipped.
- Neither this length migration nor the uniqueness and Hostel/Branch migrations were applied to Development. Existing duplicate or overlength values need approved remediation before rollout. (Update 2026-12-16: the Development duplicate HostelCode was resolved; no Development HostelCode is overlength.) (Update 2026-12-16: all three are applied to Development; see 'Hostel → Branch Development Rollout Complete - 2026-12-16'.)

## Inactive Hostel Main Branch Provisioning

- Added a tenant-scoped application service operation to provision a missing Main Branch for an existing Hostel. It locks the Hostel row, checks for a Main Branch including inactive ones, and creates only when absent.
- The new branch uses `${HostelCode}-MAIN` / `Main Branch` and inherits the Hostel's active state. Existing branches are not changed; manual Branch creation rules are unaffected.
- Provisioning runs within the Unit of Work transaction and is idempotent on rerun. No API endpoint, mapping runner, rollout, migration, or Development database operation was added.
- Release solution build passed with 0 warnings and 0 errors; the full disposable-PostgreSQL integration suite passed 499/499 with 0 skipped.

## Hostel → Branch Validation Evidence - 2026-12-14

- Release build passed with 0 warnings and 0 errors.
- Full integration suite passed 477/477 (8 Phase 1 tests and 11 Phase 2 tests added).
- Development database unchanged: verified read-only at 35 applied migrations, latest `20261214161110_AddHostelNameUniqueness`; `branches` has no `HostelId` column there. (Update 2026-12-16: superseded; Development is now at 39 migrations and `branches.HostelId` exists.)
- Phase 1 and Phase 2 changes are not committed or pushed. (Update 2026-12-16: committed and pushed on `feature/hostel-branch-foundation`.)

## Approved Hostel and Branch Lifecycle Policy - 2026-12-14

- Approved by Raj, Product Owner, and recorded in `DECISIONS_LOG.md`.
- Branch creation requires an active Hostel in the same Tenant.
- Hostel deactivation deactivates its child Branches; historical data is preserved.
- Hostel reactivation reactivates only the Hostel. Branches remain inactive until manually reactivated.

## Hostel → Branch Next Planned Phases

Planned, not started. Each step needs separate approval. (Update 2026-12-16: steps 1-3 are done. The baseline is committed in 9 stacked commits and pushed; all four Hostel → Branch and HostelCode migrations, not only the two named in step 2, were applied to Development after a restore-tested backup; and the mapping ran as Branch 1 → Hostel 3. Steps 4-6 remain open.) (Update 2026-12-16: step 5 is implemented; see 'Hostel and Branch Reactivation Complete - 2026-12-16'. Steps 4 and 6 remain open.)

1. Commit the validated baseline.
2. Apply migrations `20261214181747_AddHostelBranchFoundation` and `20261215141408_AddMainBranchIdentity` to Development after a `pg_dump` backup.
3. Run a guarded Development mapping script for the approved Branch "Main Branch" → Hostel "Maa Chhatralaya Main Hostel" relationship, after verifying the live IDs.
4. Add a migration that makes `branches.HostelId` NOT NULL.
5. Implement Hostel reactivation (Hostel only) and manual Branch reactivation, and return `HostelId` in Branch reads. (Update 2026-12-16: implemented.)
6. Future hierarchy levels: Wing and Floor.

## End-of-Day Validated Status - 2026-12-15

Completed today:
1. HostelCode Uniqueness Foundation: application validation, create/update checks and repository support.
2. HostelCode Database Constraint Foundation: unique-index migration created and validated; not applied to Development. (Update 2026-12-16: applied to Development.)
3. `HOSTELCODE-MAIN` Generation: new Main Branches use `HOSTELCODE-MAIN`; existing Branch 1 remains `MAIN` (legacy exception).
4. HostelCode Length Strategy: HostelCode limited to 45 characters; `HOSTELCODE-MAIN` guaranteed to fit BranchCode(50).
5. Inactive Hostel Main Branch Provisioning: transactional, idempotent, tenant-scoped; Active Hostel → Active Main Branch, Inactive Hostel → Inactive Main Branch.

Current validated status:
- Build: Release build passed.
- Validation: 499/499 integration tests passed.
- Development database: untouched. No rollout executed, no mapping executed, no migration applied. (Update 2026-12-16: superseded; rollout and mapping completed, see 'Hostel → Branch Development Rollout Complete - 2026-12-16'.)
- Source control: nothing committed or pushed. (Update 2026-12-16: committed in 9 stacked commits on `feature/hostel-branch-foundation` and pushed.)

Current blockers:
- Current branch is `main`; no dedicated hostel feature branch exists. (Resolved 2026-12-16: `feature/hostel-branch-foundation` was created.)
- 177 worktree entries, including 80 untracked files. Commit scope isolation is pending. (Resolved 2026-12-16: the stream was committed in 9 stacked commits and pushed.)
- Development Hostels 1 and 2 share HostelCode `string`; `20261215170026_AddHostelCodeUniqueness` will fail there until the duplicate is corrected through an approved process. (Resolved 2026-12-16: dummy HostelId 1 was deleted; see 'Duplicate HostelCode Resolution - 2026-12-16'.)
- No proven backup of the current Development database. (Update 2026-12-16: backups were created before the HostelId 1 deletion; restore not yet test-verified.) (Update 2026-12-16: the backup set taken before the HostelId 2 delete passed a restore test into scratch databases.)
- Push and CI are not approved. (Update 2026-12-16: pushing `feature/hostel-branch-foundation` was approved and done; CI results are not recorded here.)

## Next Task - Pre-Commit Verification (2026-12-16)

Recommended sequence. Each step is Raj's to approve; no push without approval.

1. Create branch `feature/hostel-branch-foundation`.
2. Isolate the Hostel → Branch files.
3. Review the staged changes.
4. Commit the Hostel → Branch stream.
5. No push without approval.

Development rollout, mapping and the HostelCode duplicate correction stay out of scope for this task. (Update 2026-12-16: the HostelCode duplicate correction was later completed separately.) (Update 2026-12-16: these pre-commit steps were completed, and the Development rollout and mapping were later completed separately; see 'Hostel → Branch Development Rollout Complete - 2026-12-16'.)

## Duplicate HostelCode Resolution - 2026-12-16

- Business approval (Raj): the current Development database contains dummy/test data only and is not production business data. HostelId 1 may be deleted; the earlier rename strategy is no longer required.
- Verified before the change (read-only): HostelId 1 existed in Tenant 1 (name "string-renamed", HostelCode `string`, inactive). No foreign key references Hostels, no other table has a HostelId column, and AuditLogs holds no Hostel rows.
- Backups created before deletion, stored on Raj's machine outside the repository: an INSERT for HostelId 1, the whole Hostels table as INSERTs, and a full custom-format dump of `maa_chhatralaya_ef_development`. Restore has not yet been test-verified. (Update 2026-12-16: this before-HostelId-1 set is still not restore-tested; the later before-HostelId-2 set passed a restore test.)
- Change: HostelId 1 was deleted from `maa_chhatralaya_ef_development` only, in one guarded transaction that required exactly one matching row. Hostels now holds HostelId 2 (name and code `string`, active) and HostelId 3 (`MCMH001`, active). (Update 2026-12-16: HostelId 2 was later deleted; HostelId 3 is the only hostel.)
- Verified after: the exact duplicate check and the case/whitespace-insensitive check return zero rows; row counts for all 33 tables and the column and index fingerprint are unchanged except Hostels (3 to 2); `__EFMigrationsHistory` still has 35 rows; `branches` still has 1 row.
- Effect: the duplicate HostelCode blocker is resolved and Development data no longer blocks `20261215170026_AddHostelCodeUniqueness`. The four Hostel → Branch migrations are still not applied; applying them needs separate approval. (Update 2026-12-16: all four were applied to Development after approval; see 'Hostel → Branch Development Rollout Complete - 2026-12-16'.)
- Scope: the dummy/test-data statement applies to `maa_chhatralaya_ef_development` only. The legacy `maa_chhatralaya` database, the Windows PostgreSQL on port 5432 and other environments were not checked.
- This supersedes the 2026-12-14 rename resolution above; that history is preserved. No code, migration or schema changed.

## Hostel → Branch Development Rollout Complete - 2026-12-16

Scope: the isolated Development database `maa_chhatralaya_ef_development` only, which contains dummy/test data. Staging and Production do not exist, and nothing was deployed. Raj approved each step before it ran.

- Hostel data: dummy HostelId 1 (inactive, code `string`) was deleted earlier the same day (see 'Duplicate HostelCode Resolution - 2026-12-16'). Dummy HostelId 2 (active, code `string`) was then deleted after a read-only dependency check found no references, in one guarded single-row delete, after three backups (an INSERT for HostelId 2, the Hostels table as INSERTs, and a full dump). Hostel 3, Maa Chhatralaya Main Hostel (`MCMH001`, Tenant 1, active), is the only hostel.
- Restore test (passed): the backup set taken before the HostelId 2 delete was restored into scratch databases, which were dropped afterwards. The full dump restored with exit code 0 and no errors; 32 of 33 tables matched Development row for row, and Hostels differed only because the dump predates the HostelId 2 delete; migration history (35 rows) and the schema fingerprint matched; both SQL backups replayed exactly. The restore used `--no-owner --no-privileges`, so restoring ownership and grants was not tested.
- Migrations: applied in order with `dotnet ef`, one at a time, as the `postgres` owner role, each exiting 0 with no warnings: `20261214181747_AddHostelBranchFoundation`, `20261215141408_AddMainBranchIdentity`, `20261215170026_AddHostelCodeUniqueness`, `20261215175111_LimitHostelCodeForMainBranchCode`. `__EFMigrationsHistory` went from 35 to 39 rows. No source file changed, and the row counts of all 33 tables were unchanged by the migrations.
- Schema verified after the migrations: `branches.HostelId` (bigint, nullable); `branches.IsMainBranch` (boolean, not null, default false); `Hostels.HostelCode` varchar(45); unique index `UX_Hostels_TenantId_HostelCode`; unique partial index `UX_branches_TenantId_HostelId_MainBranch` (where `IsMainBranch` is true); alternate key `AK_Hostels_TenantId_HostelId`; foreign key `FK_branches_Hostels_TenantId_HostelId` (RESTRICT); check constraint `CK_branches_MainBranchRequiresHostel`; function `prevent_main_branch_identity_change` and trigger `TR_branches_MainBranchIdentity`. PostgreSQL stores the trigger name in lower case (`tr_branches_mainbranchidentity`) because the migration SQL does not quote it; this is harmless, and the Down migration drops it the same way.
- Mapping (script v2): a full dump was taken first (`pg_restore -l` lists it; not restore-tested). Branch 1 (`MAIN`, Main Branch) was set to HostelId 3 with `IsMainBranch = true` by one guarded UPDATE in one transaction: a dry run that rolled back, then the committed run. All preconditions and post-checks passed: no unmapped Branch remains, Hostel 3 has exactly one Main Branch, and Branch 1 keeps code `MAIN` (the approved legacy exception to `HOSTELCODE-MAIN`). History was not re-pointed and no other table was touched; the row counts of all 33 tables were identical before and after.
- Rollback note: the Main Branch trigger now protects Branch 1. Undoing the mapping needs the trigger temporarily disabled or a restore from backup.
- Backups are kept in the maa-dev-backups folder on Raj's machine, outside the repository.
- Code and validation: no code changed during the rollout. The stream is committed in 9 stacked commits on `feature/hostel-branch-foundation` over `main` (`30862db`) and pushed (HEAD `71a5419` at the time). Release build (0 warnings/errors) and 499/499 tests were validated at `0ade724`. Raj reports the branch merged to `main`; the merge reference is still to be recorded. (Update 2026-12-17: merged through PR #3, merge commit `95bd381`.)
- Not done: rollout to any other database (legacy `maa_chhatralaya`, Windows PostgreSQL on port 5432, future Staging and Production), none of which has been scanned for duplicate HostelCodes; the `HostelId` NOT NULL migration; Hostel/Branch reactivation; an API or runner that calls Main Branch provisioning; Wing and Floor; a restore test of ownership and grants; restore tests of the before-HostelId-1 backup set and the before-mapping dump. See `TECHNICAL_DEBT.md`. (Update 2026-12-16: Hostel/Branch reactivation is now implemented; see 'Hostel and Branch Reactivation Complete - 2026-12-16'.)

## Hostel and Branch Reactivation Complete - 2026-12-16

Approved by Raj, Product Owner, and recorded in `DECISIONS_LOG.md` ('Hostel and Branch Reactivation Implementation'). It implements the 2026-12-14 Hostel Reactivation and Branch Lifecycle Policy.

Implementation:
- `PATCH /api/Hostel/{id}/reactivate` and `PATCH /api/Branch/{id}/reactivate`, restricted to SUPER_ADMIN and ADMIN (the same gate as deactivation). Migrating these endpoints to permission codes is a separate future stream.
- Hostel reactivation runs in one transaction with the Hostel row locked, is tenant-scoped and idempotent, and writes a Hostel `Reactivate` audit entry only when the state changes; the message records how many child Branches remain inactive.
- Branch reactivation runs in one transaction, locks Hostel then Branch (the same order as deactivation), is tenant-scoped and idempotent, and writes a Branch `Reactivate` audit entry only when the state changes.
- `BranchResponse` now includes nullable `HostelId` (`GET /api/Branch` and `GET /api/Branch/{id}`; null for legacy Branches).
- `BusinessRuleException` maps to HTTP 409 and `NotFoundException` to HTTP 404. No migration, schema or model-snapshot change. Existing deactivation behaviour and Main Branch identity rules are unchanged; only `IsActive` changes.

Policy (approved 2026-12-16): role gate SUPER_ADMIN + ADMIN; a non-main Branch may be reactivated even if the Main Branch is inactive; a legacy Branch (`HostelId` NULL) may be reactivated; `HostelId` is added to `BranchResponse`. Reactivating a Hostel reactivates only the Hostel.

Behaviour (key cases):
- Hostel reactivate, inactive Hostel → 200, Hostel active, child Branches (including the Main Branch) stay inactive, one audit entry.
- Hostel reactivate, already active → 200, no change, no audit entry.
- Hostel reactivate, unknown or other-tenant Hostel → 404.
- Branch reactivate, parent Hostel inactive → 409 "Hostel is inactive.".
- Branch reactivate, parent Hostel active → 200, even when the Main Branch is inactive; a Main Branch can be reactivated the same way.
- Branch reactivate, legacy Branch with `HostelId` NULL → 200 (no parent check).
- Branch reactivate, already active → 200, no audit entry; unknown or other-tenant Branch → 404.
- No "another active Branch" condition (that guard applies only to deactivation) and no quota check (quota counts non-main Branches whether active or not).
- Consequence: an active Hostel can have an inactive Main Branch until an admin reactivates it; this is expected under the policy.

Validation evidence:
- Release build: 0 warnings, 0 errors.
- Full integration suite: 533/533 passed (499 baseline + 34 new test cases in 26 methods in `HostelBranchReactivationApiTests.cs`, plus a 3-line stub in `BranchApiTests.cs`); the new tests passed in 3 consecutive runs.
- Coverage: tenant isolation; authorization (SUPER_ADMIN/ADMIN 200, WARDEN/ACCOUNTANT/STUDENT 403, anonymous 401); idempotency; Main Branch and legacy-Branch scenarios; the quota-limit case; the read model; concurrency (8 rounds of parallel Hostel deactivate/reactivate, Branch create and Branch reactivate: only 200/409 responses, no deadlock, timeout or 500, and no active Branch under an inactive Hostel; a double reactivate writes exactly one audit row).
- Tests ran on disposable Testcontainers databases only. The Development database was not touched. No migration was created or applied.

Source control: commit `b1807fc` (`feat(hostel): add hostel and branch reactivation`, 13 `.cs` files, +1060) on `feature/hostel-branch-reactivation`, parent `852c09b`. Local only.

Not done: push, PR and merge of `b1807fc` (and of `852c09b`); deployment to any environment; permission-code authorization for these endpoints (they are role-gated); documentation of other streams is unchanged.

## Status Update 2026-12-16 - Wing/Floor Foundation

Approved by Raj, Product Owner, and recorded in `DECISIONS_LOG.md` ('Wing and Floor Foundation Implementation Complete'; 'Branch and Hostel Lifecycle Protection for Active Wings/Floors'). Architecture: `ARCHITECTURE.md`, 'Wing and Floor Structure (as of 2026-12-16)'.

Status: implementation complete and validated locally. Not pushed, no PR, not merged, migrations not applied to any persistent database. (Update 2026-12-17: superseded. Merged to `main` through PR #4 (`eafdf21`) and PR #5 (`87da31b`); both migrations are applied to Development (41/41). See 'Wing/Floor Development Rollout and Lifecycle Validation - 2026-12-17'.)

Completed (local commits on `feature/wing-floor-structure`, in order):

| Commit | Step | Scope |
|---|---|---|
| `0b86356` | Docs | Design, implementation plan and the optional Wing/Floor decision entry (also on the local `feature/hostel-branch-reactivation`) |
| `3e5f142` | Commit 1 | Schema: `Wings`, `Floors`, nullable `Rooms.FloorId`, composite tenant/branch foreign keys, uniqueness indexes, runtime-role grants, tenant filters; migration `20261216094311_AddWingFloorStructure` |
| `2fa21cb` | Commit 2 | 10 `structure.*` permission codes and policies; migration `20261216103129_AddStructurePermissions` (10 catalog rows, 20 grants to SUPER_ADMIN and ADMIN) |
| `28a67a5` | Commit 3 | Shared `NameNormalizer`, Wing and Floor repositories, duplicate checks, unique-violation translation |
| `452768d` | Commit 4 | `WingService` and `FloorService`: lifecycle rules, idempotency, audit on state change |
| `ba4788e` | Commit 5 | DTOs, validators, `WingController` and `FloorController` with permission policies |
| `ceefb2f` | Fix | `AsNoTracking` on Wing and Floor `GetByIdAsync` |
| `92948ee` | Commit 6 | `PATCH api/Room/{id}/floor`, structure fields on `RoomResponse`, `floorId`/`wingId` room-list filters, `WingName`/`FloorName` in the student report |
| `349c14b` | Commit 7 | Concurrency and tenant-isolation hardening; Branch and Hostel deactivation blocked while active Wings or Floors exist |

Approved lifecycle protection (Raj, 2026-12-16):
- Branch deactivation is blocked (409) while the Branch has active Wings or Floors. Inactive structure does not block; re-deactivating an inactive Branch is a no-op; the Main Branch guard is evaluated first.
- Hostel deactivation is blocked (409) while any of its Branches has active Wings or Floors (option A). Otherwise the cascade deactivating child Branches, including the Main Branch, runs unchanged. This overrides, for that precondition only, the 2026-12-14 cascade decision and the 2026-12-15 note that the cascade bypasses the Main Branch guard; both are preserved in `DECISIONS_LOG.md`.
- Lock order Hostel → Branch (ascending BranchId) → Wing → Floor → Room. Room floor assignment runs in one transaction and locks the target Floor row.

Validation evidence:
- Release build: 0 warnings, 0 errors.
- Full integration suite: 669/669 passed on disposable Testcontainers databases. The Development database was not touched.
- Progression: 543 (Commit 2) → 591 (Commit 3) → 610 (Commit 4) → 632 (Commit 5) → 669 after Commit 7 (26 hardening tests plus 8 for the Hostel block). Coverage includes tenant isolation (composite foreign keys reject direct cross-tenant SQL writes with 23503), permission policies, idempotency and concurrency (no deadlock).
- The 669/669 run used the working tree, including the uncommitted `RoomRepository.cs` fix described under 'Known issue'.

Known issue (open):
- Commit 6 (`92948ee`) introduced HTTP 500 on `GET /api/Room`, failing 4 role-matrix tests in `RbacIntegrationTests` (631/635 at `92948ee`). The fix (ordering moved before the `RoomStructureView` projection in `RoomRepository.cs`) is in the working tree but not committed. Commit `349c14b` alone is expected to fail those 4 tests until the fix is committed and the full suite is re-run on the final commit. (Update 2026-12-16: resolved. The fix is committed as `21f3fe4` (`fix(structure): order rooms before structure projection`). See 'Wing/Floor Documentation Synchronization - 2026-12-16'.)

Migration state:
- `20261216094311_AddWingFloorStructure` and `20261216103129_AddStructurePermissions` exist in code and are not applied to any persistent database.
- Development remains at 39 applied migrations (latest `20261215175111_LimitHostelCodeForMainBranchCode`). Staging and Production do not exist.
- (Update 2026-12-17: superseded for Development. Both migrations are applied; Development is at 41/41 with 0 pending. Staging and Production still do not exist.)
- Applying the two migrations to Development needs separate approval and a `pg_dump` backup first. No data backfill: existing Rooms keep `FloorId` NULL.

Source control:
- 9 local commits ahead of `origin/feature/hostel-branch-reactivation` (`7d9adca`), plus 1 uncommitted fix (`RoomRepository.cs`). Not pushed; no PR; not merged. (Update 2026-12-16: superseded. The fix is committed as `21f3fe4`, and local `feature/wing-floor-structure` matches its remote-tracking ref `origin/feature/wing-floor-structure`. No PR, no merge.)
- The `Docs/REFERENCE` deletions and the untracked `Docs/WORKING` folder remain uncommitted by design.

Superseded statements (kept above as history):
- 'Approved ERP Organizational Hierarchy - 2026-12-14' ("Wing and Floor are future levels"), step 6 of 'Hostel → Branch Next Planned Phases', and "Wing and Floor" in the 'Not done' list of 'Hostel → Branch Development Rollout Complete - 2026-12-16': Wing and Floor are now implemented locally as optional levels.
- 'Approved Hostel-to-Branch Foundation - 2026-12-14' and 'Approved Hostel and Branch Lifecycle Policy - 2026-12-14' (Hostel deactivation deactivates child Branches): the cascade now runs only when no Branch of the Hostel has active Wings or Floors.
- 'Hostel → Branch Foundation Phase 3D - Main Branch Deactivation Guard' (the cascade bypasses the manual guard): it still bypasses the Main Branch guard, but not the active Wing/Floor check.

Open streams (each needs Raj's approval):
1. Commit the `RoomRepository.cs` fix and re-run the full suite on the final commit before any push. (Update 2026-12-16: the fix is committed as `21f3fe4`, and the branch matches its remote-tracking ref. The commit message reports a full-suite pass; this documentation sync did not re-run the suite.)
2. Push, PR and merge of `feature/hostel-branch-reactivation` and `feature/wing-floor-structure` (Raj opens PRs in the browser); the merge reference for `feature/hostel-branch-foundation` is still unrecorded. (Update 2026-12-17: done. PR #3 `95bd381` (hostel-branch-foundation), PR #4 `eafdf21` (reactivation and Wing/Floor implementation), PR #5 `87da31b` (documentation).)
3. Apply the two new migrations to Development (approval and `pg_dump` first).
4. Room → Branch and Bed → Room database foreign-key hardening (D3, separate stream); open questions on moving Rooms with occupied beds and on deactivating a Floor whose Rooms are all inactive.
5. Runtime-role validation and RLS extension: the application role is NOLOGIN with grants on only some tables, and the API runs as `postgres` in Development.
6. Cosmetic: the controller doc comment about tracked reads in `CurrentStateAsync` of `WingController`/`FloorController` is stale.
7. `branches.HostelId` NOT NULL; rollout to other environments (none exists); a caller for Main Branch provisioning.
8. Migrate the remaining role-gated endpoints, including Hostel and Branch, to permission codes.
9. Commit the `Docs/REFERENCE` → `Docs/WORKING` move.
10. Stale documentation lines: `TECHNICAL_DEBT.md:739`, `SPRINT_HISTORY.md:678` and `:686`, the AddHostelNameUniqueness "not applied" lines, and any permission-catalog counts (the catalog now has 13 rows).
11. Wing- and Floor-based reports (only `WingName`/`FloorName` are filled today) and UI work (not started).

## Wing/Floor Documentation Synchronization - 2026-12-16

This section brings the status above in line with Git. It is a documentation-only update: no code, migration or database change was made, and nothing was committed or pushed as part of it.

Wing/Floor Foundation implementation is complete on `feature/wing-floor-structure`.

Source control (verified from local Git):
- HEAD is `21f3fe4` (`fix(structure): order rooms before structure projection`). Its parent is the docs commit `edbe760`.
- `21f3fe4` changes only `backend/MaaChhatralaya.Persistence/Repositories/RoomRepository.cs`. It moves the ordering before the `RoomStructureView` projection and fixes the HTTP 500 on `GET /api/Room` introduced by `92948ee`.
- Between `349c14b` (Commit 7) and `21f3fe4`, `RoomRepository.cs` is the only non-documentation file that changed.
- Local `feature/wing-floor-structure` matches its remote-tracking ref `origin/feature/wing-floor-structure` (no commits ahead or behind). This comes from local refs only; no `git fetch` was run for this check.
- No PR has been opened and nothing is merged. (Update 2026-12-17: superseded; merged through PR #4 `eafdf21` and PR #5 `87da31b`.)
- The `Docs/REFERENCE` → `Docs/WORKING` move remains uncommitted by design.

Corrections to the section above:
- The 'Known issue' (uncommitted `RoomRepository.cs` fix) is resolved by `21f3fe4`.
- "Not pushed" and "plus 1 uncommitted fix" under 'Source control' are superseded.
- Open stream 1 (commit the fix) is done.

Validation evidence:
- The recorded 669/669 full-suite run (Release build 0 warnings/0 errors, disposable Testcontainers databases) used the working tree that already contained the `RoomRepository.cs` fix later committed as `21f3fe4`.
- The `21f3fe4` commit message states that the fix was validated with the full integration suite.
- This documentation sync did not re-run the build or tests.
- These are test results only. They are not evidence of deployment to any persistent database.

Migrations (unchanged, NOT APPLIED):
- `20261216094311_AddWingFloorStructure` and `20261216103129_AddStructurePermissions` are NOT APPLIED to Development or any other persistent database.
- Development remains at 39 applied migrations (latest `20261215175111_LimitHostelCodeForMainBranchCode`).
- Applying the two migrations needs Raj's approval and a `pg_dump` backup first.
- (Update 2026-12-17: superseded for Development. Both migrations were applied after approval and a verified backup; Development is at 41/41. See the section below.)

The remaining open streams are 2-11 in the list above.

## Wing/Floor Development Rollout and Lifecycle Validation - 2026-12-17

Scope: the isolated Development database `maa_chhatralaya_ef_development` only (dummy/test data). Raj approved each step before it ran. Staging and Production do not exist; nothing was deployed. This is not evidence of Production readiness.

Source control:
- PR #3 merged as `95bd381` (`feature/hostel-branch-foundation`).
- PR #4 merged as `eafdf21` (`feature/wing-floor-structure` up to `21f3fe4`: reactivation and the Wing/Floor implementation).
- PR #5 merged as `87da31b` (documentation commits `188871f` and `ff96aa9`).
- The backend source used for the runtime tests was identical to `origin/main` at `87da31b`.

Pre-migration backup:
- Full custom-format dump `maa_chhatralaya_ef_development-before-wing-floor-20261217-000113.dump` (119,303 bytes), kept in the maa-dev-backups folder on Raj's machine, outside the repository.
- SHA-256 `61f11024b9b80cdd7ee5054ef15bb0655656272911f2d9a02c68452d4fc1e8db`.
- Verified with `pg_restore -l`: 303 TOC entries, all 33 tables with data, 6 RLS policies, 1 trigger. A restore of this dump into a scratch database was not performed.

Migrations (Development only):
- `20261216094311_AddWingFloorStructure` and `20261216103129_AddStructurePermissions` were applied one at a time with `dotnet ef database update`; each exited 0.
- `__EFMigrationsHistory`: 39 → 40 → 41. Applied 41/41; pending 0.
- Schema verified: `Wings` and `Floors` tables, nullable `Rooms.FloorId`, 10 indexes, 4 composite foreign keys (ON DELETE RESTRICT), and SELECT/INSERT/UPDATE plus sequence USAGE for `maa_chhatralaya_app`. Existing rows were unchanged; the existing Room kept `FloorId` NULL until the assignment test below.
- Permission catalog: 3 → 13 definitions (the 10 `structure.*` codes). Grants: 3 → 13. All 10 new grants belong to the existing global SUPER_ADMIN system role. Development has no ADMIN role, so no ADMIN grants were created there (the migration grants ADMIN only where that role exists). No role was created and the permission model was not changed.

Runtime tests (Development API, `http` launch profile, seeding and background workers disabled, existing SUPER_ADMIN `dev-admin`; each write approved and sent once):
- Read-only smoke test: Wing/Floor endpoints registered; `GET /api/Wing/branch/1` returned 200 with an empty list; unauthenticated and invalid-token requests returned 401; no HTTP 500.
- Wing creation: `POST /api/Wing` returned 200 and created Wing 1 "Test Wing A" (`TEST-WA`) in Branch 1, active, with audit entry 9.
- Floor creation: `POST /api/Floor` returned 200 and created Floor 1 "Test Floor 1" (number 1) under Wing 1, active, with audit entry 10.
- Room 101 first-time floor assignment: `PATCH /api/Room/1/floor` returned 200; Room 1 `FloorId` NULL → 1, with audit entry 11. Full-record comparison showed Beds, BedAllocations and Students unchanged.
- Floor deactivation guard: `PATCH /api/Floor/1/deactivate` returned 409 `BUSINESS_RULE` "Floor cannot be deactivated while it has active rooms (1)."; no data or audit change.
- Wing deactivation guard: `PATCH /api/Wing/1/deactivate` returned 409 `BUSINESS_RULE` "Wing cannot be deactivated while it has active floors (1)."; no data or audit change.
- Each login added one `user_sessions` row and one `refresh_tokens` row; no other unexpected changes.

Automated Branch/Hostel lifecycle tests:
- `WingFloorHardeningTests`: 34/34 passed, 0 failed, 0 skipped, on disposable Testcontainers PostgreSQL (`Testing` environment).
- Coverage: Main Branch guard order, active Wing and active Floor blocks, Branch and Hostel HTTP 409, Hostel cascade after structure is deactivated, tenant isolation, and concurrency without deadlock.
- A full-record snapshot of Development before and after the run was identical: the tests did not touch Development.
- Branch 1 is the only Branch and the Main Branch, so its Main Branch guard answers before the Wing/Floor check; the Branch and Hostel Wing/Floor guards were therefore validated by these automated tests, not by live Development requests.

Development test data now present: Wing 1 (active), Floor 1 (active, under Wing 1), Room 1 assigned to Floor 1, audit entries 9-11. These rows cannot be deleted through the API; whether to keep or deactivate them is open.

Remaining limitations:
- ADMIN permission grants are untested in persistent Development (no ADMIN role exists there).
- The business rule for moving an occupied Room from one Floor to another is undecided (first-time assignment of occupied Room 101 was approved separately).
- A full restore drill of the pre-migration backup has not been completed.
- `20261216103129_AddStructurePermissions` cannot be rolled back through EF (its Down throws); rollback requires restoring the backup.

## Documentation and Governance Reconciliation - 2026-12-17

Current state (verified; supersedes earlier "current" wording where it differs):
- GitHub: PR #3 `95bd381` (Hostel → Branch foundation), PR #4 `eafdf21` (Wing/Floor implementation), PR #5 `87da31b` (documentation synchronization), PR #6 `aac49c8` (Wing/Floor Development rollout documentation). Local `main` is synchronized with `origin/main` at `aac49c8`.
- Development database: 41/41 migrations applied, 0 pending at the verified milestone; 13 permission definitions and 13 role-permission grants. Details: the section above. (Update 2026-12-17, later: 42/42; see the E1/D1 section below.)
- Wing/Floor lifecycle stream: CLOSED. Development runtime validation and the automated `WingFloorHardeningTests` (34/34, disposable databases) are recorded separately above.
- Backup: archive verification (`pg_restore -l`) passed. A restore drill of this specific backup was NOT performed.
- Governance: the Guruji-Raj Continuity Protocol is recorded in `AI_CONTEXT.md`, with a dated clarification of 'Team Role Definitions' in `DECISIONS_LOG.md`. "Claude First, Copilot Later" is the default resource-saving workflow; Claude may implement bounded tasks within Raj-approved scope; Raj remains the final decision maker.
- No Production or Staging environment exists; nothing here claims Production readiness.

Open (not decided; each needs Raj's decision or approval):
1. The business rule for moving an occupied Room from one Floor to another.
2. Whether a Floor whose Rooms are all inactive may be deactivated (today only active Rooms block).
3. ADMIN permission-grant coverage in Development (no ADMIN role exists there). (Update 2026-12-18: resolved; see 'Attendance Correction and Primary ADMIN - 2026-12-18'.)
4. A full restore drill of the Wing/Floor pre-migration backup.
5. Keeping or deactivating the Development test data (Wing 1, Floor 1, Room 1 on Floor 1).
6. Remaining database foreign-key hardening (D3: Room → Branch and Bed → Room, a separate stream).
7. Remaining permission-first migrations, including the role-gated Hostel and Branch endpoints.

The other open streams listed in 'Status Update 2026-12-16 - Wing/Floor Foundation' remain open unless marked done above.

## E1/D1 Negative Fee Assignment Amount - Completion (Development) - 2026-12-17

Status: fixed and applied to Development. Source changes are NOT committed or pushed. Production deployment is not completed; Staging and Production do not exist.
(Update 2026-12-17: committed as `ddc2cc7` and merged to `main` through PR #7, `68b0f28`. Open item 1 below is done.)

Defect (confirmed at runtime on a disposable clone of Development): `POST /api/FeeAssignment` accepted `AssignedAmount = -1` (HTTP 200). Afterwards the dashboard, fee, defaulter and branch-outstanding reads, that student's ledger and payments for that student returned HTTP 409. Development held no fee assignments, so no persisted data was affected.

Implemented:
- Application guard: `FeeAssignmentService.AssignAsync` rejects a negative amount with HTTP 409 before any write.
- Database: CHECK `CK_StudentFeeAssignments_AssignedAmount` (`"AssignedAmount" >= 0`), migration `20261217055901_AddAssignedAmountCheckConstraint`.
- Tests: negative-amount regression tests in `AssignmentOwnershipIntegrationTests`; new `AssignedAmountCheckMigrationTests` (upgrade, rejection, rollback, dirty data); `StructurePermissionMigrationTests` no longer asserts that its migration is the latest.
- Zero amount remains accepted.

Validation (working tree with the uncommitted changes, disposable PostgreSQL databases):
- Release build: 0 warnings, 0 errors.
- Full integration suite: 675/675 passed.
- No pending EF model changes. CI has not run these changes.

Backup and restore (before applying):
- `maa_chhatralaya_ef_development-before-assigned-amount-check-20261217-114003.dump` (130,352 bytes), in the maa-dev-backups folder on Raj's machine, outside the repository. State: 41 migrations.
- SHA-256 `ed9f811c6a5616a3c4c6f7a16edf67307f3a952aa29d899153da07638dc1e2ef`.
- Restored into an isolated container, with ownership and grants (the runtime role was created first): 35 tables, 171 rows, sequences and schema identical to Development.

Development migration (authorized by Raj):
- Preflight: 0 negative amounts, no other sessions, no schema drift from the 41 migrations in code.
- The rehearsed single-transaction SQL for this migration only was applied.
- Result: 42/42 applied. The constraint exists and is validated. The only data change was the `__EFMigrationsHistory` row; the only schema change was the constraint. No test data was inserted.

Open:
1. Commit the E1/D1 code, tests and migration (Development depends on a migration that is not in Git).
2. Whether a zero amount should be accepted.
3. Production deployment, when an environment exists.
4. Rollback target, if ever needed: `20261216103129_AddStructurePermissions` (drops only the constraint). Going lower is blocked by that migration.

## PR #7 Implementation Record - 2026-12-17

This section supersedes earlier "current" statements about `main`, migration counts, test counts and uncommitted E1/D1 work. Older sections are kept as history.

Current state:
- `main`: `68b0f28` (merge of PR #7).
- Development database: 44 migrations applied (latest `20261217155912_AddAttendanceDailyUniqueness`).
- Integration tests: 801/801 passed, run locally on Windows against disposable databases. Build: 0 warnings, 0 errors. No pending EF model changes.
- CI: the check results of PR #7 have not been verified.
- Staging and Production do not exist. Nothing here claims Production readiness.

Implemented and merged (PR #7):

| Change | Commit | Validation |
| --- | --- | --- |
| Negative `AssignedAmount` rejected (application and database CHECK) | `ddc2cc7` | Integration tests; CHECK applied to Development |
| SUPER_ADMIN account protection | `656959e` | Integration tests only; not exercised in Development |
| Attendance date inputs without a time zone no longer return 500 | `9505df5` | Integration tests |
| Hostel-wise IANA time zones (`Hostel.TimeZone`, default `Asia/Kolkata`) | `9505df5` | Integration tests; Development migration and API checks |
| Dashboard returns present, absent and percentage attendance figures (previously always 0) | `9505df5` | Integration tests |
| One attendance record per student per Hostel-local date (409 on a duplicate) | `1bbc01c` | Integration tests including concurrent requests; Development duplicate request returned 409 with no new record |

Development records:
- `AddHostelTimeZone` and `AddAttendanceDailyUniqueness` were applied after Raj's approval.
- Validation left attendance records 1 and 2 (student 2, 17 and 18 December, DEV-VALIDATION remarks) and their audit entries.
- The leftover validation session 33 was revoked. Other Development sessions remain active.

Pending (not implemented):
- Attendance correction: no API updates or deletes an attendance record, so a wrong mark cannot be corrected. The rule (who may correct, how history and audit are kept) is not decided. (Update 2026-12-18: decided, implemented and merged through PR #9.)

Migration risk: the account that runs migrations must own `StudentFeeAssignments`, `Hostels` and `Attendances`. See `DEPLOYMENT_GUIDE.md`, 'PR #7 Migrations'.

## Attendance Correction and Primary ADMIN - 2026-12-18

This section supersedes earlier "current" statements about `main`, migration counts, test counts and pending attendance correction. Older sections are kept as history.

Current state (verified):
- `main`: `7e7e37a` (merge of PR #10; includes PR #9, merge `5ef0e83`).
- Release build of `7e7e37a`: 0 warnings, 0 errors. Integration tests: 870/870, run locally on Windows against disposable databases. No pending EF model changes.
- CI: the "PR Validation" run for PR #10 (`cf22f6c`) succeeded. The "PR Validation" run for PR #9 (`3cc0b60`) also succeeded. No run exists for the merge commit itself. The staging deployment workflow is disabled.
- Development database: 47/47 migrations applied.
- Staging and Production do not exist. Nothing here claims Production readiness.

Implemented and merged:

| Change | PR / commit |
| --- | --- |
| Audited attendance correction for ADMIN and SUPER_ADMIN | PR #9, `3cc0b60` |
| Built-in ADMIN role provisioning and one Primary ADMIN per tenant | PR #10, `cf22f6c` |

Development records:
- `20261217173848_AddAttendanceCorrections` was applied after Raj's approval. One correction was then made on attendance record 1 (student 2) as a runtime check; correction history is permanent.
- `20261217190709_ProvisionBuiltInAdminRole` and `20261217192750_AddTenantPrimaryAdmin` were applied after Raj's approval, in one transaction.
- The built-in global ADMIN role now exists with 13 permission grants. No user holds it.
- `tenants.PrimaryAdminUserId` exists and is NULL for the existing tenant. The composite foreign key to `users(TenantId, UserId)` is validated.
- A row-by-row comparison before and after showed no existing row removed or changed (ignoring the new column). Only the ADMIN role, its grants and two migration history rows were added.
- Backup taken before these two migrations: `maa_chhatralaya_ef_development-before-primary-admin-20261218-022909.dump` (137,693 bytes), in the maa-dev-backups folder on Raj's machine. The archive was verified as readable. A restore drill was NOT performed.

Pending:
1. Create the first ADMIN user in Development and validate Primary ADMIN designation at runtime.
2. Decide the account recovery rule (see `TECHNICAL_DEBT.md`).
3. Implement Hostel/Branch scoped RBAC.
4. Review the deadlock risk in role change and deactivation.
5. Staging and Production validation, when those environments exist.

## UserAccessScopes Foundation - 2026-12-18

This section adds to, and does not replace, earlier statements. Decision: 'Hostel/Branch Scoped Access Rules' (2026-12-18). That entry is recorded in `DECISIONS_LOG.md` on the local, unpushed branch `docs/sync-main-20261218` and is not yet on `main`. `DECISIONS_LOG.md` is not changed here.

Branch `feature/user-access-scopes`, cut from `origin/main` `7e7e37a`. All changes below are uncommitted: not committed, pushed, merged or reviewed in a PR.

| Item | Status |
| --- | --- |
| Table `UserAccessScopes` and migration `20261218054418_AddUserAccessScopes` | Implemented and validated on disposable Testcontainers databases only |
| Management API `api/AccessScopes` (list, assign, revoke) and read-only `GET api/AccessScopes/readiness` | Implemented and validated |
| Audit of assign and revoke (module `RBAC`, written in the same transaction as the change) | Implemented and validated |
| `RoleGateParityTests` | Four gates added; pinned gate count raised from 104 to 108; no existing expectation changed |
| Scope enforcement | **NOT implemented** |
| Staff attendance-correction delegation | **Disabled** |
| Migration applied to Development | **NOT applied** |

Validation (local, Windows, disposable databases):
- Release build: 0 warnings, 0 errors.
- Integration tests: **907/907 passed** (870 baseline on `7e7e37a`, plus 14 schema tests and 23 API tests). Final run, after the parity-test update.
- EF: no pending model changes.
- Development database (`maa_chhatralaya_ef_development`), checked read-only before and after: unchanged. 47 migrations, no `UserAccessScopes` table, identical schema fingerprint, same audit-log, user and role-grant counts.
- Code review: no critical issues; minor findings are in `TECHNICAL_DEBT.md`, 'UserAccessScopes Review Follow-up - 2026-12-18'.
- CI has not run for this work. Staging and Production do not exist; nothing here claims Production readiness.

What the foundation does: an ADMIN or SUPER_ADMIN records that a user holds a role over one Hostel or one Branch, can list and revoke those records, and can read which eligible users still have no scope. It records data only.

What it does not do:
- **Enforcement is not implemented.** Nothing reads the table to allow or deny a request. WARDEN and ACCOUNTANT access is exactly as before, and the readiness response always reports `scopesEnforced: false`.
- **Staff correction delegation stays disabled.** Attendance correction remains limited to the built-in ADMIN and SUPER_ADMIN roles.
- JWT, the RBAC services, permission definitions and existing role gates are unchanged. No permission code was added, so scope management cannot be delegated.
- Legacy Staff records are never used to infer a mapping. No Staff, attendance or finance record is read or changed.
- Floor scope, Finance scope and stale-scope cleanup after a primary-role change are not built.

Pending, in order, each needing its own go-ahead:
1. Review and commit the schema and API work and this documentation.
2. Merge `docs/sync-main-20261218` so `main` records the approved decision.
3. Apply the migration to Development, only after separate approval and a verified backup. See `DEPLOYMENT_GUIDE.md`, 'UserAccessScopes Migration - 2026-12-18'.
4. Create and verify real scope mappings before any enforcement is designed.

## UserAccessScopes Clock-Skew Fix - 2026-12-18

This section supersedes the latest test count in 'UserAccessScopes Foundation - 2026-12-18' (907/907). That record is kept as history. The branch is still uncommitted and unpushed.

Fix (validated): revoking an access scope now stores `RevokedAtUtc` as the later of the current time and `GrantedAtUtc`. Previously a revoke handled by an instance whose clock lagged the grant would have failed `CK_UserAccessScopes_Revocation` and returned 500 instead of a normal result. No migration or schema change; no approved business rule changed. The fix is in `AccessScopeService.RevokeAsync`; revocation history, the audit entry, the 409 on a second revoke and tenant isolation are unchanged.

Validation (local, Windows, disposable Testcontainers databases only):
- Release build: 0 warnings, 0 errors.
- Three regression tests were added: a lagging clock still revokes with the stored revoke time equal to the grant time, a second revoke then returns 409 with either clock, and the row and audit history are preserved; a lagging clock with a failing audit service rolls the revocation back completely; a lagging clock cannot revoke another tenant's scope (404).
- Before the fix was restored, the skew test failed (500 instead of 200), which confirms it detects the bug.
- Targeted tests (access-scope API, schema and role-gate parity): **46/46 passed**.
- Full integration suite: **910/910 passed** (907 + 3 new tests). This is the latest count.
- EF: no pending model changes. `git diff --check` is clean.
- Development database (`maa_chhatralaya_ef_development`), checked read-only after the work: **unchanged**. 47 migrations, no `UserAccessScopes` table, identical schema fingerprint, same audit-log count.

Unchanged status:
- **Scope enforcement is NOT implemented.** Nothing reads the table to allow or deny access.
- **Staff attendance-correction delegation stays disabled.**
- The migration `20261218054418_AddUserAccessScopes` is **NOT applied to Development**.
- CI has not run for this work.

## UserAccessScopes Stale-Token Validation - 2026-12-18

This section supersedes the latest test count in 'UserAccessScopes Clock-Skew Fix - 2026-12-18' (910/910). Earlier counts (907/907, 910/910) are kept as history. The branch is still uncommitted and unpushed.

Result: **stale-token validation PASS. No production code defect was found**; only tests were added. No migration or schema change.

Scenarios (a JWT issued while the caller was a valid owner, then the database changed without revoking the session):
- ADMIN demoted to WARDEN: list, readiness, assign to a Hostel, assign to a Branch and revoke all return 403.
- Token role differs from the current database role, including a swap between the two owner roles (ADMIN to SUPER_ADMIN, and SUPER_ADMIN to ADMIN): 403 on every operation.
- Owner deactivated, directly in the database or through the API: 401 on every operation, because session validation refuses a deactivated user before the service runs. For the API case a second ADMIN was used, since the existing last-admin protection blocks deactivating the only ADMIN (409).
- Another tenant's owner: 404 on assign (Hostel and Branch) and revoke against tenant A data, and an empty list.
- Every denied case was compared before and after: no scope row (including revocation columns) and no audit entry changed.
- Controls: the same token works before the change, and a restored user with a fresh token works again.

Validation (local, Windows, disposable Testcontainers databases only):
- Release build: 0 warnings, 0 errors.
- Targeted tests (access-scope API, schema and role-gate parity): **54/54 passed**.
- Full integration suite: **918/918 passed** (910 + 8 new test cases: one four-case theory and four single tests). This is the latest count.
- EF: no pending model changes. `git diff --check` is clean.
- Development database (`maa_chhatralaya_ef_development`), checked read-only: **unchanged**. 47 migrations, no `UserAccessScopes` table, identical schema fingerprint, same audit-log count.

Coverage note: temporarily removing the service's token-role-match check failed 2 tests, so that check is covered. Temporarily removing the active-user and built-in-owner-role checks failed none: over HTTP a demotion always changes the role id and deactivation is stopped earlier by session validation, so those two service checks are defense in depth that HTTP tests cannot reach. A direct unit test would be needed and has not been written. The service code was restored unchanged.

Unchanged status:
- **Scope enforcement is NOT implemented.** Nothing reads the table to allow or deny access.
- **Staff attendance-correction delegation stays disabled.**
- The migration `20261218054418_AddUserAccessScopes` is **NOT applied to Development**.
- CI has not run for this work.

## UserAccessScopes Concurrency Validation - 2026-12-18

This section supersedes the latest test count in 'UserAccessScopes Stale-Token Validation - 2026-12-18' (918/918). Earlier counts (907/907, 910/910, 918/918) are kept as history. The branch is still uncommitted and unpushed.

Result: **one real defect was confirmed and fixed.** No migration or schema change; no approved business rule changed.

Confirmed defect: assigning a scope checked that the target Hostel or Branch was active but did not lock it. Hostel and Branch deactivation lock only their own rows, not the tenant lock, so a deactivation could commit between that check and the insert and leave an active scope on an inactive Hostel or Branch. Three tests demonstrated it (Hostel, Branch, and a Branch deactivated by its Hostel's cascade): the assignment finished instead of waiting for the competing deactivation.

Fix: `AccessScopeService.AssignAsync` now loads the Hostel or Branch with the existing row-lock lookup (`GetByIdForUpdateAsync`) that Hostel and Branch deactivation use. A competing deactivation either finishes first, so the assignment gets 409, or waits until the assignment commits. The lock is taken after the tenant lock and on a single row, so it adds no lock-order cycle with the existing deactivation paths.

Race validation (deterministic: a competing change is held uncommitted in a separate transaction, the assignment is sent, then the change commits):
- Target's role changed, target deactivated: the assignment waits for the tenant lock, then returns 409.
- Actor demoted: waits, then 403. Actor deactivated mid-request: waits, then 403 (session validation had already passed when the request began, so the service recheck refuses it). This shows that recheck is reachable in a race.
- Hostel, Branch and cascade deactivation: the assignment waits, then returns 409.
- Every denied case left zero scope rows and zero scope audit entries.
- Mixed load: 4 rounds of 6 simultaneous assignments racing a role change or a user deactivation returned only 200 or 409, with no 500s or deadlocks. The scope-row count equalled the successful assignments and the matching audit entries; every row was for the role held when the assignment ran, and no target was duplicated.
- Tenant isolation: with tenant A's lock held, tenant B's requests finished promptly (404 on A's data, an empty list) and A's own assignment stayed queued, then completed when the lock was released. Only tenant A's data and audit changed.

Validation (local, Windows, disposable Testcontainers databases only):
- Release build: 0 warnings, 0 errors.
- New tests: 9 cases (a four-case role-change and deactivation theory, a three-case Hostel and Branch theory, the mixed-load test and the tenant-isolation test), run 3 more times with no flakes.
- Targeted tests (access-scope API, schema, role-gate parity, Hostel and Branch): **297/297 passed**.
- Full integration suite: **927/927 passed** (918 + 9 new test cases). This is the latest count.
- EF: no pending model changes. `git diff --check` is clean.
- Development database (`maa_chhatralaya_ef_development`), checked read-only: **unchanged**. 47 migrations, no `UserAccessScopes` table, identical schema fingerprint, same audit-log count.

Unchanged status:
- **Scope enforcement is NOT implemented.** Nothing reads the table to allow or deny access.
- **Staff attendance-correction delegation stays disabled.**
- The migration `20261218054418_AddUserAccessScopes` is **NOT applied to Development**.
- CI has not run for this work.

## UserAccessScopes Owner-Role Guard Validation - 2026-12-18

This section supersedes the latest test count in 'UserAccessScopes Concurrency Validation - 2026-12-18' (927/927). Earlier counts (907/907, 910/910, 918/918, 927/927) are kept as history. The branch is still uncommitted and unpushed.

Result: **owner-role guard validation PASS. No production code defect was found**; only tests were added. No migration or schema change.

The guard (`AccessScopeService.RequireOwnerAsync`) accepts only an active user whose role id matches the token and whose role is the shared system role coded ADMIN or SUPER_ADMIN. It was tested directly on the real service against a real database (new file `AccessScopeOwnerGuardTests.cs`), with the caller's claims built to match the database exactly, so only the role definition and the active flag remained for the service to judge. HTTP tests cannot reach those cases.

Refused on assign, revoke, list and readiness, with every scope row and scope audit entry unchanged:
- WARDEN, ACCOUNTANT and STUDENT callers.
- A tenant-owned custom role named ADMIN or SUPER_ADMIN.
- A shared role carrying an owner code that is not a system role (only privileged SQL can create one; the database does not forbid it, so the guard must).
- An inactive actor holding a real ADMIN role with a matching role id (a deactivated actor is otherwise stopped earlier by session validation).
- A missing actor.

Accepted: a valid ADMIN or SUPER_ADMIN, recorded as granter and as revoker, with both operations audited; readiness still reports `scopesEnforced: false`. Another tenant's valid owner gets 404 on assign and revoke against tenant A data and an empty list, with no state change.

Mutation testing: the guard was broken seven ways (drop the active check, drop the token-role match, accept tenant-owned roles, accept non-system roles, accept any role code, also accept WARDEN, drop the system-role check). Each mutation fails at least one test once the final test was added. The system-role mutation survived the first test set, because the database was wrongly assumed to forbid a non-system shared owner role; a real test now covers it. The service file was restored to its original contents.

Validation (local, Windows, disposable Testcontainers databases only):
- Release build: 0 warnings, 0 errors.
- New tests: 12 cases.
- Targeted tests (access-scope, schema and role-gate parity): **75/75 passed**.
- Full integration suite: **939/939 passed** (927 + 12 new test cases). This is the latest count.
- EF: no pending model changes. `git diff --check` is clean.
- Development database (`maa_chhatralaya_ef_development`), checked read-only: **unchanged**. 47 migrations, no `UserAccessScopes` table, identical schema fingerprint, same audit-log count.

Unchanged status:
- **Scope enforcement is NOT implemented.** Nothing reads the table to allow or deny access.
- **Staff attendance-correction delegation stays disabled.**
- The migration `20261218054418_AddUserAccessScopes` is **NOT applied to Development**.
- CI has not run for this work.

## staff.view Permission-First Migration - 2026-12-18

Status: **implemented and validated on branch `feature/user-access-scopes`; uncommitted; not applied to Development.** This section is additive. Earlier sections and their test counts (907, 910, 918, 927, 939) are kept as history; the latest result is **966/966**.

Approved scope (Raj): migrate **only** `GET /api/staff` to a permission, following the 2026-12-14 decision "Permission-First Authorization Principles" in `DECISIONS_LOG.md` (not modified here). Existing role-gated endpoints stay unchanged until separately approved.

### What changed

| Item | Result |
|---|---|
| Endpoint | `GET /api/staff` moved from `[Authorize(Roles = "SUPER_ADMIN,ADMIN")]` to policy `staff.view`. |
| Permission | New code `staff.view` (`PermissionCodes.ViewStaff`), definition "View the tenant staff list". |
| Policy | Registered with the other permission policies in `Program.cs`. |
| Built-in owners | ADMIN and SUPER_ADMIN hold it by definition (`BuiltInOwnerPermissions`), so a built-in owner role created after the migration still works without a grant row. The migration also seeds a global grant row for each. |
| Owner-only rule | New `PermissionCodes.OwnerOnlyPermissions = [staff.view]`. `RolePermissionRepository.IsGrantedAsync` never lets a stored grant row confer it, for any role. |
| RBAC API | `PUT /api/rbac/roles/{id}/permissions/staff.view` returns 409 and writes nothing. Cloning a role skips it. Revoking still works. |
| Migration | `20261218080407_AddStaffViewPermission` (additive, see `DEPLOYMENT_GUIDE.md`). |
| Other Staff routes | POST, PUT and PATCH deactivate keep `[Authorize(Roles = "SUPER_ADMIN,ADMIN")]`. |

### Access outcome

- ADMIN and SUPER_ADMIN keep access and see only their own tenant's staff (tenant isolation unchanged).
- WARDEN, ACCOUNTANT and STUDENT stay denied (403); anonymous callers get 401. Their access is unchanged.
- **Custom roles cannot use `staff.view` until Hostel/Branch scope enforcement exists.** This is enforced in authorization, not only by missing default grants: a custom or look-alike role (tenant ADMIN, global non-system SUPER_ADMIN, and so on) is denied even with a stored grant row, and the RBAC API cannot create one.
- Scope enforcement is **NOT implemented**. The Staff list is not filtered by Hostel or Branch for anyone.

### Validation (disposable Testcontainers databases only)

- Release build: 0 warnings, 0 errors.
- `dotnet ef migrations has-pending-model-changes`: no changes; the model snapshot is byte-identical to before this migration.
- Targeted tests: **217/217** (staff, RBAC, parity, attendance, access scope and migration suites).
- Full regression: **966/966** (939 before, plus 27 new `StaffViewPermissionTests` cases).
- Mutation checks: removing the stored-grant exclusion, the RBAC refusal, or the clone filter each fails the new tests; the files were restored byte-identical.
- `git diff --check`: clean.
- Development DB (read-only check): unchanged. 47 migrations (last `20261217192750_AddTenantPrimaryAdmin`), `UserAccessScopes` absent, no `staff.view` definition or grant, 15 definitions, 28 grants, audit logs 21/max 21, 4 users, schema hash `739ee900ce14c483db4b628eb92bc3e1`.

### Existing tests whose pinned expectations were updated

No existing expectation was weakened; each encoded the old catalog or a state before a later additive migration.

- `RoleGateParityTests`: removed the `GET /api/staff` role-gate entry; pinned gate count 108 to 107 (the endpoint is no longer a role gate; its matrix stays in `AuthorizationParityTests`).
- `FeeCollectionTenantIsolationTests` and `StructurePermissionMigrationTests`: permission definition count 15 to 16; the "preserved grants" query excludes `staff.view`.
- `BuiltInAdminProvisioningTests`: a freshly provisioned ADMIN now has 14 grants (was 13) and `staff.view` is in the list; the existing-data test excludes `staff.view` from its unchanged-grants comparison and asserts only ADMIN and SUPER_ADMIN gain it.
- `AttendanceCorrectionIntegrationTests`: the "listed equals stored" check excludes `staff.view` (a built-in owner permission listed from the role).
- `UserAccessScopeSchemaTests`: the data-preservation test migrates to its own migration instead of the latest, so later additive migrations do not alter its fingerprint.

### Not done / still true

- **Not applied to Development.** Development has 47 migrations. **Two migrations are pending** there: `20261218054418_AddUserAccessScopes` and `20261218080407_AddStaffViewPermission`. Applying them needs separate approval and a verified `pg_dump` backup.
- CI has not run for this work. Nothing is committed, pushed or merged.
- Scope enforcement, Finance scope, Floor scope and staff attendance-correction delegation remain not implemented or disabled.

## Attendance, Student List and Frontend Foundation - Closure 2026-12-19

This section supersedes the "Not done / still true" lists above where they differ. Earlier sections are kept as history. It records work verified on 2026-12-18 and 2026-12-19 on branch `feature/user-access-scopes` (cut from `origin/main` `7e7e37a`).

### Implemented and validated

| Item | Status |
| --- | --- |
| `UserAccessScopes` (stored only), `staff.view`, active bed-allocation uniqueness, `Attendance.BranchId`, `attendance.mark`, `attendance.view` | Migrations `20261218054418` to `20261218161329` (six). **Applied to Development on 2026-12-18** after a verified `pg_dump` backup and a disposable-copy dry run; one at a time; history 47 to 53; validated. |
| Attendance: bulk mark, branch reads, pending list, hostel breakdown, branch analytics | Implemented. `attendance.mark` and `attendance.view` are built-in-role-only (ADMIN, SUPER_ADMIN, WARDEN). |
| Legacy `Attendance.BranchId` | **Stays NULL. Never inferred or backfilled** (Raj's decision). New rows carry the branch. |
| `student.view` and `GET /api/Student/list` | Implemented and validated. Tenant-wide, built-in-role-only (ADMIN, SUPER_ADMIN, WARDEN, ACCOUNTANT; the attendance list is unchanged, so ACCOUNTANT keeps its read access and gains no attendance access). Server-side search over name or code, branch and active filters, validated paging, deterministic order, and a slim row with **no mobile, email or address**. The legacy role-gated student endpoints are unchanged. |
| Migration `20261218180329_AddStudentViewPermission` | Data-only; model snapshot unchanged. **NOT applied to Development** (needs Raj's approval; Development has only the SUPER_ADMIN and ADMIN roles). |
| Frontend (`Src/`) | Real sign-in, permission-gated ERP shell, Home attendance dashboard, Bulk Attendance and Students List. Authorization is the backend's: the UI gates on permission codes only, never on `roleCode`, and the branch filter is stated not to be scope enforcement. |

### Validation evidence

- Backend full integration suite, rerun at closure on 2026-12-19: **1183/1183 passed** (Release, disposable Testcontainers databases; the earlier recorded counts 907, 918, 927 and 966 are history).
- Frontend: `tsc -b` clean, `npm run build` OK, Vitest 100/100.
- EF: no pending model changes. Disposable demo databases and servers were removed after use.
- Development (`maa_chhatralaya_ef_development`): 53 migrations, newest `20261218161329_AddAttendanceViewPermission`; no student-permission migration applied.

### Not implemented / still true

- Hostel/Branch scope enforcement is **NOT implemented** for student, attendance or staff reads. The branch filter on the Students list narrows the list only.
- Staff attendance-correction delegation stays disabled.
- Student contact data is still returned by the legacy role-gated endpoints (`GET /api/Student`, `/{id}`, `by-code`) as the raw entity.
- No Staging or Production environment exists. CI has not run for this work.

### Planned, NOT implemented: Student Registration and Admission (backend plan, 2026-12-19)

Raj approved these principles: Registration and Admission are separate; permission-first student management with separate `student.detail`, `student.contact.view` and `student.create`; sensitive personal data protected; one active student per bed; available room and bed selection; duplicate mobile or email **warns and never blocks**; history preserved; no staff scope enforcement until legacy scope mapping is verified; existing access preserved safely; SUPER_ADMIN is platform-only and customer-data access is not expanded without authorized support controls.

The plan (no code written): Registration creates a person record with no bed and is never attendance-eligible; Admission is one transaction that locks the student and bed and assigns an available bed; re-admission keeps the student code. Evidence behind it: `Students`, `BedAllocations` and `Beds` have primary keys only (no foreign or check constraints); attendance eligibility is `IsActive` plus branch with no allocation test; the legacy create accepts an occupied bed and does not allocate; `Allocate` does not keep `Student.BedId` in step.

### Open decisions (for Raj)

1. SUPER_ADMIN platform-only: remove it from `student.view` (the migration is unapplied, so it can be corrected now) and from the legacy student gates?
2. Which permission gates the admission and bed-assignment action (a fourth code or `student.create`)?
3. Which roles hold `student.contact.view` (ACCOUNTANT reads contact data today)?
4. Fate of the legacy create and of `Allocate` consistency when the new path exists.
5. Contact edits: separate permission and audit?
6. Required fields at Registration and at Admission (gender, date of birth, guardian, ID proof).
7. Re-admission rules and Only Food (person with no admission, service category).
8. Status names; duplicate-warning detail; who decides repairs if diagnostics find legacy inconsistencies.
9. Approval to apply `AddStudentViewPermission` to Development.
10. `DECISIONS_LOG.md` entries for the above: that file is not changed here (an earlier entry lives on the unpushed branch `docs/sync-main-20261218`).

## Documentation Synchronization 2026-12-19 (after PR #11)

This section supersedes the "Open decisions" list in 'Attendance, Student List and Frontend Foundation - Closure 2026-12-19' where they differ, and the statement there that `DECISIONS_LOG.md` is unchanged. Earlier sections stay as history.

### Verified status

| Item | Status |
| --- | --- |
| PR #11 | **Merged into `main`** (merge commit `35bff6b`; head `1e093b6`). CI on the head commit: all six checks passed (PR validation gate, build, PostgreSQL integration tests, disposable migration safety, NuGet audit, secret scanning). Backend 1183/1183 and frontend 100/100 at closure. |
| RBAC, Attendance, Student List | **Implemented and tested** (`UserAccessScopes` stored only; `staff.view`, `attendance.mark`, `attendance.view`, `student.view`; bulk attendance and branch reads; `GET /api/Student/list`; frontend shell, attendance dashboard and Students list). |
| Development database | 53 migrations, newest `20261218161329_AddAttendanceViewPermission`. **`20261218180329_AddStudentViewPermission` is NOT applied to Development**; it needs Raj's approval, a fresh backup and a disposable-copy dry run. |
| Registration / Admission redesign | **NOT implemented.** Planned only. `POST /api/Student` is unchanged and does not allocate a bed. |
| Student detail, contact view, `student.create`, `student.admit` | **NOT implemented**; awaiting design approval. |
| Automatic meal attendance, central attendance engine, hardware methods | **NOT implemented**; proposals only. |
| Themes | **NOT implemented.** |
| Scope enforcement, authorized support access | **NOT implemented.** |

### Decisions recorded on 2026-12-19 (see `DECISIONS_LOG.md`)

Approved: Light, Dark and System themes (default System); Registration separate from Admission; re-admission retains person, code and history with a new agreement, current plan and pricing; Only Food without Hostel Admission (subscription, advance and partial payments, optional refundable deposit); SUPER_ADMIN is platform-team-only and the customer Business Owner is ADMIN; customer-data support access requires authorization, a reason and an audit; no abrupt legacy access removal; duplicate contacts warn and never auto-block; no automatic legacy-data repair; staff scope enforcement awaits mapping verification. Also approved as principles: permission-first student management with `student.detail`, `student.contact.view` and `student.create`, protected contact data, one active student per bed, available room and bed selection, preserved history.

Proposed, not approved: a central attendance engine (QR, Barcode, RFID, Face, Fingerprint, Entry/Exit, configurable methods) and independent Meal Service Tracking (eligibility, duplicate prevention, manual confirmation, dashboard, audit, future hardware), with meal receipt kept separate from consumption and from hostel attendance.

### Pending design approval

`student.admit`; exact detail and contact permission design and DTOs; contact editing and its audit; role grants (ACCOUNTANT reads contact data through legacy endpoints today); the transactional bed-admission design; the transition of the legacy student endpoints; the final registration fields. Also pending: whether to correct `AddStudentViewPermission` (it grants SUPER_ADMIN) before it is applied to Development.

### Resolved from the previous open list

Items 1 (SUPER_ADMIN direction), 7 (re-admission and Only Food model, prices still open) and 10 (`DECISIONS_LOG.md`) of 'Closure 2026-12-19' are answered by the decisions above. Items 2 to 6, 8 and 9 remain open.

### Next steps (each needs its own go-ahead)

1. Raj reviews the Registration, Admission and permission design; then implement backend first, additive migrations on disposable databases only.
2. Decide the `student.view` grant to SUPER_ADMIN before applying that migration to Development.
3. Verify the legacy scope mapping before any scope enforcement.
4. Design approval for the attendance engine and Meal Service Tracking proposals.
