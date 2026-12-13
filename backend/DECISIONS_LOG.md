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

## Decision

Date: 2026-12-11

Title: Standardize JWT Tenant and Role Claims

Decision:
Standardize JWT claims on `tenantId` and `roleId`, while retaining a controlled legacy-claim fallback for compatible existing tokens.

Impact:
Tenant and role authorization checks use a consistent claim contract. Legacy tokens remain temporarily compatible while claim alignment removes ambiguity.

## Decision

Date: 2026-12-11

Title: Notification Recipient Tenant Ownership

Decision:
Notification recipients must belong to the same tenant as the notification operation. Cross-tenant recipient references are rejected.

Impact:
Notification creation and worker-generated notifications preserve tenant ownership and prevent cross-tenant recipient use.

## Decision

Date: 2026-12-11

Title: ADMIN as Tenant Notification Role

Decision:
Select `ADMIN` as the tenant-level notification role for notification authorization and routing decisions.

Impact:
Tenant notification operations have an explicit role boundary alongside `SUPER_ADMIN`, `WARDEN`, and existing notification roles.

## Decision

Date: 2026-12-11

Title: Gitleaks False-Positive Governance

Decision:
Handle verified Gitleaks false-positive findings through fingerprints recorded in `.gitleaksignore`.

Impact:
Legitimate findings continue to be blocked while confirmed false positives are excluded consistently and auditable per fingerprint.

## Decision

Date: 2026-12-12

Title: Tenant Execution and Reminder Claims

Decision:
Use a dedicated tenant execution context and fail-closed EF query filters for the selected business entities. Reminder workers enumerate active tenants and create a separate tenant scope for each; they do not use a global tenant bypass. Fee-due and promise-to-pay reminders conditionally claim eligible rows and create notifications in the same tenant transaction.

Impact:
Notification recipient validation remains mandatory. PostgreSQL application-table RLS is a separate phase, and older worker instances must not be assumed to follow the claim protocol.

## Decision

Date: 2026-12-12

Title: Consolidate Token Service and Design-Time Factory

Decision:
Retain the registered Application JWT token service and a single design-time DbContext factory. EF design-time operations require an explicitly configured `ConnectionStrings__MigrationConnection`.

Impact:
The duplicate implementations are removed locally. Runtime database configuration is unchanged, and EF tooling fails explicitly when the migration connection is missing.

## Decision

Date: 2026-12-12

Title: Remove Empty CI Workflow Placeholders

Decision:
Remove the empty backend-build, frontend-build and test workflow placeholders while preserving the existing PR validation workflow.

Impact:
The cleanup is local until shipped. It does not add main-push validation; GitHub checks and branch-protection dependencies require verification during the approved release process.

## Decision

Date: 2026-12-12

Title: Tenant Configurable Business Identifier System

Status: Approved For Future Implementation

Priority: Sprint-2 Candidate

Decision:
- Every tenant (hostel) will have independent business identifier numbering.
- Internal database primary keys remain unchanged.
- Business identifiers are human-readable references only.
- Hostel owners should be allowed to configure prefixes.
- The default format should be prefix plus sequential number, for example `MCH-000001` and `MCH-000002`.
- Uniqueness should be enforced per tenant.
- Future support may include templates such as `{PREFIX}-{YEAR}-{SEQ}`.

The design has been reviewed and accepted. Implementation is intentionally deferred until Student and related business workflows are more mature. Avoid premature implementation and revisit this decision during Sprint-2 planning.

## Decision

Date: 2026-12-12

Title: Generic Business Identifier Foundation

Status: Implemented

Scope: Foundation Only

Implemented:
- IdentifierType
- NumberSeries
- Generator
- Repository
- Migration
- Tests

Deferred at foundation completion:
- Student Integration
- Employee Integration
- Complaint Integration
- Visitor Integration
- Invoice Integration
- Receipt Integration

StudentCode and Staff EmployeeCode generation integrations and `POST /api/staff` have since been implemented. A guarded, one-time Development operation provisions missing Employee series for existing tenants from each tenant's Student prefix; tenants without a Student series are reported and skipped. Automatic provisioning for new tenants, Employee settings, and Complaint, Visitor, Invoice, and Receipt integrations remain deferred.

## Decision

Date: 2026-12-12

Title: Student Identifier Settings Module

Status: Approved For Sprint-2

Design: Reviewed

Rules:
- Existing StudentCodes never change.
- Prefix changes affect future students only.
- Access is limited to ADMIN and SUPER_ADMIN.
- Audit logging is required.
- Tenant is derived from the authenticated context.

## Decision

Date: 2026-12-13

Title: Student Identifier Search

Decision:
- Student identifier search uses tenant-scoped, case-insensitive exact matching.
- Foreign and missing StudentCodes return the same 404 response.

Impact:
StudentCode generation, storage, settings and search are implemented. The case-sensitive database uniqueness constraint does not prevent case-only duplicates; the search reports an error rather than selecting an arbitrary match. The earlier Student integration and settings deferrals are superseded for this workstream.

## Decision

Date: 2026-12-13

Title: Student Admission Relationship Consistency

Decision:
- Student creation requires the selected Room to belong to the selected Branch and the selected Bed to belong to the selected Room.
- Mismatched same-tenant references are rejected with a business-rule error; existing tenant-scoped not-found behavior for missing or foreign references is preserved.
- Bed allocation remains a separate operation after Student creation.
- The Student transfer operation changes BranchId, RoomId, and BedId together with source release, destination allocation, occupancy, and audit logging in one tenant transaction. StudentCode, TenantId, and CreatedAt remain unchanged; existing allocation history is retained. `POST /api/students/{id}/transfer` exposes the service to the approved `SUPER_ADMIN`, `ADMIN`, and `WARDEN` roles and returns old/new placement captured inside the transaction, only after commit. No separate history table is included.
- `GET /api/students/{id}/allocation-history` exposes existing active and released allocations to `SUPER_ADMIN` and `ADMIN` within the authenticated tenant. Current location references enrich the timeline; missing or foreign references yield nullable details without dropping records. This is allocation history, not a historical placement snapshot or a guaranteed transfer-only ledger.

Impact:
The admission service prevents inconsistent Branch → Room → Bed references without changing the schema or adding an admission feature. Focused integration regression cases cover both mismatched-parent cases.

## Decision

Date: 2026-12-13

Title: Development Student Admission Validation

Decision:
- Validate the Student Identifier and admission workflow only against the isolated Development database.
- Treat the applied `AddNumberSeriesConfigurationVersion` migration, generated StudentCode, Student record, BedAllocation, and Bed occupancy as verified for that database only.

Impact:
The live workflow completed for Student 2 (`MCH-STU-000002`) using Bed 2 (`A2`). This does not establish schema or workflow readiness in Staging or Production.

## Decision

Date: 2026-12-13

Title: Staff and Employee Identifier Design

Status: APPROVED

Decision:
- Staff and User are separate domain concepts; a staff member may exist without a login account.
- EmployeeCode format is `{TenantPrefix}-EMP-{Sequence}`.
- EmployeeCode maximum length is 44 characters.
- `POST /api/staff` is restricted to the existing `SUPER_ADMIN` and `ADMIN` roles; TenantId comes from the authenticated context.
- `GET /api/staff` uses the same approved roles and returns only the authenticated tenant's staff, with no cross-tenant SUPER_ADMIN bypass or pagination.
- Staff has one optional current BranchId; existing records remain valid and unassigned. A composite tenant/branch foreign key prevents foreign-tenant assignment, and Staff creation checks branch existence within its tenant.
- Branch transfers are deferred; future branch changes must preserve EmployeeCode. No assignment history or automatic assignment is included in this foundation.

Impact:
The Staff application creation service and `POST /api/staff` generate and store EmployeeCode through the existing Employee NumberSeries and generator, within the tenant transaction. Missing Employee series for existing tenants can be provisioned through a guarded, one-time Development command using each tenant's Student prefix; this does not add automatic provisioning for new tenants or Employee settings. Employee backfill is not included. The earlier 30-character Staff data-design specification is superseded by this approved 44-character limit. The employee backfill source remains unknown and requires separate investigation.