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

---

## Hostel Management

- Hostels
- Rooms
- Beds

Relationships:

Hostel
↓
Room
↓
Bed

---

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

---

## Finance

- FeeStructures
- FeeTransactions

Relationships:

Student
↓
FeeTransaction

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

Fee assignment, fee collection, finance ledger, and fee structure endpoints allow SUPER_ADMIN, ADMIN, and ACCOUNTANT. Recovery case writes allow those roles; recovery case reads also allow WARDEN. Report and dashboard controllers remain SUPER_ADMIN-only.

Student creation and updates allow SUPER_ADMIN, ADMIN, and WARDEN; reads additionally allow ACCOUNTANT; deactivation allows SUPER_ADMIN and ADMIN. STUDENT self-service is not implemented.

Bed and room reads allow SUPER_ADMIN, ADMIN, WARDEN, and ACCOUNTANT; writes allow SUPER_ADMIN and ADMIN. Attendance, visitor, and complaint endpoints allow SUPER_ADMIN, ADMIN, and WARDEN. Inventory reads allow those roles plus ACCOUNTANT, while creation excludes ACCOUNTANT. User lookup by ID allows SUPER_ADMIN and ADMIN within their tenant, or the user themself.

Notification creation allows SUPER_ADMIN, ADMIN, and WARDEN; authenticated users can list and mark their own notifications as read. The notification repository requires an active recipient belonging to the notification's tenant, including for reminder workers. Complaint, visitor, and fee-payment notifications select the active same-tenant ADMIN with the lowest user ID; if none exists, they use the authenticated actor. Explicit recipients are preserved and validated. SUPER_ADMIN is not an ADMIN candidate, but may be the fallback actor. This application check is not a database constraint; existing inconsistent worker recipients are rejected.

### Bed Allocation Concurrency - Phase 1

Allocation and checkout use the existing unit of work with tenant-scoped PostgreSQL row locks in student, bed, then existing-allocation order. Occupancy, allocation, and audit writes share the transaction. Existing active allocations are checked before allocating, and checkout rejects a bed with multiple active allocations. Bed update and deactivation write only their intended fields rather than restoring stale occupancy.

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

The NumberSeries framework supports other identifier types, but Student is the only integrated business workflow. EF tenant filters and repository checks provide application-level isolation; application-table PostgreSQL RLS remains separate work. The current StudentCode unique index is case-sensitive, so case-only duplicates cause a search error rather than an arbitrary result.

The StudentCode backfill was applied in the approved local Development database. The configuration-version migration had not been applied to a persistent database at the last verified checkpoint; rollout requires separate approval.