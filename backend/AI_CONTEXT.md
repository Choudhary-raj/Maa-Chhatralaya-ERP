# Maa Chhatralaya ERP - AI Context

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

---
Security Priorities

Before production deployment:

1. Move JWT Secret from appsettings.json
2. Review rate-limiting limits and deployment behavior
3. Implement Account Lockout
4. Add Security Headers
5. Perform Security Review

Never store production secrets in source control.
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

---

## Hostel Management

✅ Hostels

✅ Rooms

✅ Beds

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
- The approved local Development backfill produced `MCH-STU-000001`. The latest solution build passed with no warnings or errors and 290 tests passed.
- User-reported Swagger validation: `GET /api/Student/by-code/MCH-STU-000001` returned HTTP 200.

The settings configuration-version migration was tested in disposable databases; it had not been applied to a persistent database at the last verified checkpoint. Verify deployment state separately before rollout.

Next planned work:
- Staff Foundation Design, including unresolved decisions.
- Staff Foundation MVP implementation after design and schema approval.