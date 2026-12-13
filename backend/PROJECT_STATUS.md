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

Validation: the latest solution build passed with 0 warnings and 0 errors; 290 tests passed. The user reported Swagger validation of `GET /api/Student/by-code/MCH-STU-000001` returning HTTP 200. This report was not independently rerun during documentation updates.

## Student Admission Validation - 2026-12-13

- Applied and verified `AddNumberSeriesConfigurationVersion` in the isolated Development database only. Do not infer migration state for other environments.
- Restored Development admin authentication and completed one live admission: Bed 2 (`A2`), Student 2 (`MCH-STU-000002`), and active BedAllocation 2. Readback confirmed the Student references the expected Branch, Room, and Bed, and the allocated Bed is occupied.
- Validated the separate API operations for Bed creation, Student creation, and Bed allocation, plus the resulting records and readiness. Solution build passed with 0 warnings and 0 errors.
- Student creation now rejects a Room outside the selected Branch and a Bed outside the selected Room. Focused integration regression cases were added; the full integration suite was not rerun for this update.

This evidence is local to the isolated Development database; it does not establish Staging or Production readiness.

## Staff Foundation API - 2026-12-13

- Implemented authenticated `POST /api/staff` using the existing Staff service and EmployeeCode generation flow.
- Request input is limited to required `FullName` (maximum 200 characters); response data includes `StaffId`, `EmployeeCode`, `FullName`, and the authenticated `TenantId`.
- Creation is restricted to existing `SUPER_ADMIN` and `ADMIN` roles. No update/delete endpoints or schema changes were added.
- Added a guarded, Development-only provisioning command for missing Employee NumberSeries. It uses each existing tenant's Student prefix, preserves existing series/counters, and reports tenants without a Student series.
- The command ran against the isolated Development database: Tenant 1 (`DEV_AUTH`) was created with prefix `MCH` and `LastNumber=0`; a repeat run verified `AlreadyExists` without changing the counter.
- Automatic provisioning for newly created tenants and deployment of the Staff migration remain separate prerequisites.

Validation: Release solution build passed with 0 warnings and 0 errors. Focused Staff API, identifier, and tenant-isolation integration tests passed 43/43; the new provisioning integration tests passed 2/2 against disposable PostgreSQL.

### Staff Read MVP

- Added `GET /api/staff` for `SUPER_ADMIN` and `ADMIN`, returning StaffId, EmployeeCode, FullName, and TenantId in the existing response envelope.
- Results are limited to the authenticated tenant, including SUPER_ADMIN requests. Empty results return an empty array.
- No pagination, update/delete APIs, or schema changes were added.

Validation: Release solution build passed with 0 warnings and 0 errors. Focused Staff API and identifier tests passed 12/12, including 5 new read cases covering created-record readback, cross-tenant exclusion, empty results, and role denial.

### Staff-Branch Foundation

- Added nullable Staff BranchId; unassigned records and existing Staff API payloads remain valid.
- Staff creation validates any supplied BranchId through the tenant-scoped Branch repository before generating EmployeeCode.
- Added a composite `(TenantId, BranchId)` foreign key, Branch alternate key, and Staff lookup index with restrictive deletion.
- Generated `20261213163608_AddStaffBranchAssignment`; it has not been applied to Development or another persistent database. No transfer API, history, or automatic assignment was added.

Validation: Release build passed with 0 warnings/errors. Staff API, identifier/branch relationship, and database baseline tests passed 19/19 in disposable PostgreSQL, including 4 new branch cases.

### Student Transfer Application Foundation

- Added `IStudentTransferService.TransferAsync(studentId, destinationBedId)` without an API.
- One tenant transaction releases the source allocation/bed, creates the destination allocation, updates Student BranchId/RoomId/BedId, and records the audit event.
- StudentCode, TenantId, CreatedAt, and prior allocation records are preserved. Student locks precede ordered bed locks and the source allocation lock.
- Rejects inconsistent source allocations, foreign references, inactive destination hierarchy, occupied destinations, and transfer to the current bed.
- No migration, transfer-history table, or persistent database changes were introduced.

Validation: Release build passed with 0 warnings/errors; 42 focused transfer, bed-allocation concurrency, and Student tenant-isolation tests passed, including 12 new transfer cases.

### Student Transfer API

- Exposed `POST /api/students/{id}/transfer`, restricted to `SUPER_ADMIN`, `ADMIN`, and `WARDEN`, without changing existing Student routes.
- Accepts positive `destinationBedId`; tenant identity comes from authentication.
- Reuses the transfer service, returning permanent StudentCode and old/new BranchId, RoomId, and BedId in the existing API response envelope.
- Placement snapshots are captured inside the locked transaction and returned only after commit. No schema, migration, or transfer-history changes were added.

Validation: Release build passed with 0 warnings/errors; 57 focused transfer/API, allocation concurrency, Student isolation, and controller regression tests passed. Fourteen new API cases cover successful same/cross-branch transfers, unchanged StudentCode, occupied destinations, tenant isolation, authorization, and invalid input. Live Swagger execution was not performed.

### Student Allocation History API

- Added read-only `GET /api/students/{id}/allocation-history` for the approved `SUPER_ADMIN` and `ADMIN` roles.
- Returns StudentCode with active and released allocations ordered by AllocatedDate, then AllocationId, including Bed/Room/Branch identifiers and display names.
- Reuses the allocation repository and service. Tenant-filtered left joins preserve records with unavailable location references; details are nullable rather than exposing another tenant's data.
- Location details reflect current referenced entities, not historical snapshots. The response is allocation history, not a guaranteed transfer-only ledger.
- No schema, migration, or persistent database changes were introduced.

Validation: Release build passed with 0 warnings/errors; 70 focused history, transfer, allocation concurrency, Student isolation, and controller tests passed, including 13 new history cases. Live Swagger validation remains separate.