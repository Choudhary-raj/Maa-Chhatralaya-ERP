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

StudentCode and Staff EmployeeCode generation integrations, `POST /api/staff`, and tenant-scoped `GET /api/staff` have since been implemented and validated. A guarded, one-time Development operation provisions missing Employee series for existing tenants from each tenant's Student prefix; tenants without a Student series are reported and skipped. Verified EmployeeCode generation produced `MCH-EMP-000001`, `MCH-EMP-000002`, and `MCH-EMP-000003`. Automatic provisioning for new tenants, Employee settings, and Complaint, Visitor, Invoice, and Receipt integrations remain deferred.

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
- Student transfers, including cross-branch transfers, are allowed. StudentCode is permanent; Branch/Room/Bed must move atomically.
- The Student transfer operation changes BranchId, RoomId, and BedId together with source release, destination allocation, occupancy, and audit logging in one tenant transaction. StudentCode, TenantId, and CreatedAt remain unchanged; existing allocation history is retained. `POST /api/students/{id}/transfer` exposes the service to the approved `SUPER_ADMIN`, `ADMIN`, and `WARDEN` roles and returns old/new placement captured inside the transaction, only after commit. No separate history table is included.
- `GET /api/students/{id}/allocation-history` exposes existing active and released allocations to `SUPER_ADMIN` and `ADMIN` within the authenticated tenant. Current location references enrich the timeline; missing or foreign references yield nullable details without dropping records. This is allocation history, not a historical placement snapshot or a guaranteed transfer-only ledger.

Impact:
The admission service prevents inconsistent Branch → Room → Bed references without changing the schema or adding an admission feature. Focused integration regression cases cover both mismatched-parent cases.

Completed and validated on the 13-Dec-2026 workstream: Student Transfer Foundation, Student Transfer API, and Student Allocation History API. Successful transfer preserves StudentCode and allocation history. Existing BedAllocation records are the current placement-history foundation; no StudentTransferHistory table is included.

Validated evidence: Release build passed with 0 warnings/errors; the combined focused package passed 91/91 tests, following overlapping 70/70 and 57/57 Student milestones. The user reported successful Student Transfer Swagger validation and explicitly confirmed Student Allocation History Swagger validation; these checks were not independently rerun during documentation updates.

Future Backlog: richer Student transfer history and additional ownership/operational workflows. Existing allocation history is not a guaranteed transfer-only ledger or a historical location snapshot.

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

Status: APPROVED; Staff Foundation, EmployeeCode Platform/provisioning, Create/Read APIs, and Staff Branch Foundation implemented and validated.

Decision:
- Staff and User are separate domain concepts; a staff member may exist without a login account.
- EmployeeCode format is `{TenantPrefix}-EMP-{Sequence}`.
- EmployeeCode maximum length is 44 characters.
- `POST /api/staff` is restricted to the existing `SUPER_ADMIN` and `ADMIN` roles; TenantId comes from the authenticated context.
- `GET /api/staff` uses the same approved roles and returns only the authenticated tenant's staff, with no cross-tenant SUPER_ADMIN bypass or pagination.
- Staff has one optional current BranchId; existing records remain valid and unassigned. A composite tenant/branch foreign key prevents foreign-tenant assignment, and Staff creation checks branch existence within its tenant.
- Staff transfers are allowed as future work; future branch changes must preserve EmployeeCode. No assignment history, transfer API, or automatic assignment is included in this foundation.

Impact:
The Staff application creation service and `POST /api/staff` generate and store EmployeeCode through the existing Employee NumberSeries and generator, within the tenant transaction. Missing Employee series for existing tenants can be provisioned through a guarded, one-time Development command using each tenant's Student prefix; this does not add automatic provisioning for new tenants or Employee settings. Employee backfill is not included. The earlier 30-character Staff data-design specification is superseded by this approved 44-character limit. The employee backfill source remains unknown and requires separate investigation.

Validated: EmployeeCodes `MCH-EMP-000001`, `MCH-EMP-000002`, and `MCH-EMP-000003`; tenant-scoped Create/Read behavior; and user-reported successful Staff Create/Read Swagger checks. `AddStaffFoundation` was applied and verified only in the isolated Development database.

Deferred: `20261213163608_AddStaffBranchAssignment` rollout; the migration is generated and tested in disposable PostgreSQL, not applied to a persistent database.

Future Backlog: Staff transfer API, Staff transfer history, and additional ownership/operational workflows.

## Decision

Date: 2026-12-14

Title: Staff Branch Assignment Workflow

Decision:
- ADMIN and SUPER_ADMIN may create Staff with an optional same-tenant BranchId and edit FullName and BranchId through `PUT /api/staff/{id}`. Null or omitted BranchId clears the assignment.
- Staff responses include BranchId, BranchCode, and BranchName. Branch-filtered Staff reads remain tenant-scoped; foreign or missing branch filters return an empty list.
- EmployeeCode, TenantId, and CreatedAt remain unchanged. This is a current assignment update, not assignment history or a dedicated transfer endpoint.

Impact: No new migration or schema change. The existing Staff Branch migration was applied to the isolated Development database; other environments require separately approved rollout.

## Decision

Date: 2026-12-14

Title: Staff Deactivation

Decision:
- Staff has an IsActive status; existing and new Staff default to active. ADMIN and SUPER_ADMIN may deactivate Staff in their tenant using `PATCH /api/staff/{id}/deactivate`. Repeated deactivation succeeds without another audit event.
- Deactivation preserves EmployeeCode, current BranchId and the Staff record. The current record remains visible in unfiltered and inactive-filtered lists; this does not add a separate assignment history.
- Inactive Staff may have their name edited or current branch retained or cleared, but cannot receive a new branch assignment. The repository enforces this at the update boundary to cover concurrent deactivation.
- `GET /api/staff` returns all statuses by default; `isActive=true` or `isActive=false` filters active or inactive records. Branch filtering can be combined with status.

Impact: `AddStaffDeactivation` adds the status column. On 14-Dec-2026 it was applied and verified in the isolated Development database; other environments remain unverified.

## Decision

Title: Checkout Before Student Deactivation

Decision:
- An active bed allocation prevents Student deactivation; the existing checkout workflow must be completed first.
- Deactivation does not automatically release allocations or alter bed occupancy. Tenant-scoped locking coordinates deactivation with allocation, and the status change and audit entry commit together.

Impact: No schema change or new migration. Existing allocation history is retained.

## Decision

Date: 2026-12-14

Title: Student Reactivation

Decision:
- ADMIN and SUPER_ADMIN may reactivate an inactive Student within their authenticated tenant. Reactivating an already active Student succeeds without an additional audit entry.
- Reactivation changes only IsActive. StudentCode, placement references, allocation history and occupancy remain unchanged; no bed is automatically allocated and no transfer occurs.
- Use the existing tenant-scoped Student row lock and transaction to commit the status change and audit entry together. Missing and foreign Students return 404.

Impact: No schema change or new migration. A separate allocation remains necessary when a bed is required.

## Decision

Date: 2026-12-14

Title: FIFO Payment Allocation Foundation

Decision:
- Allocate new payments to Payable assignments by EffectiveFrom, then assignment ID. Payable status, not IsActive, determines eligibility; partial and multi-assignment allocations are supported.
- Preserve existing assignments and historical payments. Legacy assignments start as Unknown and historical payments remain unallocated; neither is automatically reconciled. New assignments default to Payable, and a version marker distinguishes newly processed payments even when fully unallocated.
- Accept any payment excess as unallocated. Payment, allocation records and the collection audit commit together under the tenant-scoped Student row lock.

Impact at the time of this decision: An additive migration is generated but has not been applied to a persistent database. Reconciliation, assignment status management, balance transfer, and allocation-aware reports and dashboard were separate work.

## Decision

Date: 2026-12-14

Title: Unified Allocation-Based Balances

Decision:
- Calculate outstanding for Payable assignments as assigned amount less their allocations; include inactive Payable assignments. Unknown, Waived, WrittenOff and Cancelled assignments do not contribute to outstanding.
- Share the calculation across ledger, outstanding dashboard, defaulter report and the allocation arithmetic. Count distinct students with positive outstanding as defaulters.
- Separately expose gross Unknown assignment amounts and counts, version-1 unallocated credit, and legacy payment amounts. Do not infer legacy allocations or label legacy payments as usable credit. Unknown-only students are excluded from defaulter rows.
- Reject over-allocation and inconsistent allocation links. Preserve historical records and the existing transfer workflow.

Impact: Reported balance values and dashboard recovery percentage change; gross payment totals remain gross. The allocation-based balance is not verified total debt while reconciliation remains outstanding. No new schema or migration is introduced.

## Decision

Date: 2026-12-14

Title: Branch Financial Ownership Foundation

Decision:
- Require an explicit active same-tenant BranchId for each new fee assignment and create its original ownership record atomically with the assignment and audit. The financial owner is independent of Student placement.
- Do not infer or backfill ownership for existing assignments. Preserve assignment history and FIFO allocation.
- At this foundation milestone, defer financial transfer execution, approval and validation. The subsequent decision implements them with permission-based approval.

Impact: Fee-assignment clients must supply BranchId. The additive ownership migration has been tested only in disposable PostgreSQL databases and requires a separately approved persistent rollout.

## Decision

Date: 2026-12-14

Title: Full Balance Transfer Ledger and Delegable Approval

Decision:
- Transfer the full allocation-based Payable outstanding independently of Student placement. Reject mixed current owners, unattributed Payable outstanding, zero balances and stale previews; never infer historical ownership or change the original assignments or allocations.
- Record a transfer header and per-assignment lines atomically with the audit. Derive current ownership by replaying lines over original ownership. Use tenant-scoped Student locking and idempotency keys to coordinate current writers and retries.
- Require the `finance.balance-transfer` permission for preview and execution, rather than a role-name check. Seed existing global ADMIN and SUPER_ADMIN system roles; support tenant-scoped grants for future delegation without adding a permission-management API.

Impact at this milestone: The additive migration is validated only in disposable PostgreSQL databases. Persistent rollout, permission provisioning for roles created after migration, branch financial reports and legacy reconciliation required separate work.

## Decision

Date: 2026-12-14

Title: Financial Reporting Integrity

Decision:
- Report current Payable outstanding once per assignment under its replayed financial owner; disclose unattributed outstanding separately. Keep Unknown assignment amounts, historical payments and unallocated credit separate and do not infer their branch ownership.
- Read balances and ownership in one repeatable-read snapshot. Do not treat transfer lines as new balances or collections; defer a separate transfer-history report.
- Require the delegable `finance.reporting.read` permission for the ledger, financial dashboard, fee collection, defaulters and branch snapshot. Seed existing global ADMIN and SUPER_ADMIN system roles; leave other report endpoints on their existing authorization.

Impact: ACCOUNTANT no longer has default ledger access, and ADMIN gains dashboard summary access, including nonfinancial summary metrics. The data-only grant migration has not been applied to a persistent database. Existing gross collection totals are retained, with legacy and Unknown amounts separately disclosed.

## Decision

Date: 2026-12-14

Title: RBAC Administration Foundation

Decision:
- Permissions are the authorization unit and roles collect grants. SUPER_ADMIN creates global definitions; an explicit option bootstraps the creating SUPER_ADMIN's tenant grant. Tenant managers can clone immutable shared roles and manage custom roles only within their own current permission authority.
- Users retain one role. Only an active global system ADMIN counts for the last-administrator safeguard. Administrator-free tenants are temporarily permitted; a system SUPER_ADMIN may bootstrap the first active ADMIN in another tenant, subject to the target role's effective permissions and target quota.
- Audit role and grant changes transactionally. Use tenant locks for administration, including deterministic two-tenant locking for bootstrap. Restrict runtime writes with tenant-scoped PostgreSQL policies; permit DELETE only on tenant custom-role grants, not shared grants.

Impact: Custom-role JWTs cannot impersonate reserved system roles. Existing role-gated business endpoints remain unchanged and effective-permission views do not describe that legacy access. The additive migration requires a separately approved rollout, and transaction tenant context is not protection against a compromised runtime credential.

## Decision

Date: 2026-12-14

Title: Hostel Name Uniqueness Within a Tenant

Decision:
- Within a tenant, hostel names are compared after trimming leading and trailing spaces, normalizing consecutive spaces, and ignoring case. For example, "Maa Chhatralaya", "maa chhatralaya" and "MAA CHHATRALAYA" are identical.
- Active and inactive hostels both participate in uniqueness checks. Inactive hostels reserve their names unless explicitly deleted through a future deletion workflow.
- Duplicate names are allowed only across different tenants.

Impact at initial approval: enforcement was not yet implemented. Existing Development data contains one conflict, recorded in PROJECT_STATUS.md. The later APPROVED Hostel Name Normalization decision below resolves the whitespace scope. Persistent migration rollout still requires an approved resolution for existing duplicates; no deletion workflow exists.

## Decision

Date: 2026-12-14

Title: Team Role Definitions

Decision:
- Project Instructions take precedence for team-role definitions.
- Raj: Product Owner and Final Decision Maker.
- Guruji: Product Advisor, Architect, and Prioritization Guide.
- GitHub Copilot: Primary Implementation Agent.
- Claude: Secondary Architect, Reviewer, Analyst, and Documentation Assistant. Claude is not the final decision maker.

Impact: Role wording follows Project Instructions. Product decisions require the Product Owner's approval.

Update 2026-12-17 (dated clarification approved by Raj; the decision above is preserved as history): under the Guruji-Raj Continuity Protocol (`AI_CONTEXT.md`):
- Raj remains Product Owner and Final Decision Maker.
- Guruji: Chief Architect, Product Strategist, Security Advisor and Mentor.
- Claude: analysis and architecture reviewer and documentation advisor; Claude may implement bounded tasks within Raj-approved scope.
- GitHub Copilot: implementation when needed.
- "Claude First, Copilot Later" is the default resource-saving workflow.
- Approved workflow: Verify → Implement → Build → Test → Validate → Close. Evidence decides completion. Permission-first development and tenant isolation are mandatory. Historical decisions are preserved.

## Decision

Date: 2026-12-14

Title: Permission-First Authorization Principles

Decision:
- Permissions are the primary authorization unit; roles are collections of permissions.
- Authority is granted through permissions, not role names. Role names are templates, not sources of authority.
- All ERP modules should move toward permission-based authorization, and business actions should be permission-gated whenever practical.

Impact: This consolidates the principles behind the RBAC Administration Foundation decision without changing it. Existing role-gated endpoints, such as the Hostel controller, remain unchanged until separately approved work migrates them.

## APPROVED Decision

Date: 2026-12-14

Title: ERP Organizational Hierarchy

Approved by: Raj, Product Owner

Decision:
- The approved hierarchy is Tenant → Hostel → Branch → Wing (Future) → Floor (Future) → Room → Bed → Student.
- Hostel is the parent organizational unit within a Tenant.
- Branch is a child operational location within a Hostel.
- Wing and Floor are future hierarchy levels; Room, Bed, and Student follow them in the target hierarchy.

Impact: This records the approved target hierarchy only. Documentation does not change the current database schema, application logic, or implementation status.

## APPROVED Decision

Date: 2026-12-14

Title: Hostel Name Normalization

Approved by: Raj, Product Owner

Decision:
- Trim leading and trailing whitespace, collapse each run of whitespace to one space, and compare names without regard to case.
- Enforce uniqueness across all hostels within the same Tenant, including inactive hostels. Names may be reused across different Tenants.

Impact: This clarifies and supersedes the earlier open question about whitespace categories in the Hostel Name Uniqueness decision. The database constraint must use normalization semantics consistent with the application.

## APPROVED Decision

Date: 2026-12-14

Title: Hostel-to-Branch Foundation and Cross-Hostel Workflows

Approved by: Raj, Product Owner

Decision:
- A Hostel must exist before a Branch can be created; Branch is a child operational location of its Hostel.
- The approved Development mapping is Maa Chhatralaya Main Hostel → Main Branch.
- Student transfers between Hostels are allowed while preserving Tenant isolation.
- Balance transfers between Hostels are allowed only within the same Tenant. The full audit trail must record the source Branch and destination Branch.
- Deactivating a Hostel automatically deactivates its child Branches. Historical data is preserved, and future reactivation is allowed.

Impact: These decisions define target behavior. Their documentation does not implement the Hostel-to-Branch relationship, transfer behavior, or deactivation propagation, and does not change the database or application.

Update 2026-12-16: Hostel deactivation, and therefore its automatic deactivation of child Branches, is now blocked while any Branch of the Hostel has active Wings or Floors; see 'Branch and Hostel Lifecycle Protection for Active Wings/Floors' (2026-12-16). The text above is preserved as history.

## APPROVED Decision

Date: 2026-12-14

Title: Hostel Reactivation and Branch Lifecycle Policy

Approved by: Raj, Product Owner

Decision:
- A Branch is created only with a `HostelId` that belongs to the caller's Tenant and refers to an active Hostel.
- Deactivating a Hostel deactivates all of its active child Branches. Historical data (students, rooms, beds, allocations, financial records) is preserved.
- Reactivating a Hostel reactivates only the Hostel. Its Branches remain inactive until each is manually reactivated.

Impact: This resolves the open question of whether Hostel reactivation propagates to Branches. It supplements, and does not replace, the Hostel-to-Branch Foundation and Cross-Hostel Workflows decision. Branch creation validation and the deactivation cascade are implemented (see `PROJECT_STATUS.md`, Hostel → Branch Foundation Phase 2). Hostel reactivation and manual Branch reactivation are not yet implemented.

Update 2026-12-16: "Deactivating a Hostel deactivates all of its active child Branches" now applies only when no Branch of the Hostel has active Wings or Floors; otherwise Hostel deactivation is blocked with HTTP 409. See 'Branch and Hostel Lifecycle Protection for Active Wings/Floors' (2026-12-16). The text above is preserved as history.

## APPROVED Decision

Date: 2026-12-15

Title: Main Branch Identity

Approved by: Raj, Product Owner

Decision:
- Each Hostel has exactly one Main Branch, designated permanently.
- The Main Branch may be renamed but cannot be moved to another Hostel.
- A newly created Main Branch uses the name `Main Branch` and code `MAIN`.
- The designation is independent of the branch name and code.
- A system-created Main Branch is exempt from Branch quota calculations; user-created additional Branches consume the quota.
- Manual deactivation of an active Main Branch is allowed only when another active Branch exists in the same Hostel. Hostel cascade deactivation bypasses this manual guard.

Impact: Phases 3A, 3B, and 3D add persistent designation, at-most-one-per-Hostel enforcement, database protection against demotion or reassignment, transactional Main Branch creation for application-created Hostels, and the manual deactivation guard. Main Branches are excluded from Branch quota calculations. Existing Hostel mapping and persistent database rollout remain incomplete.

Update 2026-12-16: Hostel cascade deactivation still bypasses the manual Main Branch guard, but it no longer bypasses the active Wing/Floor check: Hostel deactivation is blocked while any of its Branches has active Wings or Floors. See 'Branch and Hostel Lifecycle Protection for Active Wings/Floors' (2026-12-16). The text above is preserved as history.

Date: 2026-12-15

Title: Tenant-Scoped HostelCode Uniqueness

Approved by: Raj, Product Owner

Decision:
- HostelCode must be unique within a Tenant, including inactive Hostels.
- Branch 1 with code `MAIN` is a legacy exception.
- Future auto-created Main Branches use code `HOSTELCODE-MAIN`.
- Existing records must never be re-pointed.

Implementation:
- Application create and update validation checks for a duplicate HostelCode within the same Tenant and excludes the current Hostel during update.
- Database enforcement uses a unique index on `(TenantId, HostelCode)`, including inactive Hostels.
- The migration must not be applied until existing duplicate HostelCodes have been resolved through an approved process.
- New auto-created Main Branches use `${HostelCode}-MAIN`; existing branch codes are never rewritten, and Branch 1 with code `MAIN` remains the legacy exception.
- HostelCode is limited to 45 characters so the generated code fits the existing 50-character BranchCode column. Longer values are rejected on create and update.
- Migration `20261215175111_LimitHostelCodeForMainBranchCode` changes only the HostelCode column length and preserves its existing nullability. It has not been applied to Development.

## APPROVED Decision

Date: 2026-12-15

Title: Existing Branch Mapping and Main Branch Provisioning

Approved by: Raj, Product Owner

Decision:
- Link existing Branches to their Hostels and create a Main Branch only where one is missing.
- Existing records must never be re-pointed.
- Branch 1 code `MAIN` remains a legacy exception.
- New Main Branches use `HOSTELCODE-MAIN`.
- HostelCode is unique within a Tenant.

Impact: This records the approved decisions summarized on 2026-12-15 without changing any earlier decision. For new auto-created Main Branches, the `HOSTELCODE-MAIN` code applies in place of the `MAIN` default named in the Main Branch Identity decision, as already recorded in Tenant-Scoped HostelCode Uniqueness. Implementation status: tenant-scoped, transactional, idempotent provisioning is implemented locally (an inactive Hostel gets an inactive Main Branch). No mapping has run, and no migration has been applied to Development.

## APPROVED Decision

Date: 2026-12-16

Title: Development Dummy Data and Deletion of Duplicate HostelId 1

Approved by: Raj, Product Owner

Decision:
- The current Development database (`maa_chhatralaya_ef_development`) contains dummy/test data only and is not production business data.
- HostelId 1 (inactive, HostelCode `string`) may be deleted. The earlier rename strategy is no longer required.
- Goal: remove the duplicate HostelCode blocker for the HostelCode uniqueness rollout.

Implementation (verified): HostelId 1 was deleted from `maa_chhatralaya_ef_development` in one guarded transaction after read-only checks found no dependent rows. Backups were created first and stored outside the repository. Hostels now holds HostelId 2 and HostelId 3, and duplicate HostelCode checks return zero rows.

Impact: This supersedes the 2026-12-14 rename of HostelId 1 recorded in `PROJECT_STATUS.md`; that history is preserved. It does not change the Tenant-Scoped HostelCode Uniqueness decision, and `20261215170026_AddHostelCodeUniqueness` is still not applied; applying it needs separate approval. The dummy-data statement applies only to `maa_chhatralaya_ef_development`; other databases were not checked. No code, migration or schema changed.

## APPROVED Decision

Date: 2026-12-16

Title: Hostel → Branch Development Rollout (Migrations and Main Branch Mapping)

Approved by: Raj, Product Owner

Decision:
- Delete dummy HostelId 2 (active, HostelCode `string`) from Development before rollout, as it has no dependent rows. The Main Branch for Hostel 2 proposed in the first mapping draft is no longer required.
- Apply the four Hostel → Branch and HostelCode migrations to Development (`maa_chhatralaya_ef_development`) in order: `20261214181747_AddHostelBranchFoundation`, `20261215141408_AddMainBranchIdentity`, `20261215170026_AddHostelCodeUniqueness`, `20261215175111_LimitHostelCodeForMainBranchCode`.
- Map Branch 1 to Hostel 3 (`MCMH001`) as its Main Branch (`IsMainBranch = true`). Branch 1 keeps code `MAIN` as the approved legacy exception.

Implementation (verified): HostelId 2 was deleted in one guarded single-row delete after backups, and that backup set passed a restore test in scratch databases. The migrations were applied one at a time without error, taking `__EFMigrationsHistory` from 35 to 39 rows. The mapping ran as one guarded UPDATE in one transaction after a rolled-back dry run; all post-checks passed and no Branch is unmapped. The row counts of all 33 tables were unchanged by the migrations and the mapping.

Impact: Development only; it holds dummy/test data. Staging and Production are not deployed, and other databases are unchanged. No history was re-pointed. The Main Branch trigger makes Branch 1's Main Branch identity permanent: undoing it needs the trigger temporarily disabled or a backup restore. This completes the Development part of the Existing Branch Mapping and Main Branch Provisioning decision. The "not applied" status statements in earlier entries are kept as history and are superseded for Development by this entry. No code changed.

## APPROVED Decision

Date: 2026-12-16

Title: Hostel and Branch Reactivation Implementation

Approved by: Raj, Product Owner

Decision:
- Role gate: Hostel and Branch reactivation are restricted to SUPER_ADMIN and ADMIN, the same gate as deactivation. Migrating these endpoints to permission codes is a separate future stream.
- A non-main Branch may be reactivated even if the Main Branch of its Hostel is inactive.
- A legacy Branch with `HostelId` NULL may be reactivated; no parent Hostel check applies to it.
- `BranchResponse` includes a nullable `HostelId`.

Implementation:
- `PATCH /api/Hostel/{id}/reactivate`: one transaction with the Hostel row locked, tenant-scoped and idempotent (an already active Hostel returns 200 without an audit entry). A Hostel `Reactivate` audit entry is written only when the state changes; its message records how many child Branches remain inactive. Child Branches, including the Main Branch, are not reactivated. An unknown or other-tenant Hostel returns 404.
- `PATCH /api/Branch/{id}/reactivate`: one transaction with lock order Hostel → Branch (the same as deactivation), tenant-scoped and idempotent, with a Branch `Reactivate` audit entry only when the state changes. It is rejected with 409 "Hostel is inactive." only when the Branch has a `HostelId` and that Hostel is inactive. There is no "another active Branch" condition (that guard remains for deactivation only) and no quota check. A Main Branch or a non-main Branch can be reactivated whether or not the Main Branch is active.
- `BranchResponse.HostelId` is returned by `GET /api/Branch` and `GET /api/Branch/{id}` (null for legacy Branches).
- `BusinessRuleException` maps to HTTP 409 and `NotFoundException` to HTTP 404.
- Only `IsActive` changes; Main Branch identity (`IsMainBranch`, `HostelId`, the database trigger and constraints) is untouched. No migration, schema or model-snapshot change. Existing deactivation behaviour is unchanged.
- Validation: Release build 0 warnings/0 errors; full integration suite 533/533 (499 baseline + 34 new test cases) covering tenant isolation, authorization, idempotency, Main Branch and legacy-Branch scenarios, the quota-limit case, the read model and concurrency (no deadlock, timeout or 500; no active Branch under an inactive Hostel; a double reactivate writes exactly one audit row). Tests ran on disposable databases only; Development was not touched.
- Committed locally as `b1807fc` on `feature/hostel-branch-reactivation`; not pushed, merged or deployed.

Impact: This implements, and does not replace, the 2026-12-14 Hostel Reactivation and Branch Lifecycle Policy (reactivating a Hostel reactivates only the Hostel; Branches are reactivated manually). The "not yet implemented" statement in that entry is kept as history and is superseded by this entry. As a consequence of the policy, an active Hostel can have an inactive Main Branch until an admin reactivates it; this is an expected state.

## APPROVED Decision

Date: 2026-12-16

Title: Wing and Floor Optional Hierarchy Levels

Approved by: Raj, Product Owner

Decision:
- Wing and Floor are OPTIONAL levels between Branch and Room. Supported structures: (1) Branch → Room; (2) Branch → Floor → Room; (3) Branch → Wing → Floor → Room. This supersedes the earlier hierarchy wording that listed Wing and Floor as future required levels (Tenant → Hostel → Branch → Wing (Future) → Floor (Future) → Room → Bed → Student); the rest of the hierarchy is unchanged.
- D1: a Branch may mix Rooms directly under it with Rooms on Floors; reports show an explicit 'No floor' bucket.
- D2: deactivating a Wing or Floor is blocked while active children (floors or rooms) exist; there is no cascade into rooms.
- D3: database foreign-key hardening for Room → Branch and Bed → Room is a separate stream, not part of Wing/Floor.
- D4: Wing names are unique per Branch using the hostel-style normalization (trim, collapse consecutive spaces, case-insensitive); inactive Wings reserve their names.
- D5: permission-first model: Wing/Floor endpoints use permission codes (names and default grants to be defined), not role lists.
- D6: no subscription quota applies to Wings or Floors.
- D7: Room numbers remain unique per Branch.
- D8: an empty Wing (no floors) is allowed.

Design basis (proposal, not yet implemented): Wing(TenantId, BranchId, name, optional code, IsActive); Floor(TenantId, BranchId, optional WingId, number, label, IsActive); Room gains nullable FloorId (no Room.WingId; the wing is derived through the floor); composite tenant/branch-scoped foreign keys as in Hostel → Branch; existing Rooms stay Branch → Room with no backfill and no inference of floors from room numbers; additive migration only. The design document is the project design file `DESIGN_wing-floor-domain`.

Status: design approved; NOT implemented. No code, migration or database change has been made.

Impact: Does not change existing Room, Bed, Student or reporting behaviour. Implementation needs a separate approval after the remaining open questions are answered (permission code names and default grants, floor numbering conventions, moving rooms with occupied beds, wing code rules).

Update 2026-12-16: Implemented locally; see 'Wing and Floor Foundation Implementation Complete' (2026-12-16). The permission codes were approved as listed in that entry and supersede the proposed codes (for example `structure.wing.manage`, `structure.floor.manage`, `structure.room.assign`, `structure.read`) in `Docs/DESIGN_wing-floor-domain.md` and `Docs/PLAN_wing-floor-implementation.md`; both documents are now historical. The "NOT implemented" status above is preserved as history.

## APPROVED Decision

Date: 2026-12-16

Title: Wing and Floor Foundation Implementation Complete

Approved by: Raj, Product Owner

Decision:
- Implement the Wing and Floor Optional Hierarchy Levels decision (D1-D8) in seven scoped commits plus one repository fix on `feature/wing-floor-structure`. Raj approved the scope and the commit of each step.
- Permission codes, approved as implemented, with one authorization policy per code: `structure.view`, `structure.wing.create`, `structure.wing.update`, `structure.wing.deactivate`, `structure.wing.reactivate`, `structure.floor.create`, `structure.floor.update`, `structure.floor.deactivate`, `structure.floor.reactivate`, `structure.room.assign-floor`.
- Default grants: the global SUPER_ADMIN and ADMIN roles only. WARDEN, ACCOUNTANT and other roles receive no structure permission by default.
- Lifecycle rules: create and reactivate require an active parent; deactivation is blocked while active children exist; operations are idempotent; an audit entry is written only when the state changes. Lock order Branch → Wing → Floor (→ Room).

Implementation (local commits, in order):
- `0b86356` docs: design, implementation plan and the 'Wing and Floor Optional Hierarchy Levels' entry (`Docs/DESIGN_wing-floor-domain.md`, `Docs/PLAN_wing-floor-implementation.md`); this commit is also on the local `feature/hostel-branch-reactivation`, from which the branch was created.
- `3e5f142` Commit 1, schema: `Wings` and `Floors` tables and nullable `Rooms.FloorId` (migration `20261216094311_AddWingFloorStructure`). Tenant/branch-scoped composite foreign keys with ON DELETE RESTRICT; generated `NormalizedWingName` unique per Branch; floor number unique per Wing, or per Branch for Floors without a Wing (two partial unique indexes); optional `WingCode` unique per Branch; SELECT, INSERT and UPDATE grants on the new tables for the runtime application role; tenant query filters.
- `2fa21cb` Commit 2, permissions: the 10 codes and one policy per code. Migration `20261216103129_AddStructurePermissions` adds 10 catalog rows and 20 grants (SUPER_ADMIN and ADMIN). Its Down throws `NotSupportedException`, following the existing permission-migration precedent.
- `28a67a5` Commit 3: shared `NameNormalizer` (the hostel normalization SQL is byte-identical; `HostelNameNormalizer` is a thin wrapper), Wing and Floor repositories, `StructureDuplicates` checks and unique-violation translation.
- `452768d` Commit 4: `WingService` and `FloorService` (tenant-scoped, the lifecycle rules above).
- `ba4788e` Commit 5: Wing and Floor DTOs, FluentValidation validators, `WingController` and `FloorController` (routes `api/Wing` and `api/Floor`; lists under `/branch/{branchId}`; PATCH `deactivate` and `reactivate`), one permission policy per action and no role gates.
- `ceefb2f` fix: `AsNoTracking` on Wing and Floor `GetByIdAsync`, so reads after bulk updates do not return stale `IsActive` values.
- `92948ee` Commit 6: `PATCH api/Room/{id}/floor` under `structure.room.assign-floor`; `RoomResponse` gains `FloorId`, `FloorName`, `WingId` and `WingName`; the branch room list accepts optional `floorId` and `wingId` filters; `ReportService` fills `WingName` and `FloorName` in the student report (previously always empty).
- `349c14b` Commit 7: concurrency and tenant-isolation hardening, and the Branch and Hostel lifecycle protection recorded in 'Branch and Hostel Lifecycle Protection for Active Wings/Floors' below.

Validation:
- Release build 0 warnings/0 errors.
- Full integration suite 669/669 on disposable Testcontainers databases; the Development database was not touched. Progression: 543 (Commit 2), 591 (Commit 3), 610 (Commit 4), 632 (Commit 5), 669 after Commit 7 (Commit 7 added 26 hardening tests and 8 tests for the Hostel block).
- The 669/669 run was on the working tree, which included an uncommitted small fix in `RoomRepository.cs` (the ordering moved before the `RoomStructureView` projection). Commit 6 (`92948ee`) introduced HTTP 500 on `GET /api/Room`, which failed 4 role-matrix tests in `RbacIntegrationTests` (631/635 at `92948ee`). Commit `349c14b` alone is therefore expected to fail those 4 tests until the fix is committed. This is an open item.
- Update 2026-12-16: the open item is resolved. The `RoomRepository.cs` fix is committed as `21f3fe4` (`fix(structure): order rooms before structure projection`); it is the only non-documentation change after `349c14b`. Its commit message reports a full integration suite pass. The documentation synchronization did not re-run the suite. The text above is preserved as history.

Migrations: `20261216094311_AddWingFloorStructure` and `20261216103129_AddStructurePermissions` exist in code and are not applied to any persistent database. Development remains at 39 applied migrations (latest `20261215175111_LimitHostelCodeForMainBranchCode`); Staging and Production do not exist. Applying them to Development needs separate approval and a `pg_dump` backup first. There is no data backfill: existing Rooms keep `FloorId` NULL, as Wing and Floor are optional (D1).
- Update 2026-12-17 (status correction only; no new decision): both migrations were applied to Development (`maa_chhatralaya_ef_development`) after Raj's approval and a verified `pg_dump` backup; Development is at 41/41 applied, 0 pending. The 10 structure grants went to the existing SUPER_ADMIN role only, because Development has no ADMIN role; the approved default grants (SUPER_ADMIN and ADMIN) are unchanged. Staging and Production do not exist. The status above is preserved as history.

Source control: 9 local commits ahead of `origin/feature/hostel-branch-reactivation` (`7d9adca`), plus the uncommitted `RoomRepository.cs` fix. Not pushed, no PR, not merged, not deployed.

Update 2026-12-16 (status correction only; no new decision): the fix is committed as `21f3fe4`. Local `feature/wing-floor-structure` (HEAD `21f3fe4`) matches its remote-tracking ref `origin/feature/wing-floor-structure`, based on local refs without a fetch. No PR, not merged, not deployed. The two migrations remain NOT APPLIED to any persistent database. See `PROJECT_STATUS.md`, 'Wing/Floor Documentation Synchronization - 2026-12-16'. The status above is preserved as history.

Update 2026-12-17 (status correction only; no new decision):
- Merged to `main`: PR #3 `95bd381` (hostel-branch-foundation), PR #4 `eafdf21` (reactivation and the Wing/Floor implementation through `21f3fe4`), PR #5 `87da31b` (documentation).
- Development rollout: both migrations applied (41/41) as recorded above.
- Development runtime validation: Wing creation, Floor creation and first-time floor assignment of occupied Room 101 succeeded through the API, with Beds, BedAllocations and Students unchanged; Floor and Wing deactivation were rejected with HTTP 409 `BUSINESS_RULE` while active Rooms or Floors existed, with no data change.
- Branch and Hostel lifecycle protection ('Branch and Hostel Lifecycle Protection for Active Wings/Floors' below): `WingFloorHardeningTests` passed 34/34 on disposable test databases; Development was not touched by the tests.
- Still open, not decided here: moving an occupied Room between Floors (Raj approved only the first-time assignment of Room 101); whether a Floor whose Rooms are all inactive may be deactivated. ADMIN grants remain untested in persistent Development.
- See `PROJECT_STATUS.md`, 'Wing/Floor Development Rollout and Lifecycle Validation - 2026-12-17'. This does not establish Production readiness.
- Later the same day: the documentation of this rollout merged through PR #6 (`aac49c8`); local `main` was synchronized with `origin/main` at `aac49c8`.

Impact: This implements, and does not replace, the 'Wing and Floor Optional Hierarchy Levels' decision. Its "design approved; NOT implemented" status and its open questions on permission code names and default grants are kept as history and are superseded by this entry. Floor numbers and Wing codes follow the implemented rules (an integer floor number unique per Wing or per Branch without a Wing; an optional Wing code unique per Branch). Still open: moving Rooms with occupied beds between Floors, and whether a Floor whose Rooms are all inactive may be deactivated (currently only active Rooms block). Existing Room, Bed and Student behaviour is unchanged apart from the added structure fields and filters.

## APPROVED Decision

Date: 2026-12-16

Title: Branch and Hostel Lifecycle Protection for Active Wings/Floors

Approved by: Raj, Product Owner

Decision:
- Branch deactivation is BLOCKED while the Branch has active Wings or Floors: HTTP 409 (`BusinessRuleException`) "Branch cannot be deactivated while it has active wings (N) or floors (M)." Inactive Wings and Floors do not block. Deactivating an already inactive Branch remains a no-op. The Main Branch guard (another active Branch in the Hostel is required) is still evaluated first.
- Hostel deactivation (option A, chosen by Raj): BLOCKED while any of its Branches has active Wings or Floors: HTTP 409 "Hostel cannot be deactivated while its branches have active wings (N) or floors (M)." When none exists, the cascade that deactivates the child Branches, including the Main Branch, runs unchanged.

Overrides (for this precondition only):
- 2026-12-14 'Hostel Reactivation and Branch Lifecycle Policy': "Deactivating a Hostel deactivates all of its active child Branches." The cascade still applies, but only when no Branch of the Hostel has active Wings or Floors. The same applies to the cascade wording in the 2026-12-14 'Hostel-to-Branch Foundation and Cross-Hostel Workflows' entry.
- 2026-12-15 'Main Branch Identity': "Hostel cascade deactivation bypasses this manual guard." The cascade still bypasses the Main Branch guard, but not the active Wing/Floor check, which blocks the whole Hostel deactivation.
- Those entries are preserved unchanged as history; each carries a dated pointer to this entry.

Implementation (`349c14b`):
- Lock order Hostel → Branch (ascending BranchId via `LockByHostelAsync`) → Wing → Floor → Room.
- Room floor assignment runs in one transaction and locks the target Floor row, so a Room cannot be placed on a Floor that is being deactivated.
- Tenant isolation for Wings, Floors and room-floor assignment is covered by tests, including the composite foreign keys rejecting direct cross-tenant SQL writes with PostgreSQL error 23503.
- Validation is part of the 669/669 run recorded in 'Wing and Floor Foundation Implementation Complete'. Tests cover the Hostel block (Floors without a Wing, structure in the Main Branch, other Hostels and Tenants ignored, API 409 then 200 after the structure is deactivated), the unchanged cascade when no active structure exists, and Hostel or Branch deactivation racing Wing and Floor creation without deadlock; an earlier Branch-versus-Wing concurrency test was updated to the new rule.

Impact: No schema change or migration. Reactivation rules are unchanged. Hostel and Branch endpoints keep their SUPER_ADMIN/ADMIN role gates. Callers of Hostel and Branch deactivation must handle the new 409 response.

## APPROVED Decision

Date: 2026-12-17

Title: Non-Negative Fee Assignment Amount (E1/D1)

Approved by: Raj, Product Owner (implementation plans reviewed by Guruji)

Decision:
- A fee assignment amount must not be negative: `AssignedAmount >= 0`.
- Enforce it in the application (`FeeAssignmentService.AssignAsync` rejects a negative amount with HTTP 409 `BUSINESS_RULE` before any write) and in the database (CHECK `CK_StudentFeeAssignments_AssignedAmount`, migration `20261217055901_AddAssignedAmountCheckConstraint`).
- Zero-amount behaviour is deliberately unchanged: an amount of 0 is still accepted. Whether it should be is not decided.

Impact: Applied to Development only, after Raj's explicit authorization. Staging and Production do not exist; Production deployment is not completed or validated. Source changes are uncommitted. No other finance rule changed. Evidence: `PROJECT_STATUS.md`, 'E1/D1 Negative Fee Assignment Amount - Completion (Development) - 2026-12-17'.

(Update 2026-12-17: committed as `ddc2cc7` and merged to `main` through PR #7, `68b0f28`. Development now has 44 migrations.)

## APPROVED Decision

Date: 2026-12-17 (date recorded here; the date of the original approval is not recorded)

Title: Annual Fee Structure Principles

Approved by: Raj, Product Owner

Decision:
- The Annual Fee Structure is defined at Hostel level.
- A Branch may override Hostel-level fees.
- Historical fees are preserved.
- The Security Deposit is accounted for separately.
- Negative amounts are rejected.

Not decided by this entry: the definition of the fee year or academic session; pricing dimensions (AC / Non-AC, single / bunk bed, room or seater); stay, meal and optional-service lines; deposit collection, refund, deduction and its relation to Unified Balance; custom fees and mid-year admission; the versioning mechanism; instalments; zero amounts; and permission codes for fee endpoints. Product documents (PRD, DDS) describe requirements and do not by themselves approve these.

Impact: Principles only. The Annual Fee Structure is NOT implemented; no schema or API exists for it. Of these principles, only rejection of a negative fee assignment amount is implemented (see the entry above).

## APPROVED Decision

Date: 2026-12-17

Title: Service Categories and Full Day Meal (PRD/DDS Amendment 5)

Approved by: Raj, Product Owner

Decision:
- Full Hostel: Accommodation + student-selected Meal Plan.
- Only Stay: Accommodation without meals.
- Only Food: Meal Plan without accommodation.
- Full Day Meal: Breakfast + Lunch + Evening Snacks + Dinner. It is the new name of the "Stay Plan"; it is a plan, not a fifth slot.
- Meal prices are separate from accommodation prices.
- The Only Hostel tenant business mode is not the Only Stay student category.

The 'Annual Fee Structure Principles' above are unchanged. That entry lists stay and meal lines as not decided; this entry settles only the category definitions and the separation of meal and accommodation prices.

Not decided: meal price levels and how meal prices follow Hostel defaults and Branch overrides (including the DDS `meal_plans.monthly_price_amount` column); the billing period and Security Deposit for Only Food; which meal combinations are offered; the effect of leave or missed meals on fees; and which business modes offer which category. (Update 2026-12-19: the Only Food subscription model, advance and partial payments and an optional refundable deposit are now decided; see the entry 'Only Food Service Model' dated 2026-12-19. Prices, billing period and the other items remain not decided.)

Impact: Documentation only (PRD, DDS, API Specification, Implementation Plan). NOT IMPLEMENTED: no code, schema, migration or API change. Existing data is unchanged. Prototype wording in `Src/` still says "Stay" in two labels.

## APPROVED Decision

Date: 2026-12-17

Title: Owner-Controlled Meal Plans (PRD/DDS Amendment 6)

Approved by: Raj, Product Owner

Decision:
- The Hostel Owner controls the available Meal Plans.
- The Owner can create custom combinations of Breakfast, Lunch, Evening Snacks and Dinner.
- Full Day Meal includes all four slots.
- The Owner determines each Meal Plan's price.
- Hostel-level default pricing applies; a Branch may override the price.
- Plans may be activated or deactivated.
- Historical student pricing is preserved.
- Authorization is permission-first.

This settles, from the previous entry, that the Owner decides which meal combinations are offered and that meal prices follow Hostel defaults with Branch overrides.

Not decided (no recommendation made elsewhere is an approval):
1. Whether a Hostel Admin or other role may also manage plans or prices, the permission codes, and their default grants.
2. Whether the plan catalogue belongs to a Hostel or to the whole tenant.
3. Whether a Branch may only override price, or may also hide or add plans.
4. The price period (monthly, annual or other) and mid-period changes or pro-rata.
5. Whether changing a plan's slots affects students already on it. The API Specification currently applies a slot change from the next day to everyone on the plan.
6. What deactivation does for students currently on the plan. The API Specification refuses deactivation while it is in use (MEL-003); reactivation is not specified.
7. Zero-price plans.
8. The billing period and Security Deposit for Only Food, the effect of leave or missed meals on fees, and which business modes offer each category.

Known gaps in the current specifications: the DDS `meal_plans.monthly_price_amount` and the API `monthlyPriceAmount` hold one price per plan, with no Hostel default, Branch override or price history.

Impact: Documentation only (PRD, DDS). NOT IMPLEMENTED: no code, schema, migration or API change.

## APPROVED Decision

Date: 2026-12-17

Title: Meal Plan Scope - Hostel and Branch (PRD/DDS Amendment 7)

Approved by: Raj, Product Owner

Decision:
- Each Hostel manages its own Meal Plans.
- The Hostel Owner controls the available Meal Plans, meal combinations, default prices and plan activation or deactivation.
- A Branch can override its Hostel's Meal Plan prices and control plan availability locally.
- A Branch cannot modify another Hostel's Meal Plans.
- Historical student fees are preserved.
- Authorization is permission-first.
- Tenant and Hostel isolation are enforced.

This settles items 2 and 3 (hiding) of the 'Owner-Controlled Meal Plans' open list: the catalogue belongs to a Hostel, and a Branch may control availability as well as price.

Still open:
1. Whether a Branch may create its own plans or change meal combinations.
2. Whether a Branch can make available a plan the Hostel has deactivated.
3. Which roles act as Hostel Owner and for a Branch, how a user is limited to one Hostel or Branch (permissions are not Branch-scoped today), the permission codes and their default grants.
4. What happens to students already on a plan when a Branch makes it unavailable.
5. Items 4 to 8 of the previous open list (price period, slot changes, deactivation with students on the plan, zero price, Only Food billing and related points).

Known gaps: the PRD hierarchy and the DDS have no Hostel level or `hostels` table, and DDS `meal_plans` is tenant-scoped.

Impact: Documentation only (PRD, DDS). NOT IMPLEMENTED: no code, schema, migration or API change.

## APPROVED Decision

Date: 2026-12-17

Title: Branch Meal Plan Restrictions (PRD/DDS Amendment 9)

Approved by: Raj, Product Owner

Decision:
- Only Hostel-level authorized users can create Meal Plans.
- A Branch cannot create new Meal Plans.
- A Branch cannot modify meal combinations.
- A Branch can override prices locally.
- A Branch can control local availability.
- Historical student pricing is preserved.
- Authorization is permission-first, with Tenant and Hostel isolation.

This settles item 1 of the 'Meal Plan Scope' open list. The hierarchy gap noted there was closed for the PRD and DDS by Amendment 8.

Still open:
1. Which users or roles are "Hostel-level authorized" (including whether this is anyone besides the Hostel Owner), how a user is limited to one Hostel or Branch, the permission codes and their default grants.
2. Whether a Branch can make available a plan the Hostel has deactivated.
3. What happens to students already on a plan when a Branch makes it unavailable.
4. The price period, slot changes by the Hostel, deactivation with students on the plan, zero price, and Only Food billing and related points.
5. Whether plan codes are unique per Hostel or per Tenant.

Impact: Documentation only (PRD, DDS). NOT IMPLEMENTED: no code, schema, migration or API change.

## APPROVED Decision

Date: 2026-12-17

Title: Meal Plan Activation Rules (PRD/DDS Amendment 10)

Approved by: Raj, Product Owner

Decision:
- If a Hostel deactivates a Meal Plan, no Branch can reactivate or offer it.
- A Branch can locally deactivate an active Hostel Meal Plan.
- Existing enrolled students retain their agreed meals and fees.
- Deactivated plans cannot be selected for new admissions or subscriptions.
- Historical pricing and agreements are preserved.
- Authorization is permission-first, with Tenant, Hostel and Branch isolation.

This settles item 2 of the 'Branch Meal Plan Restrictions' open list (a Branch cannot offer a plan the Hostel has deactivated), item 3 (enrolled students keep their agreed meals and fees) and, from item 4, deactivation with students on the plan.

Still open:
1. How long an enrolled student keeps a deactivated plan, and whether it applies at renewal, re-admission or a change of plan.
2. Whether reactivation by the Hostel restores a Branch's earlier local availability.
3. Whether a Hostel change to the slots of an active plan affects enrolled students.
4. Which users or roles are "Hostel-level authorized" or act for a Branch, the permission codes and their default grants.
5. The price period, zero price, Only Food billing and related points, and whether plan codes are unique per Hostel or per Tenant.

Known conflict: the API Specification refuses to deactivate a plan that a current plan period uses (MEL-003). This decision allows deactivation while enrolled students keep the plan; the API Specification has not been updated.

Impact: Documentation only (PRD, DDS). NOT IMPLEMENTED: no code, schema, migration or API change.

## APPROVED Decision

Date: 2026-12-17

Title: Meal Plan Versioning Rules (PRD/DDS Amendment 11)

Approved by: Raj, Product Owner

Decision:
- A change to an active Meal Plan's meal combination creates a new version.
- Existing students retain their originally agreed meals and fees.
- New students receive the new version.
- All historical versions are preserved.
- Existing student agreements are never modified automatically.
- Tenant, Hostel and Branch isolation are enforced.

This settles item 3 of the 'Meal Plan Activation Rules' open list: a combination change does not affect enrolled students.

Still open:
1. Whether a price change (Hostel default or Branch override) also creates a version.
2. Which version an existing student gets at renewal, re-admission or a student-requested change of plan.
3. Whether a Full Day Meal combination can be changed at all, given that it is defined as all four slots.
4. When a new version takes effect.
5. Items 1, 2, 4 and 5 of the previous open list.

Known conflict: the API Specification applies a slot change from the next day to everyone on the plan (`PATCH /api/v1/meal-plans/{id}`). This decision supersedes that behaviour; the API Specification has not been updated.

Impact: Documentation only (PRD, DDS). NOT IMPLEMENTED: no code, schema, migration or API change.

## APPROVED Decision

Date: 2026-12-17

Title: Hostel-Wise Time Zones for Attendance

Approved by: Raj, Product Owner

Decision:
- Each Hostel has a configurable IANA time zone; the default is `Asia/Kolkata`.
- ADMIN (Business Owner) can configure it; SUPER_ADMIN keeps its existing access.
- Attendance uses the Hostel's local calendar date. Event timestamps remain UTC.
- New attendance requires the student's Branch to be linked to an active Hostel.
- A time zone change affects new records only.
- A Hostel update that omits the time zone keeps the stored value.

Impact: Implemented in `9505df5` (PR #7), migration `20261217153503_AddHostelTimeZone`. The time zone is a Hostel property, not a Branch setting; DDS and API Specification Amendment 12 align those documents.

## APPROVED Decision

Date: 2026-12-17

Title: One Attendance Record per Student per Day

Approved by: Raj, Product Owner

Decision:
- One student may have only one Attendance record per Hostel-local calendar date.

Impact: Implemented in `1bbc01c` (PR #7), migration `20261217155912_AddAttendanceDailyUniqueness`.

Not decided:
- How an incorrectly marked record is corrected (pending; no update or delete API exists). (Update 2026-12-18: decided; see 'Attendance Correction' dated 2026-12-18.)
- How this rule applies to the In/Out event design of `attendance_logs` in DDS and the API Specification, which is not implemented.

## APPROVED Decision

Date: 2026-12-17

Title: SUPER_ADMIN Account Protection

Approved by: Raj, Product Owner (security fix)

Decision:
- ADMIN and custom-role users cannot reassign, modify or deactivate a SUPER_ADMIN user.
- The last active SUPER_ADMIN of a tenant cannot be removed or reassigned.
- Existing last-ADMIN protection and cross-tenant rules are preserved.

Impact: Implemented in the service layer in `656959e` (PR #7). No schema change.

## APPROVED Decision

Date: 2026-12-18 (recorded)

Title: Attendance Correction

Approved by: Raj, Product Owner

Decision:
- ADMIN and SUPER_ADMIN may correct attendance.
- A reason is mandatory and the history is kept and audited.
- The original attendance identity (student and date) is preserved.
- Delegated staff correction stays disabled until Hostel/Branch scope is enforced.

Impact: Implemented in PR #9 (`3cc0b60`), migration `20261217173848_AddAttendanceCorrections`.

## APPROVED Decision

Date: 2026-12-18 (recorded)

Title: Platform Administrator, Business Administrator and Primary ADMIN

Approved by: Raj, Product Owner

Decision:
- SUPER_ADMIN is the Platform Administrator. ADMIN is the customer's Business Administrator.
- Each tenant has one designated Primary ADMIN.
- Only a Platform SUPER_ADMIN may designate or replace it, with a mandatory reason, audit and session safety.
- Existing users and roles are not changed by this.
- The Hostel Manager designation and the separation of SUPER_ADMIN from tenants are deferred.

Impact: Implemented in PR #10 (`cf22f6c`).

Not decided:
- How a tenant is recovered when its only ADMIN has lost access.

## APPROVED Decision

Date: 2026-12-18 (recorded)

Title: Hostel/Branch Scoped Access Rules

Approved by: Raj, Product Owner

Decision:
- WARDEN and ACCOUNTANT require an assigned scope.
- A user has a primary role and may also hold scoped custom roles.
- Hostel scope includes branches added later.
- Delegated staff may correct attendance for today and the previous six Hostel-local days.
- Only ADMIN and SUPER_ADMIN may delegate access. Floor-level scope is deferred.
- Mappings are verified before enforcement, cross-branch escalation is blocked, new Attendance records carry a BranchId, and the branch of old records is never inferred.

Impact: NOT IMPLEMENTED. No code, schema or migration for scoped access exists. Where this differs from an earlier statement that a user has a single role, this is the approved direction.

## APPROVED Decision

Date: 2026-12-18 (recorded)

Title: Staff List Permission (staff.view)

Approved by: Raj, Product Owner

Decision:
- Only `GET /api/staff` moves from role-based to permission-first authorization, using the new permission `staff.view`. This is the first endpoint migrated under "Permission-First Authorization Principles" (2026-12-14).
- ADMIN and SUPER_ADMIN retain access.
- WARDEN, ACCOUNTANT and STUDENT access is unchanged.
- Custom roles cannot receive or use `staff.view` until Hostel/Branch scope enforcement exists. The restriction is enforced in authorization and in the role-administration API, not only by omitting default grants.
- Tenant isolation remains mandatory: the list returns only the authenticated tenant's staff.
- All other Staff endpoints (create, update, deactivate) are unchanged and stay role-gated.

Impact: Implemented and validated on the local, unmerged branch `feature/user-access-scopes` (migration `20261218080407_AddStaffViewPermission`); not committed and NOT applied to Development at the time of recording. Scope enforcement remains NOT implemented. Delegating `staff.view` to custom roles needs separately approved work.

## APPROVED Decision

Date: 2026-12-19 (recorded)

Title: Registration and Admission Are Separate; Re-admission Rules

Approved by: Raj, Product Owner

Decision:
- Registration (creating the person record) is separate from Admission (placing the person in a bed for a stay). Registration never occupies a bed and never makes a person eligible for hostel attendance.
- Re-admission retains the same person, the same Student Code and the full history. Each re-admission is a new agreement with the current plan and the current pricing; earlier agreements and prices are never modified.
- One active student per bed. Room and bed selection offers only available beds, and the server re-checks availability inside the admission transaction.
- Duplicate mobile or email: the system warns and never blocks automatically. The user may proceed, and the acknowledgement is audited.
- Historical records (students, allocations, attendance, fees) are preserved. Nothing is deleted.
- Legacy data is not assumed valid and is never repaired automatically. Diagnostics are read-only; any repair is a separately approved task.

Impact: NOT IMPLEMENTED. No code, schema or migration exists for this. `POST /api/Student` still admits without allocating a bed. See 'Student Management Permissions: Approved Principles and Pending Design' below.

## APPROVED Decision

Date: 2026-12-19 (recorded)

Title: Only Food Service Model

Approved by: Raj, Product Owner

Decision:
- An Only Food customer is served without a Hostel Admission and holds no bed.
- Only Food is sold as a subscription.
- Advance and partial payments are allowed.
- A Security Deposit is optional and, when taken, refundable.

Not decided: meal prices, the billing period, which business modes offer Only Food, and the effect of leave or missed meals on fees (still open in 'Annual Fee Structure Principles' and the Meal Plan entries above).

Impact: Documentation only. NOT IMPLEMENTED: Only Food, meal plans and subscriptions have no code, schema or API. PRD Amendment 13 records it.

## APPROVED Decision

Date: 2026-12-19 (recorded)

Title: Platform Team vs Customer Business Owner; Support Access to Customer Data

Approved by: Raj, Product Owner

Decision:
- SUPER_ADMIN is for the platform team only. The customer's Business Owner is ADMIN. This confirms 'Platform Administrator, Business Administrator and Primary ADMIN' (2026-12-18).
- Customer-data support access by the platform team requires authorization, a stated reason and an audit record. SUPER_ADMIN must not gain wider customer-data access without these controls.
- Existing access is not removed abruptly. Today's role gates, including SUPER_ADMIN on existing endpoints, stay until a permission-first replacement is verified and Raj approves the transition.
- New student permissions are not granted to SUPER_ADMIN.

Impact: NOT IMPLEMENTED. No authorized-support-access mechanism exists. The unapplied migration `20261218180329_AddStudentViewPermission` still grants `student.view` to SUPER_ADMIN; whether to correct it before it is applied to Development is pending Raj's go-ahead.

## APPROVED Decision

Date: 2026-12-19 (recorded)

Title: Student Management Permissions: Approved Principles and Pending Design

Approved by: Raj, Product Owner (principles); the items under 'Pending design approval' are NOT approved

Decision (approved):
- Student management is permission-first: separate permissions `student.detail`, `student.contact.view` and `student.create`, alongside the implemented `student.view` (list only; it never grants private details).
- Sensitive personal data is protected: contact data (mobile, email, address) is never part of the list or the detail view and is read only with `student.contact.view`.
- Authorization never uses `roleCode` in the frontend. The backend is the authority. Branch filters are not scope enforcement.
- Staff Hostel/Branch scope enforcement waits until the legacy scope mapping is verified (restates 'Hostel/Branch Scoped Access Rules', 2026-12-18).
- The Light, Dark and System themes decision (2026-12-19) is recorded in 'Light, Dark and System Themes'.

Pending design approval (NOT approved, NOT implemented): the admission permission `student.admit`; the exact detail and contact permission design and DTOs; contact editing and its audit; which roles receive which grants (ACCOUNTANT reads contact data through legacy endpoints today); the transactional bed-admission design; the transition of the legacy student endpoints; and the final registration fields.

Impact: Documentation only. The implemented student surface is `student.view` and `GET /api/Student/list` (PR #11). The raw-entity endpoints remain role-gated and unchanged. See `PROJECT_STATUS.md`, 'Documentation Synchronization 2026-12-19'.

## APPROVED Decision

Date: 2026-12-19 (recorded)

Title: Light, Dark and System Themes

Approved by: Raj, Product Owner

Decision:
- The application will offer Light, Dark and System themes. The default is System.

Impact: NOT IMPLEMENTED. The `Src/` frontend has no theme switch yet.

## PROPOSED (not approved)

Date: 2026-12-19 (recorded)

Title: Central Attendance Engine and Independent Meal Service Tracking

Status: PROPOSED and NOT YET IMPLEMENTED. No decision has been taken; design approval is pending.

Proposal:
- A central attendance engine with configurable methods: QR, Barcode, RFID, Face, Fingerprint and manual, plus Entry/Exit tracking. This refines SRS SR-500 and SR-501, which already list the sources and the manual fallback.
- Independent Meal Service Tracking for Breakfast, Lunch, Snacks and Dinner, with meal eligibility, duplicate-service prevention, manual confirmation, a dashboard, audit and a future hardware integration point.
- Meal receipt (what was delivered or collected) stays separate from actual consumption and from hostel attendance. Each has its own record and none updates another automatically.

Impact: Documentation only. No code, schema, API or hardware integration exists. Existing attendance (PR #11) and the existing meal requirements SR-700 to SR-703 are unchanged.

## APPROVED Decision

Date: 2026-12-19 (recorded)

Title: SUPER_ADMIN Role Assignment Without Customer-Data Permissions (Option A)

Approved by: Raj, Product Owner (Option A, with strict security conditions)

Decision:
- SUPER_ADMIN is platform-only. Customer-data permissions are not granted to it automatically. `student.view` is therefore not granted to SUPER_ADMIN (the unapplied migration `20261218180329_AddStudentViewPermission` now grants it only to the shared ADMIN, WARDEN and ACCOUNTANT roles).
- Removing that grant would have stopped SUPER_ADMIN from assigning the built-in roles, because every role assignment requires the actor to hold all of the role's permissions. To keep platform bootstrap working, a narrow authority exception applies: when SUPER_ADMIN assigns a shared built-in customer role (ADMIN, WARDEN, ACCOUNTANT or STUDENT), including the first-ADMIN bootstrap of a tenant, the authority check skips only the permissions explicitly listed as excluded customer-data permissions (`PermissionCodes.PlatformExcludedCustomerDataPermissions`, currently `student.view` only).
- The exception is not a general bypass. Still enforced: the role-administration permission (ManageRoles), tenant isolation and the cross-tenant first-ADMIN limit, Primary ADMIN and last-ADMIN protection, audit entries, the authority check for every other permission of the role, and the full authority check for custom roles and for ordinary permission delegation. Only SUPER_ADMIN may assign shared roles; ADMIN restrictions are unchanged. The exception never gives SUPER_ADMIN the permission and never lets a custom role take it.
- Future customer-data permissions require explicit review: each new customer-data permission that SUPER_ADMIN must not hold has to be added to the excluded list on purpose, and Raj approves that addition. Otherwise SUPER_ADMIN could not assign the roles that hold it.
- Existing role-gated endpoints (including SUPER_ADMIN on the legacy student reads) are unchanged; access is not removed abruptly.

Validation evidence (branch `fix/student-view-no-super-admin`, uncommitted at the time of recording): 322 of 322 targeted tests passed (student list, permission and migration, access scope, RBAC, Primary ADMIN, SUPER_ADMIN protection and tenant filter classes, plus 9 new regression tests in `PlatformRoleAssignmentTests`); with the exception disabled, 5 of those 9 failed. Release build: 0 warnings, 0 errors. EF model: no pending changes. The full test suite was NOT run and no CI result exists for this change.

Impact: Code, tests and the corrected migration exist only on this local branch: not committed, not pushed, not merged. `AddStudentViewPermission` is NOT applied to Development (53 migrations there); that still needs Raj's approval, a fresh backup and a disposable-copy dry run. Refines 'Platform Team vs Customer Business Owner; Support Access to Customer Data' (2026-12-19), which stays valid.
