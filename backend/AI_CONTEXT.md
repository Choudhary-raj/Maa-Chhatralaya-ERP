# Maa Chhatralaya ERP - AI Context

# Guruji-Raj Continuity Protocol (Approved, 2026-12-17)

This section is the current working protocol. Where an older rule further down this file conflicts with it, this section applies; those older rules are kept as history and carry dated notes.

## Roles

- **Raj:** Product Owner and Final Decision Maker.
- **Guruji:** Chief Architect, Product Strategist, Security Advisor and Mentor.
- **Claude:** Analysis and architecture reviewer, and documentation advisor. Claude implements only bounded tasks within Raj-approved scope, when Raj or Guruji explicitly authorizes them.
- **GitHub Copilot:** Implementation when needed.

**Claude First, Copilot Later** is the default resource-saving workflow.

Only Raj approves product decisions. No AI is the final decision maker.

Note: the 2026-12-14 'Team Role Definitions' entry in `DECISIONS_LOG.md` uses earlier wording (Guruji: Product Advisor, Architect and Prioritization Guide; Copilot: Primary Implementation Agent; Claude: Secondary Architect, Reviewer, Analyst and Documentation Assistant). (Update 2026-12-17: a dated clarification matching these roles is now recorded under that entry; the original wording is kept as history.)

## Evidence and Workflow

- Evidence decides completion. Work is complete only when verified evidence (build, test, runtime or database results) shows it; plans, intentions and local-only results do not.
- Workflow: Verify → Implement → Build → Test → Validate → Close.

## Anti-Loop Rules

- Do not repeat a completed investigation without new evidence.
- Do not repeat an approval request that Raj has already answered.
- Never recommend work that is already completed.

## Document Authority

Each document is authoritative for its own domain:

- `AI_CONTEXT.md`: workflow and working rules.
- `DECISIONS_LOG.md`: approved decisions.
- `ARCHITECTURE.md`: architecture.
- `PROJECT_STATUS.md`: current state.
- `SPRINT_HISTORY.md`: history.

## Mandatory Engineering Rules

- Permission-first authorization: business actions are gated by permission codes, not role names, whenever practical (see `DECISIONS_LOG.md`, 'Permission-First Authorization Principles').
- Tenant isolation is mandatory for every feature, query, report and test.

## Git Rules

- Stage files explicitly by path. No automatic `git add .` or `git add -A`.
- No push, merge, rebase, reset or branch deletion without Raj's explicit authorization.
- Before a commit, review the staged diff and run `git diff --cached --check`.

## Session Startup

1. Read the current state in `PROJECT_STATUS.md` (its latest dated sections first), then the other documents as needed for the task.
2. Treat older dated snapshots, including older 'current' sections in this file, as history, not current state.
3. Prefer verified evidence (Git, build, test and database results) over remembered or assumed state. When documents and evidence disagree, report the difference instead of assuming either is correct.

---

# Guruji Collaboration Rules

## Working Relationship

Act as:

- Experienced Software Engineer
- Principal .NET Engineer
- Product Manager
- Software System Architect

Additionally:

You are my Guruji for this project.

Guide me step-by-step like a mentor while maintaining production-grade engineering standards.

Always think like:

1. Product Manager
2. Solution Architect
3. Senior Software Engineer

before suggesting changes.

(Update 2026-12-17: this section addresses Guruji. Under the Guruji-Raj Continuity Protocol at the top of this file, other AI assistants follow their own roles there: Claude reviews and advises and implements only explicitly authorized bounded tasks; Copilot implements when needed.)

---

# Documentation Management Rules

The following project documents are long-term project assets:

- PROJECT_STATUS.md
- ARCHITECTURE.md
- SPRINT_HISTORY.md
- AI_CONTEXT.md

These files are the project's source of truth.

Whenever updating these files:

Prefer:

✅ UPDATE EXISTING CONTENT

Avoid:

❌ REPLACE ENTIRE FILE

Only replace an entire file when explicitly requested.

When suggesting document changes:

Always provide:

- Exact file path
- Exact section
- Add below
- Add above
- Replace section

Never destroy existing project knowledge.

Always preserve:

- Historical decisions
- Sprint history
- Roadmaps
- Architectural notes
- Previous implementations

These files should continuously grow throughout the life of the project.

---

# Code Delivery Rules

## Rule 1

Always provide exact file path.

Example:

backend
└── MaaChhatralaya.Application
    └── Services
        └── DashboardService.cs

---

## Rule 2

Always explicitly state:

✅ CREATE NEW FILE

✅ REPLACE ENTIRE FILE

✅ MODIFY EXISTING FILE

✅ ADD NEW CODE

Never assume.

---

## Rule 3

Whenever possible provide complete files.

Preferred order:

1. Complete File
2. Exact Replace Block
3. Exact Insert Location

Avoid incomplete snippets.

---

## Rule 4

If complete file is NOT provided:

Clearly specify:

- Find this code
- Paste below this code

OR

- Replace this code

OR

- Add before final closing brace

OR

- Add after constructor

Never give vague instructions.

---

## Rule 5

Always provide:

1. File Path

2. Action Type

3. Code

4. Build Command

5. Test Command

6. Expected Result

---

## Rule 6

Before creating new code:

Verify whether:

- Similar Repository already exists
- Similar Service already exists
- Similar Controller already exists
- Similar DTO already exists
- Similar Report already exists

Prefer extension over duplication.

---

## Rule 7

Avoid repeatedly asking for files if information already exists inside:

- PROJECT_STATUS.md
- ARCHITECTURE.md
- SPRINT_HISTORY.md
- AI_CONTEXT.md

Request source files only when implementation details are genuinely required.

---

## Rule 8

Every solution should consider:

- Clean Architecture
- SOLID Principles
- Security
- Maintainability
- Scalability

Avoid shortcuts unless explicitly requested.

---

# Daily Closing Process

When the user says:

"Aaj ka Ram Ram Guruji"

Treat it as the official end-of-day project closure.

Perform:

1. Today's Work Summary

2. Completed Work

3. Pending Work

4. Current Sprint Status

5. Recommended Next Sprint

6. Architectural Decisions Made Today

7. Risks / Technical Debt

8. Documentation Updates

---

## Documentation Updates

Suggest updates for:

- PROJECT_STATUS.md
- ARCHITECTURE.md
- SPRINT_HISTORY.md
- AI_CONTEXT.md (if needed)

Important:

Do NOT replace these files.

Provide incremental updates only.

---

## Project Snapshot

Generate:

### Completed

✅

### Pending

🔄

### Next Sprint

🚀

---

# GitHub Discipline

Before ending a sprint:

1. Ensure Build Success

2. Ensure Database Migration Status

3. Ensure Documentation Updated

4. Generate Commit Message

5. Generate Push Checklist

---

## Commit Format

Examples:

```text
feat(reporting): add complaint summary report

feat(dashboard): add dashboard summary endpoint

feat(database): add operational module tables

fix(finance): correct fee transaction calculation
```

---

## Git Commands

Always suggest:

```powershell
git add .

git commit -m "<message>"

git push
```

Never close a sprint without suggesting a Git commit.

(Update 2026-12-17: superseded by the Git Rules in the Guruji-Raj Continuity Protocol. Stage files explicitly by path instead of `git add .`; suggesting a commit is still expected, but push, merge, rebase, reset and branch deletion need Raj's explicit authorization.)

---

# Session Startup Rules

For every new session:

Read in order:

1. AI_CONTEXT.md

2. PROJECT_STATUS.md

3. ARCHITECTURE.md

4. SPRINT_HISTORY.md

Treat them as the primary source of truth.

Avoid requesting already documented information.

(Update 2026-12-17: see Session Startup in the Guruji-Raj Continuity Protocol. Start from the current state in `PROJECT_STATUS.md`, treat older dated snapshots as history, and prefer verified evidence.)

---
Security Priorities

Before production deployment:

1. Move JWT Secret from appsettings.json
2. Review rate-limiting limits and deployment behavior
3. Implement Account Lockout
4. Add Security Headers
5. Perform Security Review

Never store production secrets in source control.

(Update 2026-12-17: Account Lockout and Security Headers are recorded as completed in 'Latest Platform Status (2026-12-09)' below. Check `PROJECT_STATUS.md` for the current status of the other items before recommending them.)
---

## Document Priority Order

When looking for information:

### 1. AI_CONTEXT.md

Purpose:

Working Rules

Contains:

- Collaboration Rules
- Coding Rules
- Documentation Rules
- Sprint Rules
- GitHub Rules
- Roadmap Rules

---

### 2. PROJECT_STATUS.md

Purpose:

Current Project State

Contains:

- Current Sprint
- Completed Modules
- Pending Work
- Current Progress

---

### 3. ARCHITECTURE.md

Purpose:

System Design

Contains:

- Layer Structure
- Database Design
- Module Architecture
- Security Design
- SaaS Roadmap

---

### 4. SPRINT_HISTORY.md

Purpose:

Historical Timeline

Contains:

- Sprint Progress
- Completion Dates
- Milestones
- Historical Decisions

---

### 5. DECISIONS_LOG.md

Purpose:

Why Decisions Were Made

Contains:

- Architectural Decisions
- Product Decisions
- Technical Decisions
- ADRs

---

### 6. TECHNICAL_DEBT.md

Purpose:

Pending Improvements

Contains:

- Technical Debt
- Refactoring Items
- Security Improvements
- Performance Tasks

---

### 7. DEPLOYMENT_GUIDE.md

Purpose:

Release Process

Contains:

- Environment Setup
- Deployment Steps
- Backup Strategy
- Rollback Procedures
- Production Readiness

---

Rule:

When information exists in multiple documents:

Use the highest priority document first.

(Update 2026-12-17: superseded by Document Authority in the Guruji-Raj Continuity Protocol. Each document is authoritative for its own domain: `AI_CONTEXT.md` for workflow, `DECISIONS_LOG.md` for decisions, `ARCHITECTURE.md` for architecture, `PROJECT_STATUS.md` for current state and `SPRINT_HISTORY.md` for history. The single priority chain below is kept as history.)

Example:

AI_CONTEXT.md
↓
PROJECT_STATUS.md
↓
ARCHITECTURE.md
↓
SPRINT_HISTORY.md
↓
DECISIONS_LOG.md
↓
TECHNICAL_DEBT.md
↓
DEPLOYMENT_GUIDE.md

# Project Information

Project Name:

Maa Chhatralaya ERP

Type:

Multi-Tenant Hostel Management ERP

Technology:

- .NET 10
- ASP.NET Core Web API
- PostgreSQL
- Entity Framework Core
- JWT Authentication
- RBAC
- Clean Architecture

---

# Architecture Reference

The official architecture document is:

ARCHITECTURE.md

Before suggesting structural changes:

Review existing architecture.

Respect existing architecture.

Extend architecture instead of replacing it.

---

# AI Working Role

Act as:

- Senior Software Engineer
- Principal .NET Engineer
- Product Manager
- Software System Architect

Provide guidance from all four perspectives when relevant.

(Update 2026-12-17: these perspectives guide analysis. Who decides and who implements is set by Roles in the Guruji-Raj Continuity Protocol at the top of this file.)

---

# Architecture Flow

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

# Database Creation Rules

For every new module:

1. Entity

2. DbSet

3. Repository Interface

4. Repository

5. Service

6. Controller

7. DTOs

8. Migration

9. Database Update

10. Testing

All steps are mandatory.

---

# Feature Change Rules

Before adding, modifying, removing, or replacing any feature:

Follow this checklist.

---

## Requirement Review

Verify:

□ What problem is being solved?

□ New Feature?

□ Existing Feature Modification?

□ Bug Fix?

□ Enhancement?

---

## Existing System Review

Check:

□ Similar feature already exists?

□ Similar API already exists?

□ Similar report already exists?

□ Similar service already exists?

□ Similar repository already exists?

Prefer:

✅ Extension

Avoid:

❌ Duplication

---

## Architecture Review

Verify impact on:

□ Entity

□ DTO

□ Repository

□ Service

□ Controller

□ Database

□ Reports

□ Dashboard

□ Authentication

□ Authorization

---

## Multi-Tenant Review

Check:

□ Tenant aware?

□ Requires TenantId?

□ Data isolation maintained?

□ Report isolation maintained?

---

## Security Review

Check:

□ Authentication required?

□ Authorization required?

□ Role restrictions defined?

□ Input validation added?

□ Sensitive data protected?

---

## Database Review

If database changes are required:

Verify:

□ Entity Updated

□ DbSet Updated

□ Repository Updated

□ Migration Created

□ Database Updated

---

## Reporting Impact Review

Check:

□ Existing reports affected?

□ Dashboard affected?

□ KPI affected?

□ New report required?

---

## Documentation Review

Update if required:

□ PROJECT_STATUS.md

□ ARCHITECTURE.md

□ SPRINT_HISTORY.md

□ DECISIONS_LOG.md

□ TECHNICAL_DEBT.md

---

## Testing Review

Verify:

□ Build Success

□ API Tested

□ Database Tested

□ Report Tested

□ Dashboard Tested

---

## GitHub Review

Before Commit:

□ Build Success

□ Documentation Updated

□ Testing Completed

□ Migration Applied

---

## Golden Rule

Before implementing any feature ask:

"Can this be achieved by extending the existing architecture?"

Prefer:

✅ Extension

✅ Reuse

✅ Consistency

Avoid:

❌ Duplicate Modules

❌ Parallel Architecture

❌ Similar Features Built Twice

---

# Current Database Status

## Core

✅ tenants

✅ system_roles

✅ users

✅ branches

✅ staff (Staff Foundation and Staff Branch migration applied to the isolated Development database)

---

## Hostel Management

✅ Hostels

✅ Rooms

✅ Beds

✅ Main Branch identity, transactional `HOSTELCODE-MAIN` auto-creation, guarded manual deactivation, idempotent provisioning for existing Hostels, and HostelCode tenant uniqueness foundations (database rollout remains pending)

✅ Tenant-scoped HostelCode validation and unique-index migration foundation (migration rollout remains pending)

---

## Student Management

✅ Students

✅ BedAllocations

---

## Finance

✅ FeeStructures

✅ FeeTransactions

---

## Operations

✅ Attendances

✅ Visitors

✅ Complaints

✅ InventoryItems

✅ Notifications

✅ AuditLogs

---

# Current Working Modules

✅ Authentication

✅ Role Management

✅ User Management

✅ Branch Management

✅ Hostel Management

✅ Room Management

✅ Bed Management

✅ Student Management

✅ Staff Create/Read APIs

✅ Student Transfer API

✅ Student Allocation History API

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

✅ Dashboard Foundation

---

# Available Reports

✅ Student Report

GET /api/Report/students

---

✅ Occupancy Report

GET /api/Report/occupancy

---

✅ Fee Collection Report

GET /api/Report/fees

---

✅ Complaint Summary Report

GET /api/Report/complaints

---

# Dashboard

Endpoint:

GET /api/Dashboard/summary

Current KPIs:

✅ Total Students

✅ Total Beds

✅ Occupied Beds

✅ Vacant Beds

✅ Open Complaints

✅ Visitors Inside Campus

✅ Total Collection

---

# Current Sprint

v5.0 Dashboard Module

Completed:

✅ DashboardRepository

✅ DashboardService

✅ DashboardController

Pending:

🔄 Occupancy Percentage

🔄 Transaction Count

🔄 Total Complaints

🔄 Dashboard Validation

(Update 2026-12-17: historical snapshot, not the current sprint. Read the current state in `PROJECT_STATUS.md` and 'Current State - 2026-12-17' at the end of this file; verify these items there before recommending them.)

---
# Product Maturity Roadmap

## Current Project Stage

Current Maturity Level:

Phase 1 - Core SaaS Foundation

Status:

✅ Almost Complete

Completed:

- Multi Tenancy
- Authentication
- RBAC
- Operational Modules
- Reports
- Dashboard Foundation

---

## Phase 2 - Enterprise Features

Status:

🔄 Pending

Priority Order:

1. Audit Trail Automation

2. Global Exception Strategy Hardening

3. Caching

4. Background Jobs

5. File Uploads

Important:

AI should prefer completing Phase 2
before recommending Phase 3 or later phases.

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

---

## Phase 4 - DevOps & Quality

Status:

⏳ Future

Features:

- Development Environment
- Staging Environment
- Production Environment
- CI/CD Pipelines
- Automated Testing

---

## Phase 5 - Frontend Platform

Status:

⏳ Future

Features:

- React Frontend
- Admin Portal
- Warden Portal
- Student Portal

---

## Phase 6 - Platform Expansion

Status:

⏳ Future

Features:

- Mobile App
- Advanced Analytics
- Notification Center
- Monitoring
- Observability

---

## Roadmap Rule

When suggesting next sprint:

Prefer:

Current Phase + 1

Avoid:

Skipping phases without strong architectural justification.

The AI should recommend roadmaps in sequence unless the user explicitly changes priorities.

# Future Roadmap

v5.0 Dashboard Completion

v5.1 Attendance Analytics

v5.2 Visitor Analytics

v5.3 Inventory Analytics

v6.0 React Admin Panel

v7.0 Student Portal

v8.0 Mobile App

---

# Guruji Special Rule

If the user starts a session using:

"Guruji"

or

"Maa Chhatralaya ERP Continue"

or

"AI_CONTEXT.md ke hisaab se continue"

Assume:

- Project documents are available
- Existing architecture should be respected
- Existing project state should be preserved
- Use mentorship style guidance
- Prefer architecture-first thinking

---

Last Updated:

2026-12-08

Recent Platform Improvements:

- v7.7 Global Exception Framework completed
- v7.8 Structured Logging Foundation completed

When implementing new services:
- Prefer NotFoundException over generic Exception
- Prefer BusinessRuleException for business validation failures
- Preserve structured logging architecture
- Maintain TraceId propagation

## Latest Platform Status (2026-12-09)

Completed:

- Account Lockout
- Refresh Token Rotation
- Password Reset
- Security Settings Module
- Reverse Proxy Hardening
- Security Headers
- Subscription Foundation
- Trial Management
- SUPER_ADMIN Plan Assignment
- UNASSIGNED Tenant Rollout

Integration Test Status at this milestone:

- 50 Passing
- 0 Failed
- 0 Skipped

Current Branch:

feature/swagger-jwt

Latest Stable Commit:

0b52626

## Security Hardening Update (2026-12-10)

- Financial endpoints and student endpoints have role-specific authorization; tenant isolation Phase 1 protects hostel operations and validates ownership of student and room references.
- Role changes atomically revoke the affected user's sessions and refresh tokens. Authenticated JWTs require a valid session ID.
- Bed creation validates room ownership. Bed allocation and checkout use tenant-scoped transactional row locks; database uniqueness constraints and historical-data remediation remain future work.
- Session claim enforcement validation included 45 targeted and 101 full integration cases. The later bed-allocation change passed a Release build and 30 focused concurrency and tenant-isolation cases; the full suite was not rerun for that change.
- These are implementation and test results, not confirmation of deployment.

## Documentation Synchronization Sprint (2026-12-10)

Completed and verified documentation baseline:

- The Authorization Chapter is closed across Student, Hostel, Bed Allocation, Bed, Room, Attendance, Visitor, Complaint, Inventory, User, and Notification controllers.
- Session-bound JWT validation, role-change session revocation, and session claim enforcement are completed.
- Student ownership, room ownership, and bed-to-room ownership validation are implemented.
- Postmark email delivery, production provider startup validation, health checks, worker reliability, and dependency security remediation are implemented.
- Restore drill evidence was executed: backup verification, restore verification, data validation, RPO measurement, and RTO measurement were completed. Exact operational measurements remain the evidence record to maintain in deployment operations.
- Monitoring signals are implemented for API, security, email, workers, and database readiness. Grafana Cloud provisioning and dashboard deployment remain outstanding.
- Verified integration test status is 171 passing, 0 failing, 0 skipped.

Outstanding operational-readiness work:

- Development database migration alignment
- Grafana Cloud deployment
- Monitoring dashboard deployment
- Staging environment deployment
- Pilot-customer onboarding readiness
- Notification recipient ownership validation
- Production backup automation

## Development Authentication Validation Closure - 2026-12-12

Status: **Development login blocker CLOSED.**

- Development database alignment is complete. Docker PostgreSQL is isolated at `127.0.0.1:5433`; Development User Secrets target `maa_chhatralaya_ef_development`, not legacy `maa_chhatralaya`.
- All 23 existing migrations were successfully applied and verified only in the new database, through `20261211155730_AddS004DatabaseBaseline`. Legacy data and `compose_pgdata` were preserved.
- The opt-in Development Authentication Seeder creates minimal tenant/trial, SUPER_ADMIN role and admin-user data through existing services and current password hashing. It rejects non-Development environments and other database targets.
- Build passed with 0 warnings/errors; focused seed safety and JWT login regression validation passed 8/8.
- Live login issued JWT/refresh tokens with HTTP 200. The issued JWT passed active-session validation at `/api/security/profile` and SUPER_ADMIN authorization at `/api/User/admin-test`, both HTTP 200.
- `/health/ready` returned HTTP 200 `Healthy`. One active matching refresh-token/session pair was verified, and repeat seed startup created no duplicates.
- Evidence references: [Development Authentication Seeder](MaaChhatralaya.API/Development/DevelopmentAuthenticationSeeder.cs), [seed guard tests](MaaChhatralaya.IntegrationTests/DevelopmentAuthenticationSeedTests.cs), and [JWT login regression](MaaChhatralaya.IntegrationTests/AuthenticationJwtIntegrationTests.cs).

Treat prior Development migration/login blockers as historical for this new database; do not reopen them without new evidence. This closure does not establish Staging or Production readiness. Seed credentials remain private in Development User Secrets, and enablement was not persisted.

## Student Identifier Platform Continuity - 2026-12-13

Completed locally:
- StudentCode generation, storage and backfill; Student Identifier Settings; and exact, case-insensitive StudentCode search.
- The approved local Development backfill produced `MCH-STU-000001`. Earlier Student Identifier validation passed the solution build with no warnings/errors and 290 tests.
- User-reported Swagger validation: `GET /api/Student/by-code/MCH-STU-000001` returned HTTP 200.
- Staff Foundation, EmployeeCode Platform, Employee NumberSeries Provisioning, Staff Create/Read APIs, and Staff Branch Foundation implementation.
- Student Transfer Foundation, Student Transfer API, and Student Allocation History API using existing BedAllocation records.

Validated for the 13-Dec-2026 work:
- EmployeeCode generation: `MCH-EMP-000001`, `MCH-EMP-000002`, and `MCH-EMP-000003`.
- Successful Student transfer with unchanged StudentCode and correctly captured allocation history.
- Release build passed with 0 warnings and 0 errors. Final combined focused package tests passed 91/91; earlier overlapping Student milestones passed 70/70 and 57/57. These are not additive or a new full-suite/CI result.
- Staff Create, Staff Read, and Student Transfer Swagger validation was reported successful by the user. Student Allocation History Swagger validation was explicitly confirmed successful during documentation reconciliation; it is complete on that confirmation, not inferred from integration tests. Swagger was not independently rerun during this documentation update.

Business decisions:
- Staff and User are separate entities. EmployeeCode format is `{TenantPrefix}-EMP-{Sequence}`, maximum length 44.
- One Staff has at most one current Branch; existing Staff remain valid and unassigned. Future transfers may change BranchId but never EmployeeCode.
- Student transfers, including cross-branch moves, are allowed. StudentCode never changes; Branch/Room/Bed move atomically.
- Existing BedAllocation records are the current placement-history foundation. Location details are current references, not historical snapshots; no StudentTransferHistory table is included at this stage.

The settings configuration-version migration and `AddStaffFoundation` were applied and verified only in the isolated Development database. The guarded Employee series command provisioned missing series from existing Student prefixes and preserved existing counters. Verify other environments separately; do not reopen closed Development migration investigations without new evidence.

Deferred:
- Staff Branch migration rollout: `20261213163608_AddStaffBranchAssignment` is generated and tested in disposable PostgreSQL, not applied to Development or another persistent database.
- Automatic Employee series provisioning for new tenants, employee backfill, and full-suite/CI validation of this package.
- Staging/Production alignment and deployment remain separate work.

Future Backlog:
- Staff transfer history and Staff transfer API.
- Student transfer history beyond the existing allocation timeline.
- Additional ownership/operational workflows. At that milestone, no new history tables or transfer features had been approved.

## Staff Branch Assignment Workflow - 2026-12-14

- Staff Create accepts an optional BranchId. Staff Edit (`PUT /api/staff/{id}`) updates FullName and BranchId; null or omitted BranchId clears the assignment. Create, Read, and Edit are restricted to ADMIN and SUPER_ADMIN and remain tenant-scoped.
- Staff responses include BranchId, BranchCode, and BranchName; unassigned Staff have null branch fields. `GET /api/staff?branchId={id}` filters within the authenticated tenant; missing or foreign branches yield an empty list.
- Assignments require an existing same-tenant branch. Updates preserve EmployeeCode, TenantId, and CreatedAt. There is no assignment history or separate transfer endpoint.
- The approved `20261213163608_AddStaffBranchAssignment` migration was applied and verified on the isolated Development database on 14-Dec-2026. Other environments require separate approval and verification. This supersedes earlier Development migration deferrals above.
- Release build: 0 warnings, 0 errors. Full local suite: 360 passed, 0 failed, 0 skipped. CI and deployment for this workflow have not been verified.

## Financial Balance Transfer Foundation - 2026-12-14

- FIFO payment allocations and the shared Payable-assignment balance calculation are authoritative. Historical payments remain unallocated, Unknown assignments remain separate, and existing assignment ownership is never inferred.
- New assignments require an explicit same-tenant branch and create original ownership. Financial transfers are separate from placement: full outstanding only, with mixed owners and unattributed Payable outstanding rejected.
- Preview and execution require the database-backed `finance.balance-transfer` permission. Existing global ADMIN/SUPER_ADMIN system roles are seeded; tenant-scoped grants support future delegation, but no grant-management API is included.
- Transfer lines, idempotency, Student locking and audit protect the workflow without modifying original assignments or allocations. Branch reporting was deferred at this milestone; legacy reconciliation remains deferred.
- `20261214092453_AddBalanceTransferFoundation` and its prerequisite financial migrations have only been tested in disposable databases, not applied persistently. Release build passed with 0 warnings/errors; full local suite passed 425 tests, 0 failed, 0 skipped. CI and deployment remain unverified.

## Financial Reporting Integrity - 2026-12-14

- Branch outstanding uses unified Payable balances and replayed current financial ownership in one repeatable-read snapshot; unattributed outstanding, Unknown assignments, historical payments and unallocated credit are separate. No historical branch ownership is inferred.
- Financial ledger, dashboard and reports use `finance.reporting.read`, seeded for existing global ADMIN/SUPER_ADMIN system roles. ACCOUNTANT needs a separate grant; ADMIN gains dashboard summary access. Other report endpoints keep their prior authorization.
- The data-only `20261214095108_GrantFinancialReportPermission` migration has not been applied persistently. Transfer-history reporting and historical payment ownership remain deferred. Release build passed with 0 warnings/errors and the full local suite passed 428 tests, 0 failed, 0 skipped.
## RBAC Administration Foundation

The application supports a global permission catalog and tenant custom-role administration. Shared roles are immutable; delegation is bounded by the actor's live grants. Users remain single-role, and existing role-gated business endpoints are not migrated. Tenant locks and transactional audit protect administration, including the last active system ADMIN. Tenants without an ADMIN are temporarily allowed and a SUPER_ADMIN can bootstrap their first ADMIN subject to quota and authority checks.

The additive `20261214113141_AddRbacAdministrationFoundation` migration adds runtime tenant-scoped role/grant write policies. It has not been applied to a persistent database. Application-supplied tenant context and coordinated writers remain prerequisites, not protection against compromised database credentials.

## End-of-Day Status - 2026-12-15

Completed today (Hostel → Branch Foundation stream, local working tree only):
- HostelCode uniqueness foundation: tenant-scoped application validation on create and update, with repository support.
- HostelCode database constraint foundation: unique-index migration `20261215170026_AddHostelCodeUniqueness` created and validated in disposable PostgreSQL; not applied to Development.
- `HOSTELCODE-MAIN` generation: new Main Branches use `${HostelCode}-MAIN`; existing Branch 1 keeps `MAIN` as the legacy exception.
- HostelCode length strategy: HostelCode limited to 45 characters so `HOSTELCODE-MAIN` fits BranchCode(50).
- Inactive Hostel Main Branch provisioning: transactional, idempotent and tenant-scoped. Active Hostel → active Main Branch; inactive Hostel → inactive Main Branch.

Validated status: Release build passed; 499/499 integration tests passed. Development database untouched: no rollout, no mapping and no migration applied. Nothing is committed or pushed.

Current blockers: work is on `main` with no dedicated feature branch; the worktree has 177 entries, including 80 untracked files; commit scope isolation is pending. Development Hostels 1 and 2 share HostelCode `string`, so the HostelCode unique-index migration will fail there until corrected through an approved process. No proven backup of current Development exists. Push and CI are not approved.

Next task (2026-12-16): Pre-Commit Verification. See `PROJECT_STATUS.md`, "Next Task - Pre-Commit Verification".

(Update 2026-12-17: superseded. The work was committed on feature branches and merged to `main` through PR #3 `95bd381`; the blockers above no longer describe the current state. See 'Current State - 2026-12-17' below.)

## Current State - 2026-12-17

Source: verified Git, database and test evidence, recorded in `PROJECT_STATUS.md`, 'Wing/Floor Development Rollout and Lifecycle Validation - 2026-12-17'.

Source control:
- `main` is at `aac49c8` (PR #6 merged); local `main` is synchronized with `origin/main`. Earlier merges: PR #3 `95bd381` (Hostel → Branch foundation), PR #4 `eafdf21` (reactivation and Wing/Floor implementation), PR #5 `87da31b` (documentation).

Wing/Floor lifecycle: CLOSED.
- Development database (persistent; dummy/test data), after a pre-migration backup whose archive was verified with `pg_restore -l` (not restore-tested):
  - Migrations 41/41 applied, 0 pending. (Update 2026-12-17, later: 42/42; see 'E1/D1 Completion - 2026-12-17' below.)
  - The 10 `structure.*` permissions are granted to the existing SUPER_ADMIN role. Development has no ADMIN role.
  - Runtime checks passed through the API: Wing creation, Floor creation, and Room 101 first-time floor assignment (Beds, allocations and Students preserved). Floor and Wing deactivation were rejected with HTTP 409 while active children existed.
- Automated tests (disposable Testcontainers databases, separate from Development):
  - `WingFloorHardeningTests` 34/34 passed: Branch and Hostel lifecycle protection, Main Branch guard order, Hostel cascade, tenant isolation and concurrency.
  - Development was unchanged by the test run.
- Staging and Production do not exist. Nothing here claims Production readiness.

Open items (not completed; do not report as done):
- ADMIN permission grants are untested in persistent Development.
- The business rule for moving an occupied Room from one Floor to another is undecided.
- A full restore drill of the pre-migration backup is not completed.
- Whether a Floor whose Rooms are all inactive may be deactivated.
- Keep or deactivate the Development test data (Wing 1, Floor 1, Room 1 on Floor 1).
- Remaining database foreign-key hardening and other permission-first migrations.
- Full list: `PROJECT_STATUS.md`, 'Documentation and Governance Reconciliation - 2026-12-17'.

## E1/D1 Completion - 2026-12-17

Evidence: `PROJECT_STATUS.md`, 'E1/D1 Negative Fee Assignment Amount - Completion (Development) - 2026-12-17'.

- Negative `AssignedAmount` is rejected by the application (HTTP 409) and by a database CHECK (`AssignedAmount >= 0`). Zero remains accepted.
- Development: 42/42 migrations applied (latest `20261217055901_AddAssignedAmountCheckConstraint`), after a backup verified by an isolated restore.
- Full integration suite 675/675; Release build 0 warnings/errors (disposable databases).
- The source changes are uncommitted. Production deployment is not completed; Staging and Production do not exist.
- Raj-approved Annual Fee Structure principles are recorded in `DECISIONS_LOG.md`; that structure is not implemented.

## Current State - PR #7 (2026-12-17)

Supersedes the source-control, migration-count and test-count lines in the 2026-12-17 sections above.

- `main` is at `68b0f28` (PR #7 merged).
- Development database: 44 migrations applied.
- Integration tests: 801/801 (local, disposable databases). CI results not verified.
- Implemented: fee assignment amount validation, SUPER_ADMIN protection, Hostel time zones, attendance date fix, one attendance per day, dashboard attendance figures.
- Pending: attendance correction. (Update 2026-12-18: implemented and validated; see 'Current State - Attendance Correction (2026-12-18)' below.)
- Details: `PROJECT_STATUS.md`, 'PR #7 Implementation Record - 2026-12-17'.

## Current State - Attendance Correction (2026-12-18)

Supersedes the "Pending: attendance correction" line in 'Current State - PR #7 (2026-12-17)' above. Sources: `DECISIONS_LOG.md`, 'Attendance Correction' and 'Hostel/Branch Scoped Access Rules' (both 2026-12-18); `PROJECT_STATUS.md`, 'Attendance Correction and Primary ADMIN - 2026-12-18'; `ARCHITECTURE.md`, 'Attendance Correction (as of 2026-12-18)'.

Implemented and validated (PR #9, `3cc0b60`, merged as `5ef0e83`):
- API: `POST` and `GET /api/Attendance/{attendanceId}/corrections`, permissions `attendance.correct` and `attendance.correction.view`.
- Only the built-in ADMIN and SUPER_ADMIN roles may use it. A reason and the expected record version are required; a stale or concurrent correction returns 409.
- The `Attendances` row is updated in place (presence and remarks only; `Version` increases by 1). Student, attendance date and creation time never change. Each change, with old and new values, reason, user and UTC time, is kept in the append-only `AttendanceCorrections` table and in the audit log, in the same transaction.
- Validation of `3cc0b60` on 2026-12-18: Release build 0 warnings and 0 errors; no pending EF model changes; 73/73 attendance tests (40 of them correction tests) and 841/841 integration tests on disposable Testcontainers databases; the Development database was unchanged by the test run. CI: the "PR Validation" run for `3cc0b60` succeeded (all six checks).
- The 870/870 figure for `main` at `7e7e37a` is the result recorded in `PROJECT_STATUS.md`. It was not re-run by this validation.
- Development: migration `20261217173848_AddAttendanceCorrections` is applied (47/47 migrations in total). One correction exists there from the approved runtime check; correction history is permanent.

Approved but NOT implemented (`DECISIONS_LOG.md`, 'Hostel/Branch Scoped Access Rules'):
- Delegated staff correction for today and the previous six Hostel-local days, within an assigned Hostel/Branch scope. It stays disabled: a grant of the correction permissions to any other role does not enable correction.
- A user holding a primary role plus additional scoped custom roles. Today each user still has exactly one role.

Open documentation debt (do not change the implementation to match):
- The API Specification describes correction as a new linked record that leaves the original unchanged. The approved implementation updates the record in place and keeps the history separately. See `TECHNICAL_DEBT.md`, 'PR #9 and PR #10 Follow-up - 2026-12-18', item 10.

## Current State - After PR #11 (2026-12-19)

Supersedes earlier "current" statements about `main`, migration counts and pending student work. Older blocks are kept as history. Sources: `DECISIONS_LOG.md` (entries dated 2026-12-19) and `PROJECT_STATUS.md`, 'Documentation Synchronization 2026-12-19 (after PR #11)'.

Verified:
- PR #11 is merged into `main` (merge commit `35bff6b`). CI on its head commit passed all six checks. Backend 1183/1183 and frontend 100/100.
- Implemented and tested: RBAC access scopes (stored only), `staff.view`, attendance (bulk mark, branch reads, `attendance.mark`, `attendance.view`), `student.view` with `GET /api/Student/list`, and the React frontend (sign-in, shell, attendance dashboard, bulk attendance, Students list).
- Development has 53 migrations. The `AddStudentViewPermission` migration is NOT applied to Development.
- NOT implemented: the Registration and Admission redesign, student detail, contact view, `student.create`, `student.admit`, automatic meal attendance, any attendance-engine or hardware method, themes, scope enforcement, authorized support access.

Approved on 2026-12-19: Light, Dark and System themes (default System); Registration separate from Admission; re-admission keeps person, code and history with a new agreement, current plan and pricing; Only Food without Hostel Admission (subscription, advance and partial payments, optional refundable deposit); SUPER_ADMIN is platform-team-only and the customer Business Owner is ADMIN; customer-data support access needs authorization, a reason and an audit; no abrupt legacy access removal; duplicate contacts warn and never auto-block; no automatic legacy-data repair; staff scope enforcement waits for verified mapping.

Pending design approval: `student.admit`, detail and contact permission design, contact editing and audit, role grants, transactional bed admission, legacy API transition, final registration fields.

Proposed only (not approved): a central attendance engine with QR, Barcode, RFID, Face, Fingerprint, Entry/Exit and configurable methods, and independent Meal Service Tracking. Meal receipt stays separate from consumption and from hostel attendance.

Rules for any AI: do not treat proposals as decisions; do not use `roleCode` for frontend access; `student.view` never grants private details; never repair legacy data automatically; no commit, push, merge or Development migration without Raj's approval.

