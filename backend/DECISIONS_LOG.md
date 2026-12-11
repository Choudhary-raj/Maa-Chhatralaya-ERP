# Maa Chhatralaya ERP - Architectural Decision Log

## Purpose

This file records important architectural, product and technical decisions.

Goals:

- Preserve project knowledge
- Document why decisions were made
- Help future contributors
- Avoid repeatedly revisiting the same decisions
- Maintain consistency across future development

---

# ADR-001

Date: 2026-12-05

Decision:

Use PostgreSQL as the primary database.

Status:

✅ Accepted

Reason:

- Open Source
- Production Proven
- Excellent EF Core Support
- Suitable for SaaS Products
- Strong Multi-Tenant Support

Alternatives Considered:

- SQL Server
- MySQL

---

# ADR-002

Date: 2026-12-05

Decision:

Use Clean Architecture.

Status:

✅ Accepted

Reason:

- Long-term maintainability
- Separation of concerns
- Easier testing
- Enterprise standards
- Future SaaS scalability

Layers:

- API
- Application
- Domain
- Persistence
- Infrastructure

---

# ADR-003

Date: 2026-12-05

Decision:

Use Repository Pattern.

Status:

✅ Accepted

Reason:

- Decouples EF Core from business logic
- Easier testing
- Easier future database changes
- Cleaner architecture

Flow:

Controller
↓
Service
↓
Repository
↓
DbContext

---

# ADR-004

Date: 2026-12-06

Decision:

Use JWT Authentication.

Status:

✅ Accepted

Reason:

- Stateless Authentication
- SPA Friendly
- Mobile Friendly
- Industry Standard

---

# ADR-005

Date: 2026-12-06

Decision:

Implement Role Based Access Control (RBAC).

Status:

✅ Accepted

Reason:

Different users require different privileges.

Roles:

- SUPER_ADMIN
- ADMIN
- WARDEN
- ACCOUNTANT
- STUDENT

---

# ADR-006

Date: 2026-12-06

Decision:

Follow DTO-based APIs.

Status:

✅ Accepted

Reason:

- Security
- Loose Coupling
- API Stability
- Clean Contracts

Domain Entities should not be exposed directly whenever avoidable.

---

# ADR-007

Date: 2026-12-06

Decision:

Use Entity Framework Core with Code-First Migrations.

Status:

✅ Accepted

Reason:

- Source controlled database changes
- Repeatable deployments
- Easy evolution of schema

Commands:

dotnet ef migrations add

dotnet ef database update

---

# ADR-008

Date: 2026-12-07

Decision:

All operational modules should be part of the MVP.

Status:

✅ Accepted

Modules:

- Attendance
- Visitor
- Complaint
- Inventory
- Notification
- Audit Log

Reason:

Hostel operations require complete workflow visibility.

---

# ADR-009

Date: 2026-12-07

Decision:

Build reporting layer before frontend.

Status:

✅ Accepted

Reason:

- Validate business logic
- Verify database quality
- Reuse APIs later in frontend

Reports:

- Student Report
- Occupancy Report
- Fee Collection Report
- Complaint Summary Report

---

# ADR-010

Date: 2026-12-07

Decision:

Fix migration infrastructure before expanding modules.

Status:

✅ Accepted

Reason:

Database evolution must be reliable before adding features.

Outcome:

- HostelDbContextFactory introduced
- Migration workflow stabilized
- Database schema completed

---

# ADR-011

Date: 2026-12-08

Decision:

Maintain project documentation as first-class assets.

Status:

✅ Accepted

Core Documents:

- AI_CONTEXT.md
- PROJECT_STATUS.md
- ARCHITECTURE.md
- SPRINT_HISTORY.md

Reason:

Reduce onboarding time.

Improve consistency.

Preserve project knowledge.

---

# ADR-012

Date: 2026-12-08

Decision:

Use AI_CONTEXT.md as the primary AI guidance document.

Status:

✅ Accepted

Reason:

Provides:

- Engineering Rules
- Documentation Rules
- GitHub Discipline
- Sprint Discipline
- Product Roadmap

Priority Order:

1. AI_CONTEXT.md
2. PROJECT_STATUS.md
3. ARCHITECTURE.md
4. SPRINT_HISTORY.md

---

# ADR-013

Date: 2026-12-08

Decision:

Develop Maa Chhatralaya ERP as a future SaaS platform.

Status:

✅ Accepted

Current Phase:

Phase 1

Future Phases:

- Enterprise Features
- SaaS Platform
- DevOps
- Frontend
- Mobile

Reason:

Long-term commercial viability.

---

# Future ADR Template

## ADR-XXX

Date:

YYYY-MM-DD

Decision:

<Decision Title>

Status:

✅ Accepted

or

❌ Rejected

Reason:

Why this decision was made.

Alternatives Considered:

List all alternatives.

Impact:

How this affects the project.

## Decision

Date: 2026-12-09

Title:
Existing Tenant Subscription Rollout

Decision:

Existing tenants will be migrated as:

Status = UNASSIGNED
PlanId = NULL

Reason:

Avoid accidental downgrades.
Avoid free Enterprise entitlement.
Preserve operational continuity.

Outcome:

SUPER_ADMIN assigns plans manually.
Quota enforcement begins only after assignment.

## Decision

Title:
Trial Default Duration

Decision:

30 days

Reason:

Hostel onboarding requires sufficient evaluation time.

## Decision

Date: 2026-12-10

Title:
Authentication Endpoint Rate Limiting

Decision:
Extend the existing in-memory, per-IP fixed-window policies to the refresh
endpoint. Make policy limits configurable and return structured HTTP 429
responses with Retry-After.

Reason:
Protect refresh requests while reusing the existing API rate-limiting
architecture without introducing new infrastructure.

Impact:
Limits apply independently per API instance. Clients sharing an IP share
the applicable limit; trusted proxy configuration is required for correct
client-IP resolution.

Commit: 57202e2

## Decision

Date: 2026-12-10

Title: Session Revocation and Claim Enforcement

Decision:
Revoke a user's active sessions and refresh tokens atomically when the role changes, and require a valid session claim on authenticated JWTs. Same-role assignments do not revoke sessions.

Impact:
Existing session-less JWTs are rejected. Login and refresh issuance use session-backed tokens; clients must clear stale bearer headers before reauthentication.

## Decision

Date: 2026-12-10

Title: Bed Allocation Concurrency - Phase 1

Decision:
Use existing unit-of-work transactions and PostgreSQL row locks in student, bed, then existing-allocation order. Commit allocation, occupancy, and audit changes together.

Impact:
No schema or index changes were introduced. Protection depends on writers using the lock protocol; database uniqueness constraints and existing-data review remain a separate phase.

## Decision

Date: 2026-12-10

Title: Authorization Chapter Closure

Decision:
Apply explicit controller role policies across Student, Hostel, Bed Allocation, Bed, Room, Attendance, Visitor, Complaint, Inventory, User, and Notification controllers, while preserving tenant-scoped application data access.

Impact:
The controller authorization baseline is closed for the identified modules. Notification recipient ownership and broader tenant-isolation review remain separate data-integrity and security tasks.

## Decision

Date: 2026-12-10

Title: Postmark Production Email and Worker Controls

Decision:
Use provider-specific startup validation for Production email configuration and allow reminder workers to be disabled through `BackgroundWorkers__Enabled`.

Impact:
Production startup fails safely when required Postmark configuration is invalid. Worker failures are isolated, and workers can be stopped for controlled drills or recovery while isolated from normal application traffic.

## Decision

Date: 2026-12-10

Title: Restore Drill and Monitoring Evidence

Decision:
Treat the restore drill and monitoring signal implementation as completed work, while keeping Grafana Cloud provisioning, dashboard deployment, staging validation, and backup automation as operational readiness tasks.

Impact:
Documentation distinguishes implemented telemetry and verified recovery evidence from not-yet-deployed infrastructure. Restore measurements are retained by the operational evidence process rather than invented in source documentation.