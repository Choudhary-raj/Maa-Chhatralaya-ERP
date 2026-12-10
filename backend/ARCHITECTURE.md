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

Reset links are logged only in Development. Production email delivery requires an email provider; until configured, the API keeps its generic response and writes an error log without logging the token. Password changes and resets revoke refresh sessions, but already-issued stateless access JWTs remain valid until their 15-minute expiry.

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
- Request logging middleware
- Response time logging
- TraceId logging
- HTTP status logging

### Tenant Isolation Hardening - Phase 1

Hostel list and lookup operations use the authenticated user's tenant ID. Hostel updates and deactivation also apply the tenant predicate at the repository write boundary. A foreign hostel is returned as not found. SUPER_ADMIN hostel creation continues to accept the target tenant ID.

Student creation checks branch, room, and bed ownership through existing tenant-scoped repository lookups before insertion. Room creation similarly checks branch ownership. Foreign and nonexistent references produce the same not-found response. These application-level checks do not enforce branch-room-bed hierarchy consistency or provide database-level tenant constraints.

Integration coverage includes tenant-scoped hostel reads and writes, repository write rejection, preserved SUPER_ADMIN creation, and student/room ownership validation. Bed-to-room ownership validation, role-policy review, existing inconsistent records, and broader tenant-isolation review remain open.

## Planned Security Enhancements

- JWT Secret Management
- Rate-limiting deployment review for shared IPs and multiple API instances
- Account Lockout
- Security Headers
- Production Security Review

---

# Security Settings Module

Authenticated users can view their security profile, change their password, list active sessions, revoke one session, or revoke all sessions except the current one through `/api/security`.

Each login creates a `UserSession` associated with the current refresh token. Refresh-token rotation advances the session's current token and updates its last-seen timestamp. JWTs issued at login and refresh contain the session ID; middleware checks that the session and its current refresh token remain active, so revocation invalidates access and refresh tokens. JWTs issued before this claim was introduced remain accepted only until their normal expiry.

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