# Maa Chhatralaya ERP - Architecture

## Overview

Maa Chhatralaya ERP is a multi-tenant Hostel Management System built using:

- ASP.NET Core Web API (.NET 10)
- Entity Framework Core
- PostgreSQL
- JWT Authentication
- Role Based Access Control (RBAC)
- Clean Architecture

---

# Solution Structure

backend/

├── MaaChhatralaya.API
├── MaaChhatralaya.Application
├── MaaChhatralaya.Domain
├── MaaChhatralaya.Persistence
├── MaaChhatralaya.Infrastructure
├── PROJECT_STATUS.md
└── ARCHITECTURE.md

---

# Clean Architecture

## API Layer

Responsibilities:

- Controllers
- Authentication
- Authorization
- API Responses
- Middleware

Examples:

- AuthController
- StudentController
- AttendanceController
- DashboardController

---

## Application Layer

Responsibilities:

- Services
- DTOs
- Validators
- Business Rules

Examples:

- StudentService
- AttendanceService
- DashboardService
- ReportService

---

## Domain Layer

Responsibilities:

- Entities
- Repository Interfaces
- Core Domain Logic

Examples:

- Student
- Room
- Complaint
- Notification

---

## Persistence Layer

Responsibilities:

- DbContext
- Repository Implementations
- EF Core Configurations
- Migrations

Examples:

- HostelDbContext
- StudentRepository
- DashboardRepository

---

## Infrastructure Layer

Responsibilities:

- JWT Services
- Current User Context
- External Integrations

Examples:

- JwtTokenService
- CurrentUserService

---

# Database Architecture

## Core Tables

- tenants
- system_roles
- users
- branches
- staff

Staff and User are separate entities. Staff creation uses the existing Employee NumberSeries and business identifier generator in one tenant transaction; EmployeeCode format is `{TenantPrefix}-EMP-{Sequence}`, maximum length 44. Tenant-scoped `POST /api/staff` and `GET /api/staff` are restricted to `SUPER_ADMIN` and `ADMIN`. The guarded Development provisioning operation creates only missing Employee series using existing Student prefixes and preserves existing counters.

One Staff has at most one current Branch through nullable BranchId and a restrictive composite `(TenantId, BranchId)` relationship. Existing Staff remain valid and unassigned; supplied branches must exist in the same tenant. Future transfers may change the Branch but never EmployeeCode. Staff Branch Foundation is implemented and tested; `AddStaffBranchAssignment` was applied to the isolated Development database on 14-Dec-2026; other environments require separate approval. `AddStaffFoundation` was applied to the isolated Development database.

**14-Dec-2026 update:** `AddStaffBranchAssignment` was applied and verified in the isolated Development database; earlier persistent-rollout statements are historical. Other environments remain unverified. Staff Create accepts an optional BranchId, and `PUT /api/staff/{id}` changes FullName and optional BranchId, preserving EmployeeCode, TenantId, and CreatedAt. Null or omitted BranchId clears the assignment. Both operations validate tenant ownership; a composite database foreign key also protects ownership. `GET /api/staff?branchId={id}` filters by authenticated tenant and branch; response branch ID, code, and name come from tenant-scoped records. All three endpoints allow ADMIN and SUPER_ADMIN. This is a current assignment update, not an assignment-history or dedicated transfer API. No new schema changes were added for the workflow.

**Staff deactivation:** IsActive defaults to true for existing and new Staff. `PATCH /api/staff/{id}/deactivate` is tenant-scoped, limited to ADMIN and SUPER_ADMIN, and idempotent. The status update and its first audit entry commit together. Deactivation retains the current branch and EmployeeCode; no records are deleted. Staff listing includes all statuses by default and supports `isActive=true` or `isActive=false`, combined with the branch filter. An inactive Staff member may retain or clear the current branch but cannot receive a different non-null branch; the repository applies the restriction in the update statement to handle concurrent deactivation. This preserves current records, not a separate assignment-history ledger. `AddStaffDeactivation` was applied and verified in the isolated Development database on 14-Dec-2026; other environments require separately approved rollout.

---

## Hostel Management

- Hostels
- Branches
- Rooms
- Beds

Approved target hierarchy:

- Tenant
  - Hostel
    - Branch
      - Wing (Future)
        - Floor (Future)
          - Room
            - Bed

This hierarchy is approved but not implemented; Wing and Floor remain future levels. (Update 2026-12-16: Wing and Floor are implemented locally as optional levels and not yet pushed or applied to any persistent database; see 'Wing and Floor Structure (as of 2026-12-16)' below.)

## Student Management

- Students
- BedAllocations

Relationships:

Student
↓
BedAllocation
↓
Bed

Student transfers use a dedicated application service and the existing tenant UnitOfWork. The service locks Student, both Beds in ascending BedId order, and the source allocation, then changes current Branch/Room/Bed references, allocations, occupancy, and audit records atomically. StudentCode and tenant identity remain unchanged. Checkout and allocation are not called as separate transactions. `POST /api/students/{id}/transfer` is a thin authenticated endpoint over this service; old/new placement is captured within the transaction and returned only after commit. No new history table is introduced.

Student Transfer Foundation and API are completed and validated. Same-branch and cross-branch transfers are allowed; StudentCode never changes and Branch/Room/Bed must move together. Existing BedAllocation records are the current placement-history foundation. `GET /api/students/{id}/allocation-history` is a read-only, tenant-scoped endpoint for `SUPER_ADMIN` and `ADMIN`, returning active/released records ordered by AllocatedDate and AllocationId. Tenant-scoped left joins retain allocations with unavailable location references as nullable details. Display details are current references, not historical snapshots; no StudentTransferHistory table exists at this stage.

Validated evidence for 13-Dec-2026 work: successful Student transfer, unchanged StudentCode, and correct allocation history; Release build with 0 warnings/errors; 91/91 combined focused tests, following overlapping 70/70 and 57/57 milestones. Staff Create/Read, Student Transfer, and Student Allocation History Swagger validation is user-reported and was not independently rerun during documentation updates.

Deferred: Staff Branch migration rollout and full-suite/CI package validation. Future Backlog: Staff transfer API/history, Student transfer history beyond allocation records, and additional ownership/operational workflows.

---

## Finance

- FeeStructures
- FeeTransactions

Relationships:

Student
↓
FeeTransaction

### Payment Allocation Foundation

New fee payments carry AllocationVersion 1 and allocate to Payable assignments by EffectiveFrom and assignment ID, regardless of IsActive. Each PaymentAllocation records the assignment, payment and allocated amount; fee assignments are not modified by allocation. The tenant-scoped Student row lock serializes competing payments, and the payment, allocations and collection audit commit together. Amounts exceeding eligible assignments remain unallocated.

The additive migration marks existing assignments Unknown and leaves historical payments without an allocation version or allocation records. New assignments default to Payable. Unknown, Waived, WrittenOff and Cancelled assignments are not allocated; no reconciliation or status-management API is included.

### Unified Balance Calculation

The ledger, outstanding dashboard and defaulter report share a tenant-scoped calculation: for each Payable assignment, assigned amount minus its allocations, independent of IsActive. Over-allocation and inconsistent tenant/student allocation links produce a business-rule error. The dashboard counts distinct students with a positive allocation-based balance; the report contains one row per such student.

UnknownLegacyAmount is the gross assigned amount of Unknown assignments, with UnknownAssignmentCount also exposed. UnallocatedCredit is the remaining unallocated portion of version-1 payments; LegacyPaymentAmount is reported separately and is never inferred as usable credit. These amounts are not subtracted from the outstanding balance. Gross payment totals remain available as PaidAmount or TotalCollectedAmount; AllocatedAmount is limited to Payable assignments, and dashboard RecoveryPercentage is allocated amount divided by Payable assigned amount. The allocation-only balance is not verified total debt when historical amounts require reconciliation. Unknown-only students are not included in defaulter rows.

### Branch Financial Ownership Foundation

New fee assignments require an explicit active same-tenant BranchId, which need not match the Student's placement branch. Assignment, original AssignmentOwnership and the Fee/Assign audit entry commit together under the tenant-scoped Student row lock. Tenant-aware foreign keys and a unique assignment ownership index enforce one same-tenant original owner. The runtime role may select and insert ownership records but cannot update or delete them.

Existing assignments receive no ownership records and remain unattributed; no historical ownership is inferred. At foundation delivery, ownership transfer, approval and eligibility checks were deferred; the separate workflow below now implements them. Historical payment ownership attribution remains out of scope.

### Transfer Balance Workflow Foundation

`GET /api/students/{studentId}/balance-transfers/preview` takes sourceBranchId and destinationBranchId and returns assignment-level outstanding amounts, current owners, eligibility, separate legacy/credit indicators and a snapshot token. `POST /api/students/{studentId}/balance-transfers` takes those branch IDs, the snapshot token and an idempotency key. Both require the database-backed `finance.balance-transfer` permission; the service rechecks it inside the transaction. Existing global system ADMIN and SUPER_ADMIN roles receive the permission during migration, and tenant-scoped role grants support future delegation. No permission-management API is included. An in-flight request may complete if a grant is revoked after its final check.

Execution locks the tenant-scoped Student, recomputes the preview, and rejects stale snapshots, zero outstanding, mixed owners, any unattributed Payable outstanding or an inactive destination. A tenant/key advisory lock and unique key make identical retries by the same actor idempotent and reject conflicting uses. Transfer header, per-assignment lines and Finance/BalanceTransfer audit commit together. Original ownership plus ordered transfer lines determines the current owner; the original assignment, payment allocations, Student placement and allocation-based outstanding remain unchanged.

The shared Student lock coordinates with current payment, assignment and placement writers, but older versions and direct writers can bypass it. Tenant filters and service validation protect transfer reads and writes; these tables do not add PostgreSQL row-level security. Historical payment ownership is not implemented.

### Financial Reporting Integrity

`GET /api/Report/branch-outstanding` reports a current snapshot of Payable outstanding by current financial owner, not Student placement or original ownership. It uses the shared balance engine and replays the transfer ledger; each assignment appears once. Tenant outstanding equals the sum of branch amounts plus unattributed Payable outstanding. Unknown assignment amounts/counts, historical payment amounts and version-1 unallocated credit are disclosed separately at tenant level and are never attributed to a branch or subtracted from outstanding.

The report uses a repeatable-read transaction so balances and ownership are from one database snapshot. Inconsistent ownership history is rejected. Transfers are ownership changes, not additional fee assignments or collections; their recorded amounts must not be added to outstanding. A transfer-history reporting API remains deferred; a future one should display the recorded actor, approval time, source, destination and assignment lines separately from current balances.

The ledger, financial dashboard endpoints, fee collection and defaulter reports, and branch snapshot require `finance.reporting.read`. Existing global ADMIN and SUPER_ADMIN system roles are seeded; tenant-scoped grants support delegation. ACCOUNTANT loses default ledger access until explicitly granted this permission. ADMIN gains access to the dashboard summary, including its nonfinancial metrics. Other Report endpoints retain their previous SUPER_ADMIN restriction. The summary and collection report retain gross payment totals and now separately disclose legacy payments, unallocated credit and Unknown assignments. Unknown-only students remain outside defaulter rows.

---

## Operations

### Attendance

Table:

- Attendances

### Visitor

Table:

- Visitors

### Complaint

Table:

- Complaints

### Inventory

Table:

- InventoryItems

### Notifications

Table:

- Notifications

### Audit

Table:

- AuditLogs

---

# Security Architecture

## Authentication

JWT access token with rotating refresh tokens.

Flow:

Login
↓
Issue 15-minute JWT and 7-day refresh token
↓
Rotate refresh token on every refresh request
↓
Revoke token family if a revoked token is reused

Refresh tokens are cryptographically random, stored only as SHA-256 hashes, and limited to a 30-day absolute family lifetime. Refresh requests load the user and role from the database and bind the session to that user's tenant.

Endpoints:

- `POST /api/Auth/login`
- `POST /api/Auth/refresh`
- `POST /api/Auth/logout`
- `POST /api/Auth/logout-all` (authenticated)
- `POST /api/Auth/forgot-password`
- `POST /api/Auth/reset-password`
- `POST /api/Auth/change-password` (authenticated)

Password-reset tokens are URL-safe, cryptographically random, stored only as SHA-256 hashes, expire after 30 minutes, and are consumed once. Issuing a new reset token invalidates prior outstanding tokens for that user and tenant. A successful reset updates the password, clears account lockout state, marks reset tokens used, and revokes refresh sessions in one database transaction.

Password creation, reset, and change enforce 8–128 characters with uppercase, lowercase, numeric, and special characters. New passwords use BCrypt enhanced SHA-384 input handling; existing standard BCrypt hashes remain verifiable.

Postmark sends password reset email when configured. Development defaults to a logging provider that does not send email or log reset links, tokens, or recipients. Production requires Postmark configuration at startup. Provider failures produce a sanitized error log while forgot-password responses remain generic. Password changes and resets revoke refresh sessions; subsequent requests with revoked session-bound access JWTs are rejected.

---

## Authorization

Roles:

- SUPER_ADMIN
- ADMIN
- WARDEN
- ACCOUNTANT
- STUDENT

Policy:

[Authorize]

or

[Authorize(Roles="SUPER_ADMIN")]

Update 2026-12-16: permission policies (`[Authorize(Policy = PermissionCodes.X)]`) are also in use, including for all Wing, Floor and room-floor assignment endpoints; see 'Permission-First Authorization Direction' and 'Wing and Floor Structure (as of 2026-12-16)' below.

---

# Repository Pattern

Controller
↓
Service
↓
Repository Interface
↓
Repository
↓
DbContext
↓
PostgreSQL

---

# Reporting Architecture

## Student Report

Source:

- Students
- Branches
- Rooms
- Beds

Endpoint:

GET /api/Report/students

---

## Occupancy Report

Source:

- Beds

Endpoint:

GET /api/Report/occupancy

Metrics:

- Total Beds
- Occupied Beds
- Vacant Beds
- Occupancy %

---

## Fee Collection Report

Source:

- FeeTransactions

Endpoint:

GET /api/Report/fees

Metrics:

- Total Collection
- Transaction Count
- Average Collection

---

## Complaint Summary Report

Source:

- Complaints

Endpoint:

GET /api/Report/complaints

Metrics:

- Total Complaints
- Open Complaints
- Resolved Complaints

---

# Dashboard Architecture

DashboardController
↓
DashboardService
↓
IDashboardRepository
↓
DashboardRepository
↓
HostelDbContext

Current KPIs:

- Total Students
- Total Beds
- Occupied Beds
- Vacant Beds
- Open Complaints
- Visitors Inside Campus
- Total Collection

Endpoint:

GET /api/Dashboard/summary

---

# EF Core Migration Strategy

Workflow:

1. Create Entity
2. Add DbSet
3. Add Repository
4. Create Migration
5. Update Database

Commands:

dotnet ef migrations add MigrationName

dotnet ef database update

---

# Applied Migrations

- InitialCreate
- AddRooms
- AddBeds
- AddStudents
- AddBedAllocation
- AddFeeTransactions
- AddFeeStructure
- AddHostelModule
- AddComplaintModule
- AddRemainingModules
- AddOperationalModules

---

# Current Business Modules

✅ Authentication

✅ Role Management

✅ User Management

✅ Branch Management

✅ Hostel Management

✅ Room Management

✅ Bed Management

✅ Student Management

✅ Bed Allocation

✅ Fee Structure

✅ Fee Transactions

✅ Attendance

✅ Visitor

✅ Complaint

✅ Inventory

✅ Notification

✅ Audit Log

✅ Reports

✅ Dashboard

---

# Product Maturity Roadmap

This roadmap defines the strategic evolution of Maa Chhatralaya ERP from a hostel ERP into a secure enterprise-grade SaaS platform.

---

## Phase 1 - Core SaaS Foundation

Status:

✅ Almost Complete

Completed:

- Multi Tenancy
- Authentication
- RBAC
- Operational Modules
- Reporting Layer
- Dashboard Foundation

---

## Phase 2 - Enterprise Features

Status:

🔄 Planned

Features:

- Audit Trail Automation
- Global Exception Strategy
- Caching
- Background Jobs
- File Uploads

Objective:

Enterprise-grade backend foundation.

---

## Phase 3 - SaaS Platform

Status:

⏳ Future

Features:

- SaaS Subscription Model
- Tenant Isolation Hardening
- Billing
- Licensing
- Usage Tracking

Objective:

Commercial SaaS readiness.

---

## Phase 4 - DevOps & Quality

Status:

⏳ Future

Features:

- Development Environment
- Staging Environment
- Production Environment
- CI/CD
- Automated Testing

Objective:

Production-grade delivery pipeline.

---

## Phase 5 - Frontend Platform

Status:

⏳ Future

Features:

- React Frontend
- Admin Portal
- Warden Portal
- Student Portal

Objective:

Modern web experience.

---

## Phase 6 - Platform Expansion

Status:

⏳ Future

Features:

- Mobile App
- Analytics
- Monitoring
- Observability
- Advanced Notifications

Objective:

Enterprise software maturity.

# Future Roadmap

## Phase 2

- Dashboard Widgets
- Analytics
- Graphs
- Monthly Reports

## Phase 3

- React Frontend
- Admin Portal
- Student Portal

## Phase 4

- SMS Integration
- Email Integration
- Push Notifications

## Phase 5

- Mobile App

## Cross Cutting Concerns

### Audit Trail
- Student actions
- Fee assignment actions
- Recovery actions

### Global Exception Handling
- NotFoundException
- BusinessRuleException
- ErrorCode support
- TraceId support

### Structured Logging
- Request logging middleware (runs outside exception handling, so failed requests are logged with their final status)
- Response time logging
- TraceId logging
- HTTP status logging
- Monitoring events use stable `EventId` names defined in `Application/Common/MonitoringEvents.cs` (requests, unhandled exceptions, failed logins, lockouts, rate-limit rejections, database readiness, email acceptance and failure, worker runs, startup). Alert rules depend on these names; see DEPLOYMENT_GUIDE.md.
- JSON console output outside Development and Testing for log shipping. Security events never include usernames, passwords, email addresses, or tokens.

### Background Reminder Workers

The fee-due and promise-to-pay reminder workers run as hosted services. Each run is logged at start and completion or failure with duration and processed count. Ordinary execution failures are contained within the run so they do not stop the API host; cancellation exceptions propagate for normal shutdown.

Fee-due reminder selection is a system operation that reads all tenant-scoped assignments eligible as of the run date. Notifications retain the assignment's TenantId and recipient user ID. This operation intentionally differs from request-driven tenant-scoped repository methods; it must not be reused to expose data through a controller.

### Tenant Isolation Hardening - Phase 1

Hostel list and lookup operations use the authenticated user's tenant ID. Hostel updates and deactivation also apply the tenant predicate at the repository write boundary. A foreign hostel is returned as not found. SUPER_ADMIN hostel creation continues to accept the target tenant ID.

Student creation checks branch, room, and bed ownership through existing tenant-scoped repository lookups before insertion. Room creation similarly checks branch ownership. Foreign and nonexistent references produce the same not-found response. These application-level checks do not enforce branch-room-bed hierarchy consistency or provide database-level tenant constraints.

Bed creation also checks room ownership; foreign and nonexistent rooms receive the same not-found response. Integration coverage includes tenant-scoped hostel reads and writes, preserved SUPER_ADMIN creation, and student, room, and bed ownership validation. Hostel role-policy review, existing inconsistent records, and broader tenant-isolation review remain open.

### Authorization Boundaries

Fee assignment, fee collection, and fee structure endpoints allow SUPER_ADMIN, ADMIN, and ACCOUNTANT. Recovery case writes allow those roles; recovery case reads also allow WARDEN. The finance ledger, dashboard and financial reports require `finance.reporting.read`; other Report endpoints remain SUPER_ADMIN-only.

Student creation and updates allow SUPER_ADMIN, ADMIN, and WARDEN; reads additionally allow ACCOUNTANT; deactivation allows SUPER_ADMIN and ADMIN. STUDENT self-service is not implemented.

Bed and room reads allow SUPER_ADMIN, ADMIN, WARDEN, and ACCOUNTANT; writes allow SUPER_ADMIN and ADMIN. Attendance, visitor, and complaint endpoints allow SUPER_ADMIN, ADMIN, and WARDEN. Inventory reads allow those roles plus ACCOUNTANT, while creation excludes ACCOUNTANT. User lookup by ID allows SUPER_ADMIN and ADMIN within their tenant, or the user themself.

Notification creation allows SUPER_ADMIN, ADMIN, and WARDEN; authenticated users can list and mark their own notifications as read. The notification repository requires an active recipient belonging to the notification's tenant, including for reminder workers. Complaint, visitor, and fee-payment notifications select the active same-tenant ADMIN with the lowest user ID; if none exists, they use the authenticated actor. Explicit recipients are preserved and validated. SUPER_ADMIN is not an ADMIN candidate, but may be the fallback actor. This application check is not a database constraint; existing inconsistent worker recipients are rejected.

### Bed Allocation Concurrency - Phase 1

Allocation and checkout use the existing unit of work with tenant-scoped PostgreSQL row locks in student, bed, then existing-allocation order. Occupancy, allocation, and audit writes share the transaction. Existing active allocations are checked before allocating, and checkout rejects a bed with multiple active allocations. Bed update and deactivation write only their intended fields rather than restoring stale occupancy.

New bed allocations also require the tenant-scoped, locked Student to be active. Student deactivation locks the same tenant-scoped Student row and rejects an active allocation with "Student must be checked out before deactivation." Checkout remains a separate operation; deactivation does not release allocations or change bed occupancy. The status update and deactivation audit commit together. Profile edits update only profile fields so a concurrent edit cannot restore stale Student status or placement.

`PATCH /api/Student/{id}/reactivate` is restricted to ADMIN and SUPER_ADMIN and locks the same tenant-scoped Student row. It changes only IsActive, preserving StudentCode, BranchId, RoomId, BedId, allocations and occupancy. The status change and Reactivate audit entry commit together; an already active Student succeeds without another audit entry. Reactivation neither allocates a bed nor transfers the Student. Missing and foreign Students return 404.

These are application-coordinated locks, not database uniqueness constraints. Older instances or direct writers can bypass the protocol. Existing inconsistent records are not repaired; a later phase must assess historical data and database-level protection.

## Planned Security Enhancements

- JWT Secret Management
- Rate-limiting deployment review for shared IPs and multiple API instances
- Account Lockout
- Security Headers
- Production Security Review

---

# Security Settings Module

Authenticated users can view their security profile, change their password, list active sessions, revoke one session, or revoke all sessions except the current one through `/api/security`.

Each login creates a `UserSession` associated with the current refresh token. Refresh-token rotation advances the session's current token and updates its last-seen timestamp. JWTs issued at login and refresh contain the session ID; authenticated JWTs without a positive session ID, or without an active matching user and tenant session and refresh token, are rejected. Session-less legacy JWTs are no longer accepted.

Role changes lock the user row and atomically update the role and revoke active sessions and refresh tokens for that user and tenant. Same-role assignments are no-ops. Login issuance compares the authenticated role with the locked database role before creating a session; refresh and role changes coordinate through the user lock. Requests already past session validation can still complete.

Session reads and mutations are scoped to the authenticated user and tenant. Device name and user-agent values originate from the request's `User-Agent` header; IP address uses the direct connection address and does not trust forwarded headers unless proxy configuration explicitly establishes that trust.

The security settings service reuses `IUserService`, the refresh-token repository, and `AuditLogService`. Successful actions create `PasswordChanged`, `SessionRevoked`, or `AllSessionsRevoked` audit entries. Password hashes and raw refresh tokens are not returned by the security APIs.

The generated `AddUserSessions` migration also adds `LastPasswordChangeUtc` and backfills existing users from `CreatedAt`. It creates session records for eligible active refresh-token families; apply it through the controlled deployment process before deploying code that validates session claims.

## Reverse Proxy and HTTP Security

The API processes `X-Forwarded-For` and `X-Forwarded-Proto` before request logging, HTTPS redirection, and rate limiting. Forwarded values are trusted only when each proxy hop matches an explicitly configured `ReverseProxy:KnownProxies` IP or `ReverseProxy:KnownNetworks` CIDR. Both allowlists default to empty; with no configured entries, forwarded headers are disabled. `ReverseProxy:ForwardLimit` defaults to one hop and can be increased for a fully allowlisted proxy chain.

Requests carrying forwarded headers from an untrusted peer, or malformed forwarded values, produce structured warning logs without recording the header values. Rate-limit partitions use the resolved client IP after trusted forwarded-header processing.

Outside Development, the API enables HSTS for one year without `includeSubDomains` or preload. HTTPS redirection remains enabled. Responses include `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`, and a configurable Content Security Policy. The current CSP permits inline scripts and styles so the bundled Swagger UI continues to work; plan a nonce-based policy before removing those allowances.

## Authentication Rate Limiting

The API uses in-memory fixed-window policies partitioned by resolved client IP.
Login defaults to 5 requests per 60 seconds, refresh to 10 per 60 seconds, and
forgot-password and reset-password share a 5-per-60-second policy. Limits are
configurable under `RateLimiting`.

Rejected requests return HTTP 429 with `RATE_LIMIT_EXCEEDED`, a `TraceId`, and a
`Retry-After` header. Policies are per API instance, not distributed, and
clients sharing an IP share the corresponding limit.

## Subscription Foundation and Rollout

The subscription foundation provides Starter, Professional, and custom-priced Enterprise plan records, a tenant subscription state, audited SUPER_ADMIN plan/status management, and live tenant-scoped usage counts for active users, students, branches, hostels, and active beds.

The initial subscription migration backfills every pre-existing tenant as `Unassigned` with no plan. These tenants continue normal operation without quota enforcement or feature restrictions until a SUPER_ADMIN explicitly assigns a plan. The API does not automatically grant existing tenants Starter, Professional, or Enterprise entitlements.

New tenants receive a 30-day Starter Trial. Trial tenants retain normal resource creation during the trial; quota enforcement begins after a SUPER_ADMIN activates or assigns a plan. SUPER_ADMIN can review a tenant's subscription, limits, and current usage before assignment. Expired, suspended, and cancelled subscriptions do not block login or reads, but resource creation is disabled until an authorized status change.

The `AddSubscriptionFoundation` migration is generated only and must be applied through controlled deployment. It has not been applied to any persistent database. Subscription plans define quota limits; payment processing and billing integrations are not included.

Configure actual ingress proxy IPs/CIDRs per environment. This applies to Nginx, Traefik, Azure App Service, and IIS reverse-proxy deployments; do not use broad or unverified ranges.

## SaaS Subscription Architecture

Entities:

- SubscriptionPlan
- TenantSubscription
- SubscriptionUsage

Tenant Lifecycle:

UNASSIGNED
        ↓
Starter Trial
        ↓
Active
        ↓
Expired/Suspended/Cancelled

Rules:

- Existing tenants migrate to UNASSIGNED.
- UNASSIGNED tenants are unrestricted.
- Trial tenants receive Starter limits.
- SUPER_ADMIN controls plan assignment.
- Quota enforcement starts after plan activation.

## Operational Hardening Baseline - 2026-12-10

### Authorization and Tenant Isolation

The Authorization Chapter is closed for the Student, Hostel, Bed Allocation, Bed, Room, Attendance, Visitor, Complaint, Inventory, User, and Notification controllers. Controller policies follow role boundaries and tenant-scoped data access remains mandatory.

Tenant isolation hardening validates student, room, and bed-to-room ownership. Bed allocation and checkout use tenant-scoped transactional row locks. Application checks remain in force until separately approved database constraints and historical-data remediation are implemented.

### Session Security

JWTs must carry a valid session claim that matches an active user session and tenant. Role changes revoke affected sessions and refresh-token families. Session validation provides immediate access revocation after password, session, or role changes.

### Email Delivery and Health

Email delivery uses environment-selected providers. The Postmark provider is required and validated in Production startup; Development and Testing may use the logging provider. Password-reset delivery is sanitized and tenant-neutral.

Liveness is exposed at `/health/live` and readiness at `/health/ready`. Readiness validates PostgreSQL connectivity and must not be treated as application or data correctness validation.

### Worker Reliability

Reminder workers isolate ordinary execution failures so a failed run does not stop the API host. Fee-due processing covers eligible assignments across tenants while preserving assignment tenant and recipient ownership. `BackgroundWorkers__Enabled` controls worker startup.

### Monitoring Signals

Stable monitoring event names emit API, security, email, worker, and database-readiness signals. Grafana Cloud provisioning and a deployed operations dashboard remain infrastructure tasks, not application-instrumentation gaps.

## Student Identifier Platform - 2026-12-13

The implemented lifecycle is **Generate → Store → Configure → Search**:

1. Student creation derives the tenant from authenticated context and invokes `IBusinessIdentifierGenerator` with `IdentifierType.Student` inside the existing creation transaction.
2. `BusinessIdentifierGenerator` and the tenant-scoped NumberSeries repository lock the tenant/type series, advance its counter and format `{PREFIX}-STU-{SEQ}`. Student creation stores the resulting StudentCode and audit entry in the same transaction. The database enforces uniqueness on `(TenantId, StudentCode)`.
3. ADMIN and SUPER_ADMIN use `GET` and `PUT /api/number-series/student` to read or update the tenant prefix. Updates lock the same series row, compare the configuration version and write the audit entry in the transaction. Existing codes and counters do not change; the new prefix applies to future students.
4. `GET /api/Student/by-code/{studentCode}` applies existing Student read roles and searches within the authenticated tenant using case-insensitive exact matching. Foreign and missing codes return the same 404 response.

The NumberSeries framework now integrates both StudentCode and Staff EmployeeCode workflows. EmployeeCode generation was verified for `MCH-EMP-000001`, `MCH-EMP-000002`, and `MCH-EMP-000003`. Other identifier workflows remain deferred. EF tenant filters and repository checks provide application-level isolation; application-table PostgreSQL RLS remains separate work. The current StudentCode unique index is case-sensitive, so case-only duplicates cause a search error rather than an arbitrary result.

The StudentCode backfill and configuration-version migration were applied and verified in the approved isolated Development database. Migration state in other environments requires separate verification and rollout approval.

## RBAC Administration Foundation

Permission definitions are global; effective permissions are the union of a user's single role's applicable global and tenant grants. `rbac.roles.manage` authorizes tenant role administration. Shared system roles are immutable; tenant roles can be created, renamed, cloned and granted or revoked permissions no broader than the actor's current grants. Effective-permission views report grant sources, not access supplied by legacy role-gated endpoints.

Only a live system SUPER_ADMIN can create definitions or assign shared roles. A definition can explicitly bootstrap a tenant-scoped grant to the creating SUPER_ADMIN role. Cross-tenant user creation is restricted to the first active ADMIN, subject to the actor's authority over all target-role permissions and the target tenant's quota. Tenant locks serialize role changes, user creation and last-admin checks; two-tenant bootstrap acquires locks in ID order. Tenants with no active ADMIN remain allowed until bootstrap, but the last active ADMIN cannot be deactivated or demoted.

Changes and target-tenant bootstrap are audited transactionally. Runtime row-level write policies restrict tenant-role and permission-grant changes using the transaction-local `app.tenant_id`; global grant reads remain available. This context is supplied by the application and does not defend against a compromised runtime credential. Older writers and direct database access can bypass application-level authority and last-admin rules. Multi-role users and migration of legacy role-gated business endpoints are deferred.

### Permission-First Authorization Direction

Permissions are the primary authorization unit and roles are collections of permissions; role names are templates, not sources of authority. All modules are expected to move toward permission-based authorization, with business actions permission-gated whenever practical.

Current state: finance reporting, balance transfer and RBAC administration use permissions. Other business controllers, including `HostelController`, still authorize by role name through `[Authorize(Roles = ...)]`, and effective-permission views do not describe that legacy access. (Update 2026-12-16: the Wing, Floor and room-floor assignment endpoints also use permission policies, with no role gates; Hostel and Branch endpoints are still role-gated. See 'Wing and Floor Structure (as of 2026-12-16)' below.)

## Hostel Name Uniqueness - 2026-12-14

Hostel names are unique within a Tenant after trimming leading and trailing whitespace, collapsing repeated whitespace to one space, and ignoring case. Active and inactive hostels both count; inactive hostels reserve their names unless explicitly deleted through a future deletion workflow. Different Tenants may reuse a name. The uniqueness scope is Tenant-wide, not Branch-specific, consistent with the approved Tenant → Hostel → Branch hierarchy.

Implementation: `HostelNameNormalizer` provides the application normalization. Create and update perform tenant-scoped duplicate checks, with updates excluding the current HostelId. The generated `NormalizedHostelName` column and unique index `UX_Hostels_TenantId_NormalizedHostelName` enforce the same rule for all writes, including inactive hostels. Unique-index conflicts are returned through the existing `BUSINESS_RULE` response.

Migration `20261214161110_AddHostelNameUniqueness` is created and validated in disposable integration-test databases only; it has not been applied to a persistent database. The known Development duplicate was resolved without deleting data; each target database still requires a normalized duplicate scan and approved cleanup of any conflicts before rollout. (On 2026-12-16 the dummy HostelId 1 row was later deleted after business approval; see PROJECT_STATUS.md.)

## Approved ERP Organizational Hierarchy

The approved target hierarchy is:

- Tenant
  - Hostel — parent organizational unit within a Tenant.
    - Branch — child operational location within a Hostel.
      - Wing (Future)
        - Floor (Future)
          - Room
            - Bed
              - Student

Wing and Floor are future hierarchy levels. This is an approved architecture direction documented here; it does not describe an implementation change. (Update 2026-12-16: superseded by the approved optional Wing/Floor levels, now implemented locally; see 'Wing and Floor Structure (as of 2026-12-16)' below.)

## Approved Hostel-to-Branch Foundation

- Branch creation requires an existing parent Hostel. The approved Development mapping is Maa Chhatralaya Main Hostel → Main Branch.
- Student transfers between Hostels are allowed without relaxing Tenant isolation.
- Balance transfers between Hostels are allowed only within the same Tenant. The full audit trail must record both the source Branch and destination Branch.
- Deactivating a Hostel automatically deactivates its child Branches. Historical data remains preserved, and future reactivation is allowed. (Update 2026-12-16: Hostel deactivation is now blocked while any child Branch has active Wings or Floors; see 'Wing and Floor Structure (as of 2026-12-16)' below.)

Approved lifecycle policy (2026-12-14): reactivating a Hostel reactivates only the Hostel; its Branches remain inactive until each is manually reactivated.

Implementation status is recorded below. Cross-hostel student and balance transfers use the existing Branch-level workflows and were not changed.

### Hostel-to-Branch Schema - Phase 1 (2026-12-14)

- `branches.HostelId` (bigint, nullable) references `Hostels` through the composite foreign key `FK_branches_Hostels_TenantId_HostelId` on `(TenantId, HostelId)` with ON DELETE RESTRICT. A Branch therefore cannot reference another Tenant's Hostel, and a Hostel with Branches cannot be deleted.
- `Hostels` has the alternate key `AK_Hostels_TenantId_HostelId`; `branches` has the index `IX_branches_TenantId_HostelId`.
- Migration `20261214181747_AddHostelBranchFoundation` is reversible. It has been applied only in disposable integration-test databases, not in Development or another persistent database. (Update 2026-12-16: applied to Development; Staging and Production are not deployed.)
- `HostelId` stays nullable until existing Branches are mapped; a later migration will make it NOT NULL.

### Hostel-to-Branch Behavior - Phase 2 (2026-12-14)

- `POST /api/Branch` requires `HostelId` (HTTP 400 when missing or not positive). An unknown Hostel or another Tenant's Hostel returns the same HTTP 404 "Hostel not found."; an inactive Hostel returns HTTP 409 "Hostel is inactive." Successful creation writes an audit entry.
- `PATCH /api/Hostel/{id}/deactivate` runs in one transaction: it deactivates the Hostel and its still-active child Branches and writes one audit entry per changed Branch plus one for the Hostel. A repeated call changes nothing and writes no audit entry.
- Branch creation and Hostel deactivation both lock the Hostel row, so an active Branch cannot be created under a Hostel that is being deactivated.
- Not implemented: Hostel reactivation, manual Branch reactivation, and `HostelId` in Branch read responses. (Implemented 2026-12-16: all three; see 'Hostel and Branch Reactivation - 2026-12-16' below.)

### Main Branch Identity - Phase 3A

- `Branch.IsMainBranch` is a persisted, false-by-default identity flag returned by Branch read responses. The create API does not permit callers to set it.
- A check constraint requires every Main Branch to reference a Hostel. A filtered unique index enforces at most one Main Branch per tenant and Hostel.
- A PostgreSQL trigger prevents an existing Main Branch from being demoted or moved to another Hostel while permitting name changes.
- Migration `20261215141408_AddMainBranchIdentity` is validated in disposable PostgreSQL only; it is not applied to Development or another persistent database. (Update 2026-12-16: applied to Development; Staging and Production are not deployed.)
- Phase 3B originally implemented automatic creation and the name/code defaults (`Main Branch` / `MAIN`) for Hostels created through the application workflow. The current code format is documented below.

### Main Branch Auto-Creation - Phase 3B

- `HostelService.CreateAsync` saves the Hostel and its active Main Branch inside the existing `ExecuteCreateWithinQuotaAsync` Unit of Work transaction. A failure creating either record rolls back both.
- Main Branches are excluded from Branch quota usage. Other Branches remain quota-counted and subject to the existing create limit.
- HostelCode uniqueness is validated within each Tenant and enforced by the unique index `UX_Hostels_TenantId_HostelCode`. The index includes inactive Hostels; its migration is validated in disposable PostgreSQL but has not been applied to Development. Existing duplicate codes must be resolved before rollout. (The Development duplicate was resolved on 2026-12-16 by deleting dummy HostelId 1; scan other target databases before rollout.) (Update 2026-12-16: the index migration is applied to Development.)
- New auto-created Main Branches use `${HostelCode}-MAIN`. HostelCode is limited to 45 characters so the result fits BranchCode's existing 50-character limit; the generated length migration has not been applied to Development. (Update 2026-12-16: applied to Development, where HostelCode is now varchar(45).)
- Existing branch codes are not rewritten. Branch 1 with code `MAIN` remains the legacy exception, and existing records must not be re-pointed.
- The database guarantees at most one Main Branch per Hostel; the application creation workflow creates one for new Hostels. A tenant-scoped provisioning operation locks an existing Hostel and creates its Main Branch only when none exists, including for inactive Hostels; the new Branch inherits the Hostel's active state. It does not modify existing Branches and is not exposed as an API or rollout runner.
- Phase 3D adds a tenant-scoped manual deactivation workflow. It locks the parent Hostel and Branch and requires another active Branch in the same Hostel before deactivating an active Main Branch. Other Branches are not subject to this guard, and repeated deactivation of an inactive Branch is a no-op.
- Hostel cascade deactivation continues through its direct bulk repository path, bypassing the manual guard. Manual deactivation writes an audit entry in the same transaction. (Update 2026-12-16: the cascade still bypasses the Main Branch guard, but Hostel deactivation is now blocked while any of its Branches has active Wings or Floors; see 'Wing and Floor Structure (as of 2026-12-16)' below.)
- No migration was applied to Development or another persistent database. Existing data mapping and Hostel/Branch reactivation remain deferred. (Update 2026-12-16: the migrations are applied to Development and Branch 1 is mapped as the Main Branch of Hostel 3; reactivation remains deferred.) (Update 2026-12-16: reactivation is now implemented; see 'Hostel and Branch Reactivation - 2026-12-16' below.)

### Hostel → Branch Architecture Status - 2026-12-15 (End of Day)

- Implemented locally and validated (Release build passed; 499/499 integration tests): `Branch.HostelId` with tenant-scoped composite FK, Main Branch identity, transactional Main Branch auto-creation, the manual Main Branch deactivation guard, tenant-scoped HostelCode uniqueness (application validation plus unique index), `HOSTELCODE-MAIN` generation, the 45-character HostelCode limit, and inactive Hostel Main Branch provisioning.
- Main Branch provisioning for existing Hostels follows the approved rule: link existing Branches and create only where missing; existing records are never re-pointed. The provisioned Main Branch inherits the Hostel's active state.
- Not applied to Development or any persistent database: `20261214181747_AddHostelBranchFoundation`, `20261215141408_AddMainBranchIdentity`, `20261215170026_AddHostelCodeUniqueness`, `20261215175111_LimitHostelCodeForMainBranchCode`. No mapping or rollout has run. (Update 2026-12-16: all four are applied to Development and the mapping ran; see 'Hostel → Branch Development Rollout - 2026-12-16' below.)
- Rollout prerequisite: the Development duplicate HostelCode `string` (Hostels 1 and 2) was resolved on 2026-12-16 by deleting dummy HostelId 1 after Raj's approval; Development data no longer blocks the HostelCode unique index. Other target databases still need a scan before rollout. The Development database contains dummy/test data only. (Update 2026-12-16: dummy HostelId 2 was also deleted; Hostel 3 is the only Development hostel.)
- Source control: all of the above is uncommitted on `main`. Commit scope isolation is the next step (see `PROJECT_STATUS.md`). (Update 2026-12-16: committed in 9 stacked commits on `feature/hostel-branch-foundation` and pushed; Raj reports it merged to `main`, merge reference to be recorded.)

### Hostel → Branch Development Rollout - 2026-12-16

- Deployment state: the four Hostel → Branch and HostelCode migrations are applied to Development (`maa_chhatralaya_ef_development`, 39 migration-history rows). Staging and Production are not deployed, and other databases are unchanged.
- Verified schema in Development: `branches.HostelId` (bigint, nullable), `branches.IsMainBranch` (boolean, not null, default false), `Hostels.HostelCode` varchar(45), `UX_Hostels_TenantId_HostelCode`, the partial unique index `UX_branches_TenantId_HostelId_MainBranch` (where `IsMainBranch` is true), `AK_Hostels_TenantId_HostelId`, `FK_branches_Hostels_TenantId_HostelId` (RESTRICT), `CK_branches_MainBranchRequiresHostel`, and the function `prevent_main_branch_identity_change` with trigger `TR_branches_MainBranchIdentity` (stored in lower case because the migration SQL does not quote the name; Down drops it the same way).
- Development mapping: Branch 1 (`MAIN`) is the Main Branch of Hostel 3 (`MCMH001`), the only hostel; no Branch has a NULL `HostelId`. Branch 1 keeps code `MAIN` as the legacy exception.
- Because the trigger forbids demoting or moving a Main Branch, the mapping cannot be undone by an ordinary update; rollback needs the trigger temporarily disabled or a backup restore. `HostelId` stays nullable until every environment is mapped.
- The design described in this section is unchanged.

### Hostel and Branch Reactivation - 2026-12-16

- `PATCH /api/Hostel/{id}/reactivate` and `PATCH /api/Branch/{id}/reactivate` are restricted to SUPER_ADMIN and ADMIN, the same role gate as deactivation; they are not yet permission-code authorized.
- Hostel reactivation runs in one transaction with the tenant-scoped Hostel row locked. It changes only the Hostel's `IsActive`; child Branches, including the Main Branch, stay inactive until reactivated individually. An unknown or other-tenant Hostel returns 404.
- Branch reactivation runs in one transaction and locks Hostel → Branch, the same order as Branch deactivation and Hostel deactivation, so it serializes with the deactivation cascade and Branch creation. It returns 409 "Hostel is inactive." only when the Branch has a `HostelId` whose Hostel is inactive. It has no "another active Branch" condition (that guard is for deactivation only) and no quota check, because quota counts non-main Branches whether active or not.
- Both operations are idempotent: an already active record returns 200 and writes no audit entry. A `Reactivate` audit entry (module Hostel or Branch) is written in the same transaction only when the state changes.
- Main Branch interplay: an active Hostel may have an inactive Main Branch until an admin reactivates it; this is an expected state under the approved policy. A non-main Branch may be reactivated while the Main Branch is inactive. Only `IsActive` changes, so Main Branch identity (`IsMainBranch`, `HostelId`, the identity trigger and constraints) is unaffected.
- Legacy Branches with `HostelId` NULL may be reactivated without a parent check.
- Read model: `BranchResponse` includes nullable `HostelId` (null for legacy Branches).
- `BusinessRuleException` maps to HTTP 409 and `NotFoundException` to HTTP 404. No migration or schema change. Implemented and validated locally (533/533 integration tests); committed locally, not deployed to any environment.

## Wing and Floor Structure (as of 2026-12-16)

Status: implemented and validated locally on `feature/wing-floor-structure` (Commits 1-7, `3e5f142` to `349c14b`); not pushed or merged, and its two migrations are not applied to any persistent database. (Update 2026-12-17: status only; the architecture below is unchanged. Merged to `main` through PR #4 `eafdf21`; both migrations applied to Development (41/41).) Decisions: 'Wing and Floor Optional Hierarchy Levels', 'Wing and Floor Foundation Implementation Complete' and 'Branch and Hostel Lifecycle Protection for Active Wings/Floors' in `DECISIONS_LOG.md`. This section supersedes the "Wing (Future) / Floor (Future)" wording in 'Hostel Management' and 'Approved ERP Organizational Hierarchy' above, which is kept as history.

### Hierarchy

Tenant → Hostel → Branch → Wing (optional) → Floor (optional) → Room → Bed → Student.

- Supported shapes: Branch → Room; Branch → Floor → Room; Branch → Wing → Floor → Room. A Branch may mix Rooms directly under it with Rooms on Floors, and a Wing may have no Floors.
- A Room has no `WingId`; its Wing is derived through its Floor. Room numbers remain unique per Branch.
- Existing Rooms keep `FloorId` NULL; there is no backfill and no inference of floors from room numbers.
- No subscription quota applies to Wings or Floors.

### Schema (migration `20261216094311_AddWingFloorStructure`, additive)

- `Wings`: `WingId`, `TenantId`, `BranchId`, `WingName` (varchar 200), optional `WingCode` (varchar 50), `IsActive`, `CreatedAt`, and the generated stored `NormalizedWingName` (the shared hostel-style normalization: trim, collapse whitespace, lower case). Foreign key `FK_Wings_branches_TenantId_BranchId` on (TenantId, BranchId), RESTRICT. Unique index `UX_Wings_TenantId_BranchId_NormalizedWingName` (inactive Wings reserve their names) and partial unique index `UX_Wings_TenantId_BranchId_WingCode` (where `WingCode` is not null).
- `Floors`: `FloorId`, `TenantId`, `BranchId`, nullable `WingId`, `FloorNumber` (integer), `FloorName` (varchar 100), `IsActive`, `CreatedAt`. Foreign keys `FK_Floors_branches_TenantId_BranchId` and `FK_Floors_Wings_TenantId_BranchId_WingId` (a Floor's Wing must be in the same Tenant and Branch), both RESTRICT. Partial unique indexes `UX_Floors_TenantId_BranchId_WingId_FloorNumber` (where `WingId` is not null) and `UX_Floors_TenantId_BranchId_FloorNumber_NoWing` (where `WingId` is null).
- `Rooms.FloorId` (nullable) with `FK_Rooms_Floors_TenantId_BranchId_FloorId`, RESTRICT: a Room can only be placed on a Floor of its own Tenant and Branch.
- EF tenant query filters on `Wing` and `Floor`. The migration grants SELECT, INSERT and UPDATE on the new tables (and use of their sequences) to the runtime application role; there is no DELETE grant, because Wings and Floors are deactivated, not deleted.

### Authorization (permission-first)

| Code | Allows |
|---|---|
| `structure.view` | List and read Wings and Floors |
| `structure.wing.create` / `structure.wing.update` | Create / update a Wing |
| `structure.wing.deactivate` / `structure.wing.reactivate` | Deactivate / reactivate a Wing |
| `structure.floor.create` / `structure.floor.update` | Create / update a Floor |
| `structure.floor.deactivate` / `structure.floor.reactivate` | Deactivate / reactivate a Floor |
| `structure.room.assign-floor` | Set or clear a Room's Floor |

- One authorization policy per code; the structure endpoints use `[Authorize(Policy = PermissionCodes.X)]` and no role gates.
- Default grants (migration `20261216103129_AddStructurePermissions`: 10 catalog rows, 20 grants): the global SUPER_ADMIN and ADMIN roles only. WARDEN, ACCOUNTANT and other roles have no structure permission unless a tenant role is granted one.
- Existing Room endpoints other than floor assignment, and the Hostel and Branch endpoints, keep their role gates.

### API Surface

| Method | Route | Policy |
|---|---|---|
| POST | `api/Wing` | `structure.wing.create` |
| GET | `api/Wing/branch/{branchId}` (`includeInactive`) | `structure.view` |
| GET | `api/Wing/{id}` | `structure.view` |
| PUT | `api/Wing/{id}` | `structure.wing.update` |
| PATCH | `api/Wing/{id}/deactivate` | `structure.wing.deactivate` |
| PATCH | `api/Wing/{id}/reactivate` | `structure.wing.reactivate` |
| POST | `api/Floor` | `structure.floor.create` |
| GET | `api/Floor/branch/{branchId}` (`wingId` or `withoutWing`, `includeInactive`) | `structure.view` |
| GET | `api/Floor/{id}` | `structure.view` |
| PUT | `api/Floor/{id}` | `structure.floor.update` |
| PATCH | `api/Floor/{id}/deactivate` | `structure.floor.deactivate` |
| PATCH | `api/Floor/{id}/reactivate` | `structure.floor.reactivate` |
| PATCH | `api/Room/{id}/floor` (body `floorId`, null clears) | `structure.room.assign-floor` |

`RoomResponse` includes `FloorId`, `FloorName`, `WingId` and `WingName`, and the branch room list accepts optional `floorId` and `wingId` filters; those Room read endpoints keep their existing authorization. Responses use the existing `ApiResponse` envelope; `BusinessRuleException` maps to 409 and `NotFoundException` to 404.

### Services, Lifecycle and Locking

- `WingService` and `FloorService` are tenant-scoped. Create and reactivate require an active parent (the Branch, and for a Floor with a Wing, also the Wing). Deactivation is blocked with 409 while active children exist (a Wing's active Floors; a Floor's active Rooms); there is no cascade into Rooms. Operations are idempotent, and an audit entry is written in the same transaction only when the state changes.
- Room floor assignment runs in one transaction, locks the target Floor row, and requires the Floor to belong to the Room's Branch (otherwise 404) and to be active (otherwise 409 "Floor is inactive."). An audit entry records the previous and new Floor.
- Branch deactivation is blocked with 409 while the Branch has active Wings or Floors; inactive structure does not block, re-deactivating an inactive Branch is a no-op, and the Main Branch guard is evaluated first.
- Hostel deactivation is blocked with 409 while any of its Branches has active Wings or Floors; otherwise the existing cascade deactivates its child Branches, including the Main Branch.
- Global lock order: Hostel → Branch (ascending BranchId via `LockByHostelAsync`) → Wing → Floor → Room.

### Reporting

`ReportService` fills `WingName` and `FloorName` in the student report (previously always empty). There are no Wing- or Floor-based reports or 'No floor' report buckets yet.

### Tenant Isolation

- Composite (TenantId, BranchId[, WingId]) foreign keys prevent cross-tenant and cross-branch references at the database level; tests confirm that direct SQL writes violating them fail with error 23503.
- EF tenant query filters and tenant-scoped repositories and services protect reads and writes; unknown or other-tenant records return 404.
- Caveat: in Development the API still connects as the `postgres` owner role, and the runtime application role is NOLOGIN with grants on only some tables. Database-level isolation for Wings and Floors therefore currently relies on the composite foreign keys and EF filters; there is no row-level security on these tables.

### Not Implemented

- Applying the two migrations to Development or any other database.
- Database foreign-key hardening for Room → Branch and Bed → Room (D3, a separate stream).
- Moving Rooms with occupied beds between Floors (open question), and a rule for deactivating a Floor whose Rooms are all inactive (open question; today only active Rooms block).
- Wing- or Floor-based reports, bulk room assignment, and any UI.
- Permission-code authorization for the Hostel, Branch and other role-gated endpoints.

## Hostel Time Zones, Attendance and SUPER_ADMIN Protection (as of 2026-12-17)

Status: implemented and merged through PR #7 (`68b0f28`). Decisions: 'Hostel-Wise Time Zones for Attendance', 'One Attendance Record per Student per Day' and 'SUPER_ADMIN Account Protection' in `DECISIONS_LOG.md`. (Update 2026-12-17: the Wing and Floor migrations listed above under 'Not Implemented' have since been applied to Development.)

Time zones:
- `Hostel.TimeZone` is `varchar(64)`, not null, default `Asia/Kolkata`. Only exact IANA names are accepted.
- `IHostelCalendar` derives Hostel-local dates from `TimeProvider`. Attendance dates are stored as that calendar date at midnight UTC; event timestamps are UTC.
- Today's present count uses each Hostel's own date. When no month or year is given, the monthly trend uses the tenant's single active Hostel zone, or `Asia/Kolkata` if the zones differ.

Attendance:
- Marking requires the student's Branch to be linked to an active Hostel (409 otherwise).
- Date inputs keep the calendar date as written; an offset does not move it to another day.
- Duplicates are rejected with 409 by a service check, and by the unique index `UX_Attendances_TenantId_StudentId_Date` for concurrent requests.
- There is no attendance correction API (pending). (Update 2026-12-18: added; see 'Attendance Correction (as of 2026-12-18)'.)

SUPER_ADMIN protection:
- Enforced in the RBAC service: only a SUPER_ADMIN may change a SUPER_ADMIN user, and the last active SUPER_ADMIN of a tenant cannot be removed. User profile updates pass through the same check.

## Attendance Correction (as of 2026-12-18)

Status: implemented and merged through PR #9 (`3cc0b60`).

- API: `POST` and `GET /api/Attendance/{attendanceId}/corrections`, permissions `attendance.correct` and `attendance.correction.view`.
- Only the built-in ADMIN and SUPER_ADMIN roles may use it. They hold both permissions by definition; a grant to another role does not enable it while delegation is disabled.
- A reason and the expected record version are required. A stale version, or a concurrent correction, returns 409.
- Student, attendance date and creation time never change. Only presence and remarks can.
- `AttendanceCorrections` rows are append-only (database trigger). The record update, history row and audit entry commit together.
- The stored Hostel and time zone are those at correction time, not necessarily those at marking time.

## Primary ADMIN (as of 2026-12-18)

Status: implemented and merged through PR #10 (`cf22f6c`).

- `Tenant.PrimaryAdminUserId` is nullable. A composite foreign key to `users(TenantId, UserId)` prevents pointing at another tenant's user.
- The pointer is a designation only; it grants no permission.
- API (SUPER_ADMIN only): `GET` and `PUT /api/Tenant/{tenantId}/primary-admin`, and `GET .../primary-admin/history`.
- The target must be an active built-in ADMIN of that tenant. A reason is required. `ExpectedPrimaryAdminUserId` stops one caller silently overwriting another.
- The change, revocation of the previous Primary ADMIN's sessions and refresh tokens, and the audit entry commit in one transaction. The previous user keeps their role and can sign in again.
- A designated user cannot be deactivated or moved off ADMIN until replaced.
- Designation locks the tenant row with `FOR NO KEY UPDATE`, so that it does not deadlock with a sign-in.
- The history response holds only the designation actions of the requested tenant.
- The migration `ProvisionBuiltInAdminRole` creates the global ADMIN role only when it is absent, with 13 grants; an existing ADMIN role is left unchanged.

## User Access Scopes Foundation (as of 2026-12-18)

Status: implemented and validated on disposable databases; uncommitted on `feature/user-access-scopes`. Migration `20261218054418_AddUserAccessScopes` is NOT applied to Development. Decision: 'Hostel/Branch Scoped Access Rules' (2026-12-18), recorded in `DECISIONS_LOG.md` on the unpushed `docs/sync-main-20261218` branch and not yet on `main`.

Purpose: record which Hostel or Branch a user holds a role over. This is data only. **Scope enforcement is NOT implemented** and **staff attendance-correction delegation stays disabled** (correction is limited to the built-in ADMIN and SUPER_ADMIN roles).

### Schema (table `UserAccessScopes`, additive)

- Columns: `UserAccessScopeId`, `TenantId`, `UserId`, `RoleId`, `HostelId?`, `BranchId?`, `GrantedByUserId`, `GrantedAtUtc`, `RevokedByUserId?`, `RevokedAtUtc?`.
- Composite tenant foreign keys (all RESTRICT) tie `UserId`, `GrantedByUserId`, `RevokedByUserId`, `HostelId` and `BranchId` to the row's `TenantId`. `RoleId` is a simple foreign key to `system_roles` (RESTRICT) because global roles have no tenant key.
- Checks: `CK_UserAccessScopes_ExactlyOneTarget` (exactly one of `HostelId`, `BranchId`) and `CK_UserAccessScopes_Revocation` (both revocation columns null, or both set with revoke time not before grant time).
- Partial unique indexes over active rows: `UX_UserAccessScopes_ActiveHostel` and `UX_UserAccessScopes_ActiveBranch`. Revoked rows stay as history and do not block a new grant.
- Trigger `TR_UserAccessScopes_RoleEligibility` (before insert): the role must be the global system WARDEN or ACCOUNTANT role, or a non-system role of the row's own tenant. ADMIN, SUPER_ADMIN, STUDENT and other tenants' roles are refused by the database.
- Trigger `TR_UserAccessScopes_ProtectHistory`: refuses DELETE and any update except the one-time revocation.
- A Hostel scope stores only the HostelId. It is resolved against branches at read time, so Branches added later are covered without new rows.

### API (`api/AccessScopes`)

- `GET` list (optional `userId`, `includeRevoked`), `GET readiness`, `POST` assign (`userId`, `roleId`, exactly one of `hostelId` or `branchId`), `POST {scopeId}/revoke`.
- Gate: `[Authorize(Roles = "SUPER_ADMIN,ADMIN")]`, plus a service recheck against the database (active actor, role matches the token, built-in ADMIN or SUPER_ADMIN role). No permission code exists for this, so delegation cannot itself be delegated.
- Assign rules: target user active; `RoleId` equals the user's current primary role; role eligible as above; Hostel or Branch exists in the tenant and is active. The target Staff table is never consulted and no mapping is inferred.
- Readiness (read-only): active WARDEN, ACCOUNTANT and custom-role users with no active scope for their current role, and stale scopes (user inactive, primary role changed, Hostel or Branch inactive). `scopesEnforced` is always false.

### Tenant isolation

- The tenant always comes from the caller's token, never the request. A tenant query filter applies as a second layer.
- Another tenant's user, Hostel, Branch or scope returns 404 and never appears in lists or readiness; composite foreign keys reject cross-tenant rows in the database.
- Assign runs under the same tenant lock (`LockTenantAsync`) as role changes and deactivations, so the user's role and status cannot change between the check and the insert.

### Revocation and audit

- Revoke sets `RevokedByUserId` and `RevokedAtUtc` and never deletes. A second revoke returns 409; a revoked scope can be granted again.
- Each assign and revoke writes an `AuditLogs` row (module `RBAC`, `AssignAccessScope` or `RevokeAccessScope`, entity `UserAccessScope`) inside the same transaction. An audit failure rolls the change back.

### Not Implemented

- Scope enforcement of any endpoint, and permission-policy migration of role-gated endpoints, which must come before enforcement.
- Staff attendance-correction delegation (disabled until enforcement exists and mappings are verified).
- Floor scope, Finance scope, additional scoped roles per user, and cleanup of stale scopes after a primary-role change.
- Applying the migration to Development or any other database.

## Staff List Permission (staff.view) (as of 2026-12-18)

This section is additive and does not replace earlier sections. It records the first endpoint migrated under the 2026-12-14 "Permission-First Authorization Principles" decision (see `DECISIONS_LOG.md`, not modified here). Status: implemented and validated, uncommitted, not applied to Development.

### Authorization model

- `GET /api/staff` requires policy `staff.view`. The policy is a `PermissionRequirement` evaluated by `PermissionAuthorizationHandler`, like the structure, finance and attendance-correction permissions.
- `staff.view` is in `PermissionCodes.BuiltInOwnerPermissions`: the built-in global system ADMIN and SUPER_ADMIN roles hold it by definition, active and in their own tenant, whether or not a grant row exists.
- `staff.view` is also in the new `PermissionCodes.OwnerOnlyPermissions`. For these codes `IsGrantedAsync` ignores stored `RolePermissionGrants` rows entirely, so no other role can hold the permission through data. This is a code-level restriction, not just an absence of default grants.
- Reason: nothing yet limits a delegated holder to the Hostel or Branch it was meant for. A custom role holding `staff.view` would list the staff of every branch in the tenant. The restriction is lifted only by separately approved work once scope enforcement exists.

### RBAC administration

- Granting `staff.view` to a role (`PUT /api/rbac/roles/{id}/permissions/staff.view`) returns 409 after the role is resolved, so another tenant's role is still 404 and a built-in role is still refused. Nothing is written and nothing is audited.
- Cloning a role copies its permissions except owner-only ones. The clone audit entry lists what was actually copied.
- Revoking is allowed so a stray row can be removed. Effective-permission listings show `staff.view` only for built-in owners, never from a stray row.
- Other permissions are unaffected, including the attendance correction permissions, which keep their existing rule.

### Unchanged

- Tenant isolation: the Staff service and query filter are untouched; a caller sees only their own tenant's staff.
- `POST /api/staff`, `PUT /api/staff/{id}` and `PATCH /api/staff/{id}/deactivate` keep `[Authorize(Roles = "SUPER_ADMIN,ADMIN")]`. The controller therefore has a split gate: a permission on the list, role names on the writes.
- WARDEN, ACCOUNTANT and STUDENT access is unchanged (denied). No JWT claim, session or existing grant changed.

### Not Implemented

- Hostel or Branch scope enforcement, so the Staff list is not filtered by scope.
- Delegation of `staff.view` to custom roles.
- Permission migration of the other Staff endpoints or of any other role-gated endpoint.

## Student List Permission (student.view) and Frontend (as of 2026-12-19)

- `GET /api/Student/list` is authorized by the `student.view` permission policy (tenant-wide, built-in-role-only; its role list is separate from the attendance list). It returns a slim, tenant-scoped, paged row (id, code, name, branch, room, bed, active) with no contact data. Branch filtering narrows results only; Hostel/Branch scope is **not enforced**.
- Attendance has `attendance.mark` and `attendance.view` (built-in-role-only) and a stored `Attendance.BranchId` (legacy rows NULL, never backfilled). `BedAllocations` has partial unique indexes: one active allocation per bed and per student.
- `Src/` is a React 18 / Vite / TypeScript app: in-memory tokens, a permission-gated module registry (`core/erp/modules.tsx`), and modules for Home (attendance dashboard), Bulk Attendance and Students. The UI never decides access by role name.
- Not implemented: scope enforcement, student detail, registration and admission (planned in `PROJECT_STATUS.md`).

## Planned and Proposed (NOT implemented) - 2026-12-19

Implemented: see 'Student List Permission (student.view) and Frontend (as of 2026-12-19)' above (PR #11, merged).

Approved direction, not built:
- Registration (person record, no bed, not attendance-eligible) separate from Admission (one transaction that locks the student and the bed, requires an available bed and keeps one active allocation per bed). Re-admission reuses the person and code and starts a new agreement. Legacy rows are never repaired automatically. `Students`, `BedAllocations` and `Beds` currently have primary keys and the two active-allocation unique indexes only.
- Permission-first student access: `student.view` (built) plus `student.detail`, `student.contact.view` and `student.create` (approved principles; design and role grants pending). SUPER_ADMIN is platform-only and receives none of the new codes; customer-data support access will need authorization, a reason and an audit.
- Only Food as a subscription without a Hostel Admission.
- Light, Dark and System themes in `Src/`, default System.

Proposed, not approved: a central attendance engine (QR, Barcode, RFID, Face, Fingerprint, configurable methods, Entry/Exit) and independent Meal Service Tracking, kept separate from meal receipt and from hostel attendance. See `DECISIONS_LOG.md`, 'Central Attendance Engine and Independent Meal Service Tracking'.
