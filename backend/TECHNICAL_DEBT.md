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
- Production password-reset email delivery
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

❌ Not Started

Priority:

🟡 Medium

Future Options:

- Hangfire
- Quartz.NET

Candidates:

- Notifications
- Report Generation
- Scheduled Tasks

Impact:

Long-running jobs currently synchronous.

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

Phase 1 completed in the working tree:

- Hostel reads, updates, and deactivation are tenant-scoped; SUPER_ADMIN creation for a specified tenant is preserved.
- Student creation validates branch, room, and bed tenant ownership; room creation validates branch ownership.
- Focused integration tests cover these boundaries, including foreign and nonexistent references and rejected writes. All 10 focused cases and all 69 integration cases passed.

Remaining:

- Validate tenant ownership of the room referenced when creating a bed.
- Review role restrictions for hostel endpoints. Phase 1 did not change authorization policies; student endpoint role restrictions were implemented separately.
- Decide whether to enforce branch-room-bed hierarchy consistency and investigate existing inconsistent references. No historical data was changed.
- Evaluate database-level tenant constraints and concurrency risks; current ownership checks are application-level.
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

❌ Not Started

Priority:

🟠 High

Future Features:

- Health Checks
- Application Metrics
- Error Tracking
- Monitoring Dashboard

Tools:

- Serilog
- OpenTelemetry
- Application Insights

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

1. Dashboard Completion

2. Audit Trail Automation

3. Automated Testing

4. Tenant Isolation Review

5. Global Exception Strategy Hardening

---

Last Updated:

2026-12-08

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

Password reset tokens are stored as SHA-256 hashes and the flow is implemented, but no production email provider is configured. Configure `PasswordReset:ResetLinkBaseUrl` and an approved email provider before enabling password reset in production. Reset/change revokes refresh sessions; stateless access JWTs remain valid until expiry.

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