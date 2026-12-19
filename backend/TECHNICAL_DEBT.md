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

1. Attendance correction is pending: no API updates or deletes an attendance record, and the rule is not decided. (Update 2026-12-18: closed by PR #9.)
2. Migration ownership: the migrating account must own `StudentFeeAssignments`, `Hostels` and `Attendances`. This is unverified for any future environment.
3. The CI results of PR #7 are not verified.
4. The one-record-per-day rule is not reconciled with the `attendance_logs` event design in DDS and the API Specification.

## PR #9 and PR #10 Follow-up - 2026-12-18

Open:

1. Account recovery: if a tenant's only ADMIN loses access (for example, no usable email for password reset), a SUPER_ADMIN from another tenant cannot add a second ADMIN. Needs a business decision. The existing first-ADMIN path also has SUPER_ADMIN supply the password.
2. Possible deadlock between a sign-in and role change or deactivation, which still lock the tenant row `FOR UPDATE`. From code reading; not reproduced or tested for those paths.
3. No first ADMIN user in Development; Primary ADMIN designation is not validated at runtime.
4. Scoped Hostel/Branch RBAC is not implemented; delegated attendance correction stays disabled.
5. An ADMIN cannot create staff logins: `POST /api/User` is SUPER_ADMIN only.
6. The Designer files of `ProvisionBuiltInAdminRole` and `AddTenantPrimaryAdmin` do not contain the attendance correction model, because they were generated before the merge. The model snapshot is correct. Do not use `dotnet ef migrations remove` on them.
7. The backup taken before the two latest Development migrations was verified as readable; no restore drill was performed.
8. Migration ownership (`users`, `tenants`, `Attendances`, `system_roles`) is unverified for any future environment.
9. Staging and Production validation: neither environment exists.
10. Attendance correction is described differently in the API Specification (added 2026-12-18; documentation debt, unresolved). `Docs/MASTER/API_SPECIFICATION_v1.0.md` (`POST /api/v1/attendance-logs/{id}/correct`) describes a correction as a new row linked to the original through `correctsLogId`, with the original row never changed. The approved and implemented design (PR #9, `DECISIONS_LOG.md`, 'Attendance Correction') updates the `Attendances` row in place (presence and remarks; `Version` increases by 1), never changes its student, date or creation time, and keeps every change in the append-only `AttendanceCorrections` table and the audit log. The API Specification has not been updated. Resolving this is a documentation change; the implementation is not to be changed to match the specification. Related: item 4 of the PR #7 open list directly above (the `attendance_logs` event design).

## UserAccessScopes Review Follow-up - 2026-12-18

Source: final code review of the uncommitted `feature/user-access-scopes` diff (no critical issues; 907/907 tests passed). Decision: 'Hostel/Branch Scoped Access Rules' (2026-12-18), on the unpushed `docs/sync-main-20261218` branch.

State: the schema and management API are implemented and validated on disposable databases. **Scope enforcement is NOT implemented**, **staff correction delegation stays disabled**, and the migration is **NOT applied to Development**. The items below are open.

1. **Revocation clock skew.** `CK_UserAccessScopes_Revocation` requires the revoke time to be at or after the grant time, and both come from the application clock. On a second instance with a lagging clock, a very fast revoke would fail the check and return 500 rather than 409. Fix: use the later of now and the grant time, or map that error to 409. Unlikely on a single instance. (Resolved 2026-12-18; see 'UserAccessScopes Clock-Skew Resolution - 2026-12-18'.)
2. **Stale-token test coverage.** The service re-verifies the caller's current role, but no test for these endpoints uses a token whose admin was demoted or deactivated after issue. The code mirrors the tested attendance-correction gate. (HTTP coverage resolved 2026-12-18; see 'UserAccessScopes Stale-Token Resolution - 2026-12-18'. A unit-test gap for the defense-in-depth service checks remains.)
3. **Concurrency gaps.** An assign racing a concurrent primary-role change is not tested (the tenant lock is intended to serialize them). The Hostel or Branch active check takes no lock, so a concurrent deactivation can leave an active scope on an inactive target; readiness reports it as stale. (Resolved 2026-12-18; see 'UserAccessScopes Concurrency Resolution - 2026-12-18'.)
4. **TRUNCATE.** Not blocked on the history table, the same trade-off as `AttendanceCorrections`. The runtime role lacks the privilege (tested); the table owner and superusers can still truncate.
5. **Pagination.** The list endpoint is unpaged, and readiness compares users with scopes in memory. Acceptable at current scale; revisit with real data volumes.
6. **Housekeeping.** New `.cs` files have LF endings and the generated migrations CRLF; the index is LF and there is no `.gitattributes`, so git normalizes on commit. Create returns 200, matching the rest of the repository.
7. **Governance.** The approved decision and the PR #9 and #10 documentation exist only on the unpushed `docs/sync-main-20261218` branch, not on `main`. Merge it first, expect a trivial append-only conflict at the ends of these files, and record the commit and PR references afterwards.

Not yet built (future work, not defects): scope enforcement (endpoints must first move from role-name gates to permission policies), verified mappings before enforcement, Floor and Finance scope, stale-scope cleanup after a primary-role change, and the Development migration rollout.

## UserAccessScopes Clock-Skew Resolution - 2026-12-18

Resolved: item 1 of 'UserAccessScopes Review Follow-up - 2026-12-18' (revocation clock skew). `AccessScopeService.RevokeAsync` now stores the later of the current time and `GrantedAtUtc` as `RevokedAtUtc`, so a lagging clock can no longer violate `CK_UserAccessScopes_Revocation` or return 500. No migration or schema change. Validated on disposable databases: 3 new regression tests, 46/46 targeted tests, 910/910 full suite; the Development database is unchanged. A skewed revoke is recorded with the grant time rather than the true time, which the check permits. See `PROJECT_STATUS.md`, 'UserAccessScopes Clock-Skew Fix - 2026-12-18'.

Still open (unchanged): items 2 to 7 of the review follow-up (stale-token test coverage, concurrency gaps, TRUNCATE, pagination, housekeeping, governance of the unmerged documentation branch). Scope enforcement remains NOT implemented, staff correction delegation stays disabled, and the migration is NOT applied to Development.

## UserAccessScopes Stale-Token Resolution - 2026-12-18

Resolved: item 2 of 'UserAccessScopes Review Follow-up - 2026-12-18' for HTTP behaviour. Stale-token tests now cover a demoted owner, a token role that differs from the current database role (including a swap between ADMIN and SUPER_ADMIN), a deactivated owner (direct and through the API), and another tenant's owner. Every operation was refused and no scope row or audit entry changed. No production code defect was found; no migration or schema change. Validated on disposable databases: 54/54 targeted and 918/918 full suite; the Development database is unchanged. See `PROJECT_STATUS.md`, 'UserAccessScopes Stale-Token Validation - 2026-12-18'.

Still open:
- **Unit-test coverage gap (new, narrow):** the service's active-user check and built-in-owner-role check in `RequireOwnerAsync` are defense in depth that HTTP tests cannot reach. A demotion always changes the role id, which the token-role-match check already catches, and deactivation is refused earlier by session validation. Removing those two checks failed no test. A direct unit test of the service would cover them.
- Items 3 to 7 of the review follow-up (concurrency gaps, TRUNCATE, pagination, housekeeping, governance of the unmerged documentation branch). The clock-skew item was resolved separately.

Scope enforcement remains NOT implemented, staff correction delegation stays disabled, and the migration is NOT applied to Development.

## UserAccessScopes Concurrency Resolution - 2026-12-18

Resolved: item 3 of 'UserAccessScopes Review Follow-up - 2026-12-18' (concurrency gaps). Both halves are now covered by deterministic tests on disposable databases.
- Assign racing a role change or user deactivation: assignment takes the tenant lock the role-change and deactivation paths use, so it waits and then refuses (409 for a changed or deactivated target, 403 for a demoted or deactivated actor). This was validated, not changed.
- Assign racing Hostel or Branch deactivation: this was a real defect. The active check took no lock, so a deactivation could commit before the insert and leave an active scope on an inactive Hostel or Branch. Fixed in `AccessScopeService.AssignAsync` by taking the existing row lock (`GetByIdForUpdateAsync`) on the Hostel or Branch. No migration or schema change.

The earlier statement in item 3 that this self-reports as stale in readiness still holds for a deactivation that happens after assignment; it is no longer possible for the check and insert to straddle a deactivation. Validated: 9 new tests, 297/297 targeted, 927/927 full suite, Development database unchanged. See `PROJECT_STATUS.md`, 'UserAccessScopes Concurrency Validation - 2026-12-18'.

Still open:
- Unit-test gap for the service's active-user and built-in-owner-role checks in `RequireOwnerAsync` (the active check is reachable in a race, as shown above; the owner-role-code check is still not reachable over HTTP).
- Items 4 to 7 of the review follow-up (TRUNCATE, pagination, housekeeping, governance of the unmerged documentation branch). Items 1 to 3 are resolved.

Scope enforcement remains NOT implemented, staff correction delegation stays disabled, and the migration is NOT applied to Development.

## UserAccessScopes Owner-Role Guard Resolution - 2026-12-18

Resolved: the open unit-test coverage gap for the service's active-user and built-in-owner-role checks in `RequireOwnerAsync` (listed under 'Still open' in 'UserAccessScopes Stale-Token Resolution - 2026-12-18' and 'UserAccessScopes Concurrency Resolution - 2026-12-18'). Both checks are now tested directly on the real service against a real database, and seven deliberate breakages of the guard each fail at least one test. No production code defect was found; no migration or schema change. Validated: 12 new test cases, 75/75 targeted, 939/939 full suite; the Development database is unchanged. See `PROJECT_STATUS.md`, 'UserAccessScopes Owner-Role Guard Validation - 2026-12-18'.

Still open: items 4 to 7 of 'UserAccessScopes Review Follow-up - 2026-12-18' (TRUNCATE, pagination, housekeeping, governance of the unmerged documentation branch). Items 1 to 3 and the unit-test gap are resolved.

Scope enforcement remains NOT implemented, staff correction delegation stays disabled, and the migration is NOT applied to Development.

## staff.view Migration Follow-up - 2026-12-18

Raised while migrating `GET /api/staff` to the `staff.view` permission. This extends, and does not replace, the "UserAccessScopes Review Follow-up - 2026-12-18" list. Items 1 to 3 and the unit-test gap there stay resolved; items 4 to 7 there are still open and are unchanged. Result: 966/966 tests, Release build clean, EF model consistent, Development unchanged.

8. **Split gate on the Staff controller (open, by design).** Only the list is permission-gated. `POST /api/staff`, `PUT /api/staff/{id}` and `PATCH /api/staff/{id}/deactivate` keep role names. Migrating them needs separate approval and its own permissions.
9. **`staff.view` cannot be delegated (open, by design).** It is owner-only until Hostel/Branch scope enforcement exists, because a delegated holder would see every branch's staff. When enforcement is approved, the restriction in `PermissionCodes.OwnerOnlyPermissions` and the RBAC refusal must be lifted deliberately and the list scoped, with new tests. Enforcement is not implemented.
10. **A stray `staff.view` row may be hard to revoke (open, minor, found by code reading, not tested).** `SetRolePermissionAsync` requires the actor to hold the permission through a stored row, even to revoke. A built-in owner created without grant rows could not revoke a stray row on a custom role. Rows can only appear through privileged SQL, and they are inert. Fix idea: skip the authority check when revoking.
11. **Down removes all `staff.view` rows (open, accepted).** It also removes rows added after Up. Harmless to access, since rows never confer the permission, but unrecoverable. See `DEPLOYMENT_GUIDE.md`.
12. **Pinned tests edited.** Counts and filters in six existing tests were updated for the new permission (see `PROJECT_STATUS.md`). Each future permission or migration that touches grants will need the same care. A shared constant for the expected permission count would reduce this churn.
13. **Fresh-database grant count differs (informational).** A newly provisioned database now has 14 ADMIN grants, while attendance permissions still have none and rely on the built-in rule. Two patterns for the same idea exist side by side.
14. **Governance (open).** The decisions this work follows are recorded in `DECISIONS_LOG.md`, which this task did not modify. The approval to migrate `GET /api/staff` is recorded in the task history, not yet in the decision log.

Status: the migration `20261218080407_AddStaffViewPermission` is **NOT applied to Development**; two migrations are pending there (`AddUserAccessScopes`, `AddStaffViewPermission`). Scope enforcement remains NOT implemented and staff attendance-correction delegation stays disabled.

## Student Access Follow-up - 2026-12-19

1. **Raw student entity endpoints (open).** `GET /api/Student`, `/{id}` and `by-code` return the whole entity, including `TenantId` and mobile, email and address, to SUPER_ADMIN, ADMIN, WARDEN and ACCOUNTANT. The legacy list is unpaged. Replace with permission-gated slim DTOs and an audited contact read.
2. **No foreign or check constraints (open).** `Students`, `BedAllocations` and `Beds` have primary keys and the two active-allocation unique indexes only. Legacy rows may be inconsistent in databases other than the small Development one; run read-only diagnostics before any rollout and never repair automatically.
3. **Placement can drift (open).** `Allocate` does not verify or update `Student.BedId`; the legacy create accepts an occupied bed (a test asserts it); transfer refuses a mismatch.
4. **Attendance eligibility ignores allocation (open).** Eligible is `IsActive` plus branch, so a future registered-but-unplaced student must be excluded explicitly.
5. **Update has no validator (open).** `UpdateStudentRequest` is unvalidated and the columns are unbounded `text`.
6. **`student.view` and SUPER_ADMIN (open decision).** It is granted to SUPER_ADMIN in the unapplied migration; Raj's platform-only direction may require removing it.
7. **Frontend client (open).** `apiClient` exposes `get` and `post` only; PUT and PATCH are needed for edit screens.

## Student Access Follow-up - Status Update 2026-12-19

Item 6 of 'Student Access Follow-up - 2026-12-19' (`student.view` and SUPER_ADMIN) is now framed by the approved direction that SUPER_ADMIN is platform-team-only and that legacy access is not removed abruptly: new student permissions are not granted to SUPER_ADMIN; whether to correct the unapplied migration is pending Raj's go-ahead. Items 1 to 5 and 7 are unchanged and open. Approved principles and pending design are in `DECISIONS_LOG.md`, 'Student Management Permissions: Approved Principles and Pending Design'.

## SUPER_ADMIN Role Assignment Exception - 2026-12-19

Source: `DECISIONS_LOG.md`, 'SUPER_ADMIN Role Assignment Without Customer-Data Permissions (Option A)'. Branch `fix/student-view-no-super-admin`; the change is not committed, pushed or merged.

Resolves item 6 of 'Student Access Follow-up - 2026-12-19' (`student.view` and SUPER_ADMIN) in code only: the unapplied migration no longer grants `student.view` to SUPER_ADMIN, and a narrow exception in `RbacAdministrationService.ValidateAssignableRoleAsync` keeps SUPER_ADMIN able to bootstrap the first ADMIN and assign shared built-in roles. Validation: 322/322 targeted tests, Release build 0 warnings and 0 errors, no pending EF model changes. The full suite was not run.

Open:

1. **Excluded list needs review for every new customer-data permission.** `PermissionCodes.PlatformExcludedCustomerDataPermissions` holds only `student.view`. A future permission that SUPER_ADMIN must not hold (for example `student.detail`, `student.contact.view`, `student.create`, `student.admit`) must be added deliberately and approved; otherwise SUPER_ADMIN cannot assign the roles that hold it. Nothing detects a missed addition other than the role-assignment tests.
2. **Migration not applied to Development.** `20261218180329_AddStudentViewPermission` (now corrected) is NOT applied; it needs Raj's approval, a fresh backup and a disposable-copy dry run first.
3. **Not in CI and no full-suite run.** Only targeted classes were run locally; CI has not run this change.
4. **Exception scope is a code list.** The assignable roles are the fixed set ADMIN, WARDEN, ACCOUNTANT and STUDENT; a new shared built-in role needs an explicit decision on whether it joins the list.
5. **No direct test of Primary ADMIN role change under the exception.** The protection is covered by the existing Primary ADMIN tests, which passed.
6. **ACCOUNTANT still reads contact data through the legacy endpoints** (unchanged, tracked in the Student Access follow-ups).
