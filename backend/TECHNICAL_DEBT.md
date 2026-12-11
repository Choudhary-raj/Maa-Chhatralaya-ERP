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

- Integration tests: 171/171 passing.
- Application and security hardening: substantially implemented.
- Restore drill: executed and verified; exact RPO/RTO evidence must remain attached to the operational restore record.
- Monitoring: application instrumentation implemented; platform provisioning and dashboard deployment pending.
- Production backup: drill evidence exists, but recurring automated production backup has not closed.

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