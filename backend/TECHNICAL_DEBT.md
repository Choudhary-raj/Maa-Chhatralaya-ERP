# Maa Chhatralaya ERP - Technical Debt Register

## Purpose

This document tracks:

- Known technical debt
- Pending improvements
- Architectural gaps
- Future refactoring work
- Security improvements
- Performance optimizations

Important:

Technical debt is not necessarily a bug.

Technical debt is work intentionally postponed to maintain sprint progress.

---

# Priority Levels

🔴 Critical

Must be completed before production.

🟠 High

Should be completed before major expansion.

🟡 Medium

Important but not blocking.

🟢 Low

Can be completed later.

---

# Dashboard Module

Status:

🔄 In Progress

Priority:

🟡 Medium

Pending:

- Occupancy Percentage KPI
- Transaction Count KPI
- Total Complaints KPI
- Dashboard Validation

Impact:
Dashboard not fully representative.

---

# Security

Status:

🔄 Partial

Priority:

🔴 Critical

Completed implementation:

- Password Reset Flow
- Account Lockout
- Refresh Token Rotation
- Security Headers
- Security Settings Module
- Reverse Proxy Hardening
- Subscription Foundation
- Refresh Endpoint Rate Limiting
- Structured 429 Responses

Pending:

- Apply the generated `AddRefreshTokens` migration during database deployment
- Email Verification
- Configure and verify production Postmark password-reset email delivery
- Brute Force Protection: review shared-IP and per-instance rate-limiting limitations
- Complete security review before production deployment

Impact:

Production security not yet complete.

---

# Audit Trail Automation

Status:

🔄 Pending

Priority:

🟠 High

Current State:

Audit module exists.

Missing:

- Automatic audit generation
- Middleware integration
- User action tracking

Impact:

Administrative traceability incomplete.

---

# Exception Handling

Status:

🔄 Partial

Priority:

🟠 High

Current State:

Global Exception Middleware exists.

Review Required:

- Validation exception handling
- Authorization exception handling
- Database exception handling

Impact:

Error consistency may vary.

---

# Caching

Status:

❌ Not Started

Priority:

🟡 Medium

Future Options:

- IMemoryCache
- Redis

Targets:

- Dashboard
- Reports
- Static Configuration

Impact:

Potential performance bottlenecks.

---

# Background Jobs

Status:

🔄 Partial

Priority:

🟡 Medium

Current:

- Fee-due and promise-to-pay hosted reminder workers run daily.
- Worker failures are logged and contained without stopping the API host.
- Worker start, completion, duration, and processed count are logged.
- Fee-due reminders cover all eligible tenants and preserve each assignment's tenant and recipient.

Future Options:

- Hangfire
- Quartz.NET

Candidates:

- Notifications
- Report Generation
- Distributed scheduling and locking

Impact:

Reminder scheduling still depends on the API process restart time and requires distributed coordination before multi-instance deployment.

---

# File Management

Status:

❌ Not Started

Priority:

🟡 Medium

Future Features:

- File Upload
- Student Documents
- Hostel Documents
- Complaint Attachments

Impact:

Document management unavailable.

---

# Automated Testing

Status:

🔄 Partial

Priority:

🔴 Critical

Required:

- Unit Tests
- Integration Tests — expand existing coverage and run PostgreSQL-backed rate-limiting tests when Docker is available
- Repository Tests
- API Tests

Target:

80%+ coverage for core modules.

Impact:

Regression risk increases.

---

# CI/CD Pipeline

Status:

❌ Not Started

Priority:

🟠 High

Suggested:

- GitHub Actions
- Build Validation
- Automated Testing
- Deployment Pipelines

Impact:

Manual deployment risk.

---

# SaaS Readiness

Status:

🔄 Partial

Priority:

🟠 High

Completed:

✅ Multi-Tenancy

✅ RBAC

✅ Tenant-Aware Modules

Pending:

- Subscription Plans
- Billing
- Licensing
- Usage Metering

Impact:

Commercial SaaS model incomplete.

---

# Tenant Isolation Review

Status:

🔄 Review Required

Priority:

🔴 Critical

Review:

- TenantId filtering
- Cross Tenant Access
- Report Isolation
- Dashboard Isolation

Phase 1 implemented:

- Hostel reads, updates, and deactivation are tenant-scoped; SUPER_ADMIN creation for a specified tenant is preserved.
- Student creation validates branch, room, and bed tenant ownership; room creation validates branch ownership.
- Focused integration tests cover these boundaries, including foreign and nonexistent references and rejected writes. All 10 focused cases and all 69 integration cases passed.

Remaining:

- Bed creation now validates tenant ownership of the referenced room; review existing records for invalid references.
- Review role restrictions for hostel endpoints. Phase 1 did not change authorization policies; student endpoint role restrictions were implemented separately.
- Decide whether to enforce branch-room-bed hierarchy consistency and investigate existing inconsistent references. No historical data was changed.
- Evaluate database-level tenant constraints; current ownership checks are application-level.
- Allocation and checkout now use tenant-scoped transactional row locks, but no database uniqueness indexes enforce active bed/student allocations. Review historical duplicates and occupancy inconsistencies before any separately approved remediation or migration. Older instances and direct database writers can bypass the lock protocol.
- Continue cross-tenant, report, and dashboard isolation review across remaining modules.

Impact:

Most important production security concern.

---

# API Standardization

Status:

🔄 Review Required

Priority:

🟡 Medium

Review:

- Naming conventions
- Consistent responses
- DTO consistency

Impact:

Maintainability improvement.

---

# Performance Optimization

Status:

Future

Priority:

🟢 Low

Targets:

- Dashboard queries
- Reporting queries
- EF Core optimization
- Database indexing

Impact:

Needed after growth.

---

# Monitoring & Observability

Status:

🟡 Application instrumentation implemented; platform setup pending

Priority:

🟠 High

Implemented:

- Health Checks (`/health/live`, `/health/ready`)
- Structured JSON console logs with stable monitoring event names
- Request, exception, security (failed login, lockout, rate limit), database readiness, email, and worker events
- Alert rules, dashboard design, and alert-testing procedure documented in DEPLOYMENT_GUIDE.md

Remaining before the Monitoring blocker can close:

- Provision Grafana Cloud: log collector, liveness and readiness probes, alert rules, dashboard, on-call paging
- Provider database, storage, slow-query, backup, and PITR alerts
- Assign primary and backup owners for each alert
- Execute the staging alert tests and record evidence
- Postmark bounce/delivery visibility (status page subscription; webhooks later)
- Application metrics (OpenTelemetry) remain optional; p95 latency is derived from request logs

Tools:

- Serilog
- Grafana Cloud
- OpenTelemetry (future)

Impact:

Production visibility limited.

---

# Frontend Platform

Status:

Future

Priority:

🟡 Medium

Pending:

- React Frontend
- Admin Portal
- Warden Portal
- Student Portal

---

# Mobile Platform

Status:

Future

Priority:

🟢 Low

Planned:

- Android App
- Push Notifications
- Mobile Dashboard

---

# Technical Debt Rules

When closing a sprint:

Review:

1. New debt introduced

2. Existing debt removed

3. Priority changes

Update this file accordingly.

Never hide technical debt.

Document it.

Track it.

Prioritize it.

---

# Current Top 5 Priorities

1. Staging environment deployment and pilot-customer onboarding readiness
2. Production backup automation and restore evidence retention
3. Grafana Cloud and monitoring dashboard deployment
4. Development database migration alignment
5. Broader tenant-isolation review and database-level recipient integrity

---

Last Updated:

2026-12-10

# Documentation Synchronization - Resolved and Outstanding Items

## Resolved from Active Technical Debt

- Authorization Chapter controller RBAC hardening for the identified operational, hostel, student, and notification controllers.
- Session-bound JWT validation and role-change session revocation.
- Student, room, and bed-to-room ownership validation.
- Postmark email provider implementation and production startup validation.
- `/health/live` and `/health/ready` health checks.
- Worker exception isolation, multi-tenant reminder coverage, and startup enablement switch.
- Dependency remediation for `Microsoft.Bcl.Cryptography` and `System.Text.Json`.
- Restore drill execution and backup/restore/data-validation evidence.
- API, security, email, worker, and database-readiness monitoring event implementation.
- Notification recipient active-user and tenant validation at the repository boundary, including reminder-worker inserts.

## Active Outstanding Items

1. Development database migration alignment
2. Grafana Cloud deployment
3. Monitoring dashboard deployment
4. Staging environment deployment
5. Pilot-customer onboarding readiness
6. Database-level notification recipient tenant integrity
7. Production backup automation

## Operational-Readiness Status

- Integration tests: 189/189 passing.
- Application and security hardening: substantially implemented.
- Restore drill: executed and verified; exact RPO/RTO evidence must remain attached to the operational restore record.
- Monitoring: application instrumentation implemented; platform provisioning and dashboard deployment pending.
- Production backup: drill evidence exists, but recurring automated production backup has not closed.

# Open Sprint-1 Technical Debt

The following items remain open:

- **Outbox Pattern:** Delivery guarantees and reliable outbound-event processing are not implemented.
- **Idempotency Foundation:** Request idempotency keys and replay protection are not established across relevant workflows.
- **Permission Framework:** Balance-transfer operations and financial reporting use database-backed permission grants; permission administration, broader fine-grained authorization and audited delegation remain pending.
- **Production backup automation evidence:** A restore drill is complete, but recurring production backup automation evidence remains open.
- **Test-host architecture follow-up:** Disposable test-host setup and host startup behavior require further architectural follow-up.

# High Priority Technical Debt

## Security

### JWT Secret Management

Current State:
JWT secret is removed from tracked appsettings.json. Development uses .NET User Secrets, and Staging/Production use the Jwt__Key environment variable. The API validates the key during startup.

Risk:
The previously committed key must be treated as compromised. Rotating it invalidates tokens signed with the old key.

Required Action:
✅ Completed: configure a new key in User Secrets for Development and as Jwt__Key in Staging/Production.

Status:
✅ Completed

### Password Reset Delivery

Password reset tokens are stored as SHA-256 hashes and Postmark delivery is implemented. Configure the provider credentials, verified sender, and `PasswordReset:ResetLinkBaseUrl` per environment, and verify actual delivery and alerts before enabling password reset in production. Reset/change revokes refresh sessions; subsequent requests with revoked session-bound access JWTs are rejected.

Status:
⚠️ Production email delivery required

## Security Hardening Roadmap

### High Priority

- Move JWT Secret to Environment Variables
- Implement Rate Limiting for Authentication APIs — implemented; deployment review remains
- Implement Account Lockout after multiple failed login attempts — implemented
- Enforce HTTPS only in production
- Perform complete security review before production deployment

---

# Security Settings Module

`AddUserSessions` is generated but has not been applied to a persistent database. Apply it through the controlled migration process before deploying the security settings API and session-validation middleware. The migration backfills eligible active refresh-token families and initializes `LastPasswordChangeUtc` from each user's creation timestamp.

Session-bound JWT validation performs a database check for authenticated requests. Monitor request latency and database load after deployment; retain the validation because it enforces immediate access-token invalidation after session revocation.

Session-less legacy JWTs are rejected. Clients must remove stale bearer headers before login or refresh. Requests already past session validation can complete; direct database role changes or older application instances may bypass role-change revocation. Role-ID comparison does not detect an A-to-B-to-A role change during an in-flight login.

## Reverse Proxy and Security Headers

The API now trusts forwarded headers only from configured proxy IPs/CIDRs, and does not trust any forwarded headers when both allowlists are empty. Before deployment behind Nginx, Traefik, Azure App Service, or IIS, configure and periodically review the actual ingress addresses. Incorrect or overly broad allowlists can enable client-IP spoofing and undermine IP-based rate limiting.

The current Swagger-compatible CSP permits `unsafe-inline` scripts and styles. This is retained for the existing Swagger UI; evaluate nonce-based CSP if the API begins serving first-party browser content or if Swagger is moved behind a separate development-only endpoint.

## Authentication Rate-Limiting Follow-up

Commit 57202e2 added configurable refresh throttling and structured HTTP 429
responses with Retry-After. Login and password-reset policies are also
configurable.

- Review limits for clients sharing a public IP.
- Review per-instance enforcement before multi-instance deployment.
- Run the PostgreSQL-backed rate-limiting integration test when Docker is available.
- Consider coverage for valid-token refresh, window replenishment, and distinct client IPs.

## Subscription Foundation

The subscription data model, plan catalog, trial flow, quota checks, and SUPER_ADMIN management APIs are implemented. The generated `AddSubscriptionFoundation` migration is not applied; deploy it only through the controlled migration process.

Pre-existing tenants are migrated to `Unassigned` with no plan and no quota enforcement. New tenants receive a 30-day Starter Trial, with quota enforcement beginning only after SUPER_ADMIN activation/plan assignment. Billing provider integration is not included. Starter/Professional annual prices and active-bed quota values remain provisional because no annual prices or bed limits were specified.

## Local Foundation Follow-up - 2026-12-12

Completed locally:
- Fail-closed EF query filters for 16 business entities and tenant-scoped reminder worker execution.
- Transactional conditional claims for fee-due and promise-to-pay reminders.
- Duplicate JWT service and design-time DbContext factory cleanup; the remaining factory requires an explicit migration connection.
- Removal of the three empty CI workflow placeholders without changing the PR validation workflow.

Remaining:
- PostgreSQL RLS enforcement and verification on application tables remain separate from the EF filter foundation. Authentication and platform entities need their existing special handling preserved.
- Coordinate deployment of the reminder claim protocol across worker instances; older instances and direct writers can bypass it. Existing duplicate notifications are not repaired by these changes.
- Confirm production secret usage and operational configuration through the approved security and deployment processes; local cleanup does not establish deployed state.
- Verify the workflow cleanup in GitHub CI and confirm branch-protection dependencies. Main-push validation is not added by the cleanup.
- Outbox delivery, idempotency, backup automation, monitoring deployment and safe staging rollout remain open.

Latest local baseline: build passed with 0 warnings and 0 errors; 204 integration tests passed. This does not establish deployment or persistent database migration status.

## Development Login Blocker - Closed 2026-12-12

Status: **Development login blocker CLOSED.**

Resolved for local Development:
- Docker/Windows PostgreSQL port ambiguity was removed by isolating Docker on `127.0.0.1:5433`.
- A separate EF-aligned `maa_chhatralaya_ef_development` database was created, preserving the incompatible legacy database and its data.
- All 23 existing migrations were applied and verified in the new database. Login/security tables and required user columns are present.
- The guarded, opt-in Development Authentication Seeder provides minimal authentication data through existing tenant/user services and current password hashing.

Closure evidence:
- Build passed without warnings/errors; focused seed/JWT regression tests passed 8/8.
- Live login issued JWT/refresh tokens with HTTP 200.
- Authenticated security profile and SUPER_ADMIN authorization returned HTTP 200.
- Readiness returned HTTP 200 `Healthy`; an active matching refresh-token/session pair and repeat-seed idempotency were verified.
- Evidence code: [seeder](MaaChhatralaya.API/Development/DevelopmentAuthenticationSeeder.cs), [guard tests](MaaChhatralaya.IntegrationTests/DevelopmentAuthenticationSeedTests.cs), [JWT regression test](MaaChhatralaya.IntegrationTests/AuthenticationJwtIntegrationTests.cs).

Scope limits:
- Earlier pending-migration statements remain applicable to environments not separately verified; this closure applies only to the new Development database.
- Staging/Production alignment and legacy-schema compatibility remain separate work. Do not apply the initial EF migration chain to the populated legacy schema.
- Temporary database-target diagnostics remain in place and require removal after diagnostics are complete; they are not part of the permanent authentication design.

## Staff Foundation Design Decisions - 2026-12-13

Completed: Staff Foundation, EmployeeCode Platform, Employee NumberSeries Provisioning, Staff Create/Read APIs, and Staff Branch Foundation implementation.

Staff and User are separate concepts. The approved EmployeeCode format is `{TenantPrefix}-EMP-{Sequence}` with a maximum length of 44 characters; this supersedes the older 30-character data-design specification.

Validated: EmployeeCode generation produced `MCH-EMP-000001`, `MCH-EMP-000002`, and `MCH-EMP-000003`; Staff Create/Read Swagger validation was reported successful by the user. Release build passed with 0 warnings/errors and the combined focused Staff/Student package passed 91/91 tests.

Resolved business decisions: One Staff has at most one current Branch, with existing records remaining valid and unassigned. Future Staff transfers may change BranchId but never EmployeeCode.

Deferred:
- Rollout of `20261213163608_AddStaffBranchAssignment`: generated and tested in disposable PostgreSQL, not applied to Development or another persistent database. (Update: applied to Development on 14-Dec-2026; see 'Staff Branch Follow-up - 2026-12-14'.)
- Automatic Employee series provisioning for new tenants and employee backfill.
- Full-suite/CI validation of this package.

Future Backlog:
- Staff transfer API and Staff transfer history.
- Lifecycle transitions, rehire rules, and exit behavior.
- Remaining update/delete role access, API versioning, pagination and filters. Staff creation and list reads are restricted to `SUPER_ADMIN` and `ADMIN`; list results are tenant-scoped.
- Existing employee data source, import mapping, preservation of existing codes and duplicate handling.
- Automatic Employee series provisioning for new tenants, default prefix/settings ownership, and case-insensitive uniqueness requirements.
- Optional login creation or linking, session revocation, credential delivery, auto-lock and unlock policy.
- Leave and handover behavior, field validation, retention and audit requirements.

`AddStaffFoundation` was applied and verified in the isolated Development database; only the Staff Branch migration rollout remains open for this workstream. A guarded, one-time Development command provisions missing Employee series for existing tenants from their Student prefixes; this does not provision new tenants or add Employee settings. Update/delete APIs and employee backfill are not included. The existing employee-data source remains unknown.

## Student Identifier Operational Follow-up - 2026-12-13

- Completed: Student Transfer Foundation, Student Transfer API, and Student Allocation History API.
- Validated: successful transfer with unchanged StudentCode and correct allocation history; Release build passed with 0 warnings/errors. Earlier Student milestones passed 57/57 and 70/70 tests; the final combined focused package passed 91/91. These overlapping counts are not additive or a new full-suite result.
- Swagger validation: Student Transfer was reported successful by the user; Student Allocation History was explicitly confirmed successful during documentation reconciliation. Its Swagger check is complete on that confirmation, not inferred from automated tests.
- Resolved decisions: Student transfers are allowed; Branch/Room/Bed move atomically, StudentCode never changes, and existing BedAllocation records provide the current placement-history foundation. No StudentTransferHistory table is included.
- Development configuration-version migration was applied and verified during admission validation. Verify other environments separately before any approved rollout.
- Review case-only StudentCode duplicates and case-insensitive lookup performance before deciding whether a separately approved data or index change is needed.
- Future Backlog: Student transfer history beyond the existing allocation timeline and additional ownership/operational workflows. Current location references are not historical snapshots, and allocation records do not prove a transfer-only event ledger.

## Staff Branch Follow-up - 2026-12-14

- Resolved for isolated Development: `20261213163608_AddStaffBranchAssignment` was applied and verified. Other environment migration status remains unverified and requires separately approved rollout.
- Resolved: tenant-scoped Staff Create and Edit branch assignment and Staff filtering by branch. Staff assignment history and a dedicated transfer endpoint remain future work.
- Full local suite passed 360/360 after the workflow change; CI for the new change has not been verified. Earlier local full-suite and Development migration deferrals above are historical.
- Automatic Employee series provisioning for new tenants, employee backfill, and other previously documented Staff lifecycle work remain open.
## RBAC Administration Follow-up

- Migrate legacy role-gated business endpoints to explicit permission policies and design multi-role users separately; effective-permission views currently omit legacy role-based access.
- Replace the temporary zero-admin onboarding exception with a fully specified lifecycle. Bootstrap and administration invariants rely on coordinated application writers and tenant locks; privileged SQL, old application versions, and compromised runtime credentials can bypass them.
- Plan permission catalog provisioning for roles created after the foundation migration and separately approve any persistent migration or rollback procedure.

## Development Dummy Data and HostelCode Follow-up - 2026-12-16

- Resolved: the Development duplicate HostelCode (Hostels 1 and 2, `string`) no longer blocks the HostelCode unique-index migration. Dummy HostelId 1 was deleted after Raj's approval; see `PROJECT_STATUS.md`.
- Current Development database (`maa_chhatralaya_ef_development`) contains dummy/test data only and is not production business data. This does not apply to other databases.
- Open: backups taken before the deletion have not been restore-tested. (Update 2026-12-16: this set is still untested; the later set taken before the HostelId 2 delete passed a restore test. See 'Hostel → Branch Development Rollout Follow-up - 2026-12-16'.)
- Open: other target databases (legacy `maa_chhatralaya`, Windows PostgreSQL on port 5432, future environments) have not been scanned for duplicate HostelCodes before rollout.
- Open: the four Hostel → Branch migrations remain unapplied to Development and need separate approval. (Resolved 2026-12-16: applied to Development after approval; see 'Hostel → Branch Development Rollout Follow-up - 2026-12-16'.)

## Hostel → Branch Development Rollout Follow-up - 2026-12-16

Resolved for Development (`maa_chhatralaya_ef_development`, dummy/test data only):

- Duplicate HostelCode `string`: dummy HostelIds 1 and 2 were deleted; Hostel 3 (`MCMH001`) is the only hostel.
- Unapplied migrations: all four Hostel → Branch and HostelCode migrations are applied; migration history has 39 rows.
- No restore-tested backup: the backup set taken before the HostelId 2 delete passed a restore test into scratch databases.
- Unmapped Branch 1: mapped to Hostel 3 as its Main Branch.

Open:

1. Wing and Floor, the approved future hierarchy levels, are not implemented; neither Hostel creation nor the rollout covers them. (Update 2026-12-17: done. Implemented as optional levels (PR #4 `eafdf21`) and applied to Development (41/41 migrations); see `PROJECT_STATUS.md`, 'Wing/Floor Development Rollout and Lifecycle Validation - 2026-12-17'. Hostel creation still does not create Wings or Floors, by design, since they are optional.)
2. No API endpoint or runner calls Main Branch provisioning (`ProvisionMissingMainBranchAsync`); only integration tests call it.
3. Other databases (legacy `maa_chhatralaya`, Windows PostgreSQL on port 5432, future Staging and Production) have not been scanned for duplicate HostelCodes and do not have these migrations or the mapping.
4. The restore test used `--no-owner --no-privileges`; a disaster-recovery restore must re-apply ownership and grants, which has not been tested. The older before-HostelId-1 backup set and the before-mapping dump (checked only with `pg_restore -l`) were not restore-tested.
5. The rollout ran as the `postgres` owner role. Behaviour of the new columns, indexes and trigger under the runtime role `maa_chhatralaya_app`, including row-level security, was not exercised in Development.
6. Branch 1 keeps code `MAIN`, an approved legacy exception to `HOSTELCODE-MAIN`; code that assumes the generated format must allow it.
7. Only the final state of the stacked commits (`0ade724`) was build- and test-validated; the earlier commits were not built or tested one by one and may not build alone.
8. The `Docs/REFERENCE` → `Docs/WORKING` move is still uncommitted.
9. The merge of `feature/hostel-branch-foundation` into `main` is reported by Raj; the PR or merge commit is not yet recorded.
10. `branches.HostelId` stays nullable until every environment is mapped, and Hostel/Branch reactivation remains unimplemented.

## E1/D1 Fee Amount Follow-up - 2026-12-17

Resolved for Development: negative `StudentFeeAssignments.AssignedAmount` is blocked by the application and by a database CHECK (42/42 migrations). See `PROJECT_STATUS.md`.

Open:

1. The E1/D1 code, tests and migration are uncommitted, while the migration is already applied to Development.
2. Zero `AssignedAmount` is still accepted; the business rule is undecided.
3. Fee structure amounts: only the JSON create endpoint is validated. `PUT /api/FeeStructure/{id}` and the query-parameter `POST /api/FeeStructure/create` can accept negative values (from code reading, not runtime-tested).
4. `FeeTransactions.Amount` has no database CHECK; the positive-amount rule is application-only.
5. A direct SQL write of `'NaN'` would pass the new CHECK; the API cannot send it.
6. The Development backups are stored only on the machine that hosts the database.

## PR #7 Follow-up - 2026-12-17

Resolved: the E1/D1 code, tests and migration are committed and merged (PR #7, `68b0f28`); item 1 of 'E1/D1 Fee Amount Follow-up' is closed. The other items there remain open.

Open:

1. Attendance correction is pending: no API updates or deletes an attendance record, and the rule is not decided.
2. Migration ownership: the migrating account must own `StudentFeeAssignments`, `Hostels` and `Attendances`. This is unverified for any future environment.
3. The CI results of PR #7 are not verified.
4. The one-record-per-day rule is not reconciled with the `attendance_logs` event design in DDS and the API Specification.
