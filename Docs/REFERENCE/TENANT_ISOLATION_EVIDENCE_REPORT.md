# Tenant Isolation Evidence Report

**Scope:** Repository source and targeted disposable-PostgreSQL integration tests.  
**Status:** Partial evidence; tenant isolation is not closed repository-wide.  
**Date:** 2026-12-11

**Recipient-validation update:** Notification creation now checks for an active user in the notification's tenant at the repository boundary, including reminder-worker inserts. Internal complaint, visitor and fee-payment notifications choose the lowest-ID active same-tenant `ADMIN`, falling back to the authenticated actor; explicit recipients are preserved and validated. This is application-level enforcement, not a database constraint or a guarantee against concurrent ownership changes.

## Interpretation

- **Explicit** means a method filters by a supplied tenant ID. It does not by itself prove that every caller supplies the authenticated tenant, that writes are protected, or that referenced rows belong to the same tenant.
- **Scoped lookup before write** means application code retrieves the target with a tenant predicate before updating it. Generic EF `Update`/`Add` and `SaveChanges` methods are not independent tenant boundaries.
- **Global** identifies deliberate or possible cross-tenant access; its use and authorization must be evaluated separately. A global method is not automatically a vulnerability.
- **Evidence not found** means this review did not establish the specified protection or test. It does not prove a deployed system has no such protection.
- This matrix describes the checked-in implementation, not a production database's live catalog, configuration, or data.

## Shared Enforcement Mechanisms

| Mechanism | Evidence and scope |
|---|---|
| EF `HasQueryFilter` | Evidence not found in the DbContext or persistence configurations. [HostelDbContext](../../backend/MaaChhatralaya.Persistence/Contexts/HostelDbContext.cs#L13) applies configurations but defines no global tenant filter. |
| Transaction-local tenant context | [UnitOfWork](../../backend/MaaChhatralaya.Persistence/UnitOfWork.cs#L22) sets `app.tenant_id` transaction-locally when `ExecuteInTransactionAsync` is used. It is not a predicate or an RLS policy, and is not established for all repository operations. Call sites include bed allocation and selected tenant/subscription operations, not all reads and writes. |
| RLS and FORCE RLS | [Policy template](../SQL/s0_04_rls_policy_template.sql#L1) provides `ENABLE`, `FORCE`, `USING` and `WITH CHECK` SQL. [S0-04 migration](../../backend/MaaChhatralaya.Persistence/Migrations/20261211155730_AddS004DatabaseBaseline.cs#L48) installs baseline types and functions, not application-table tenant policies. [Baseline tests](../../backend/MaaChhatralaya.IntegrationTests/DatabaseBaselineTests.cs) verify policy behavior on disposable verification relations, not existing application tables. [SCHEMA.sql](../SQL/SCHEMA.sql#L747) contains another schema's RLS script; execution against the EF application's tables is not established. **Applied RLS on current application tables: evidence not found.** |
| Explicit filters | Individual repository methods below use tenant predicates, with exceptions for global, credential-based, and entity-based operations. |

## Tenant Entity Inventory

The following mapped entities carry their own tenant ID. Repository names refer to the matrix below; aggregate repositories are included where they access the entity.

| Tenant-scoped entity | Repository access |
|---|---|
| `Attendance` | Attendance, Dashboard, Report |
| `AuditLog` | AuditLog |
| `Bed` | Bed, Dashboard, Report, Subscription |
| `BedAllocation` | BedAllocation |
| `Branch` | Branch, Subscription |
| `Complaint` | Complaint, Dashboard, Report |
| `FeeStructure` | FeeStructure |
| `FeeTransaction` | FeeTransaction, Finance, Dashboard, Report |
| `Hostel` | Hostel, Subscription |
| `InventoryItem` | Inventory |
| `Notification` | Notification |
| `PasswordResetToken` | PasswordReset |
| `RecoveryCase` | RecoveryCase |
| `RefreshToken` | RefreshToken, User, PasswordReset |
| `Room` | Room |
| `Student` | Student, Attendance, Dashboard, Report, Subscription |
| `StudentFeeAssignment` | StudentFeeAssignment, Dashboard |
| `TenantSubscription` | Subscription |
| `User` | User, PasswordReset, RefreshToken, Subscription |
| `UserSession` | RefreshToken, User, PasswordReset |
| `Visitor` | Visitor, Dashboard |
| `SystemRole` | Role; `TenantId` is nullable, so roles can be global or tenant-associated. |

`Tenant` is the platform tenant registry, not a child row scoped by another tenant. `SubscriptionPlan` is a platform catalog, while `SubscriptionUsage` is a computed result, not a mapped tenant table. Entity definitions are in [Entities](../../backend/MaaChhatralaya.Domain/Entities/); mapped sets are in [HostelDbContext](../../backend/MaaChhatralaya.Persistence/Contexts/HostelDbContext.cs#L21).

## Repository Isolation Matrix

Common qualifications above apply to every row: no per-row evidence of global EF filters or applied RLS is assumed; UoW context applies only to actual UoW call sites.

| Repository | Tenant-owned data | Enforcement evidence and uncovered paths |
|---|---|---|
| [Attendance](../../backend/MaaChhatralaya.Persistence/Repositories/AttendanceRepository.cs#L27) | Attendance, Student | Explicit tenant predicates on reads and analytics. Add accepts an entity; [service](../../backend/MaaChhatralaya.Application/Services/AttendanceService.cs#L28) sets tenant and validates the student. |
| [AuditLog](../../backend/MaaChhatralaya.Persistence/Repositories/AuditLogRepository.cs#L20) | AuditLog | Explicit tenant filter for recent reads; add trusts its entity. Comprehensive cross-tenant audit read/write evidence not found. |
| [Bed](../../backend/MaaChhatralaya.Persistence/Repositories/BedRepository.cs#L24) | Bed | Explicit tenant filters on lookup, lists, occupancy update and row-lock SQL. Add/update accept entities; service/caller ownership remains relevant. |
| [BedAllocation](../../backend/MaaChhatralaya.Persistence/Repositories/BedAllocationRepository.cs#L19) | BedAllocation | Explicit tenant filters for queries, row locks and ID-based update. Add trusts its entity. Allocation/checkout use [UoW](../../backend/MaaChhatralaya.Application/Services/BedAllocationService.cs#L40); context alone does not enforce isolation. |
| [Branch](../../backend/MaaChhatralaya.Persistence/Repositories/BranchRepository.cs#L19) | Branch | Explicit tenant predicates for lookup/list; add trusts the entity. Dedicated repository-level cross-tenant write evidence not found. |
| [Complaint](../../backend/MaaChhatralaya.Persistence/Repositories/ComplaintRepository.cs#L27) | Complaint | Explicit tenant predicates for ID/list/student reads; entity update relies on caller. Service validates student and scopes resolution lookup. |
| [Dashboard](../../backend/MaaChhatralaya.Persistence/Repositories/DashboardRepository.cs#L18) | Student, Bed, FeeTransaction, Complaint, Visitor, Attendance, StudentFeeAssignment | Explicit predicates in aggregate queries, including defaulter transaction queries. Targeted integration evidence exists for summary/outstanding amounts. |
| [FeeStructure](../../backend/MaaChhatralaya.Persistence/Repositories/FeeStructureRepository.cs#L32) | FeeStructure | Explicit tenant predicates for lookup/list; entity updates/deactivation rely on prior scoped lookup. Cross-tenant API tests exist. |
| [FeeTransaction](../../backend/MaaChhatralaya.Persistence/Repositories/FeeTransactionRepository.cs#L20) | FeeTransaction | Explicit tenant predicate for student history; add trusts the entity. Payment tests cover foreign student denial and tenant history. |
| [Finance](../../backend/MaaChhatralaya.Persistence/Repositories/FinanceRepository.cs#L18) | FeeTransaction | Explicit tenant predicate for student totals. Direct two-tenant finance-endpoint proof not found. |
| [Hostel](../../backend/MaaChhatralaya.Persistence/Repositories/HostelRepository.cs#L28) | Hostel | Explicit tenant filters for reads, updates and deactivation. Creation can be platform-directed; tests cover scoped reads/writes and intentional platform creation. |
| [Inventory](../../backend/MaaChhatralaya.Persistence/Repositories/InventoryRepository.cs#L27) | InventoryItem | Explicit tenant predicates for lookup/list; add/update trust the entity. [InventoryService.UpdateAsync](../../backend/MaaChhatralaya.Application/Services/InventoryService.cs#L62) updates a supplied entity without an independent tenant lookup; no controller update endpoint was identified. Restrict or validate future/internal callers. |
| [Notification](../../backend/MaaChhatralaya.Persistence/Repositories/NotificationRepository.cs#L20) | Notification | Reads and mark-read lookup use both tenant and recipient. Add validates that the recipient is active and belongs to the notification tenant; update relies on the scoped lookup. Direct database writes and concurrent ownership changes remain outside this check. |
| [PasswordReset](../../backend/MaaChhatralaya.Persistence/Repositories/PasswordResetRepository.cs#L17) | User, Tenant, PasswordResetToken, RefreshToken, UserSession | Global pre-auth identifier/token-hash lookup; later operations resolve the owner and use tenant/user predicates. Authentication-specific global lookup is not equivalent to tenant filtering; verify credential lifecycle and role model separately. |
| [RecoveryCase](../../backend/MaaChhatralaya.Persistence/Repositories/RecoveryCaseRepository.cs#L30) | RecoveryCase | Tenant overload and ID lookup explicitly filter. Parameterless `GetAllAsync` is global and is used by [promise-to-pay worker](../../backend/MaaChhatralaya.Application/Services/PromiseToPayReminderService.cs#L34); API service uses tenant overload. New tests cover scoped lists and cross-tenant status mutation. |
| [RefreshToken](../../backend/MaaChhatralaya.Persistence/Repositories/RefreshTokenRepository.cs#L17) | RefreshToken, UserSession, User, Tenant | Token-hash/family lookups are global pre-auth operations; session/user operations contain tenant predicates and/or resolve ownership from the token. Full method-by-method tenant and concurrent credential-flow proof remains open. |
| [Report](../../backend/MaaChhatralaya.Persistence/Repositories/ReportRepository.cs#L19) | Student, Bed, FeeTransaction, Complaint, Attendance | Explicit tenant predicates on report queries. Student and fee reports now have two-tenant tests; other reports and their joins remain to be tested. |
| [Role](../../backend/MaaChhatralaya.Persistence/Repositories/RoleRepository.cs#L19) | SystemRole | `GetAllAsync` and `GetByIdAsync` do not filter nullable `TenantId`. Platform-only call paths must be confirmed against intended global/tenant role semantics; no tenant isolation proof. |
| [Room](../../backend/MaaChhatralaya.Persistence/Repositories/RoomRepository.cs#L28) | Room | Explicit tenant predicates on reads; updates/deactivation accept entities and depend on prior scoped lookup. Room creation tests cover foreign branch denial. |
| [Student](../../backend/MaaChhatralaya.Persistence/Repositories/StudentRepository.cs#L26) | Student | Explicit tenant predicates on reads and row locks; entity update/deactivation depend on prior scoped lookup. Creation validates branch/room/bed ownership; hierarchy consistency and database constraints are separate gaps. |
| [StudentFeeAssignment](../../backend/MaaChhatralaya.Persistence/Repositories/StudentFeeAssignmentRepository.cs#L27) | StudentFeeAssignment | Explicit tenant filters on active lookups. `GetDueForReminderAsync` intentionally searches all tenants for a worker; add trusts entity, and caller validates student and fee structure. |
| [Subscription](../../backend/MaaChhatralaya.Persistence/Repositories/SubscriptionRepository.cs#L17) | TenantSubscription, User, Student, Branch, Hostel, Bed; platform Tenant and SubscriptionPlan | Explicit tenant key on subscription and usage queries. Plan catalog is global; platform operations may select target tenants. Add accepts entity and caller authorization must be checked. |
| [Tenant](../../backend/MaaChhatralaya.Persistence/Repositories/TenantRepository.cs#L17) | Platform Tenant registry | Global list/add and ID lookup, not tenant-child isolation. Platform-only access is an authorization boundary, not a tenant predicate. |
| [User](../../backend/MaaChhatralaya.Persistence/Repositories/UserRepository.cs#L19) | User, RefreshToken, UserSession | `GetByIdAsync` is scoped; credential username/lockout methods and `GetAllAsync` are global. Role assignment locks by user ID without a caller-tenant predicate; subsequent session operations use the selected user's tenant. Verify intended platform-wide authority. Entity-based update uses the entity's tenant, not independently the caller's. |
| [Visitor](../../backend/MaaChhatralaya.Persistence/Repositories/VisitorRepository.cs#L27) | Visitor | Explicit tenant predicates on ID/student reads. Entity update relies on scoped checkout lookup; check-in validates student ownership. |

## Existing and New Runtime Evidence

| Evidence | What it establishes | Limit |
|---|---|---|
| [Hostel tests](../../backend/MaaChhatralaya.IntegrationTests/HostelTenantIsolationTests.cs#L19), [fee-structure tests](../../backend/MaaChhatralaya.IntegrationTests/FeeStructureTenantIsolationTests.cs#L19), [fee-collection tests](../../backend/MaaChhatralaya.IntegrationTests/FeeCollectionTenantIsolationTests.cs#L18) | Selected two-tenant reads/writes and foreign student denial. | Not all repository methods or relationships. |
| [Student](../../backend/MaaChhatralaya.IntegrationTests/StudentTenantIsolationTests.cs#L19), [Room](../../backend/MaaChhatralaya.IntegrationTests/RoomTenantIsolationTests.cs#L19), [Bed](../../backend/MaaChhatralaya.IntegrationTests/BedTenantIsolationTests.cs#L19), [Bed allocation](../../backend/MaaChhatralaya.IntegrationTests/BedAllocationTenantIsolationTests.cs#L17) | Selected same-tenant creation and foreign-reference denial; allocation paths. | Does not prove isolation for every entity mutation. |
| [Dashboard tests](../../backend/MaaChhatralaya.IntegrationTests/DashboardTenantIsolationTests.cs#L18) | Selected tenant A/B summary and outstanding totals. | Not all reporting paths. |
| [RBAC tests](../../backend/MaaChhatralaya.IntegrationTests/RbacIntegrationTests.cs#L514) | Selected operational and notification ownership/tenant cases. | Not all repository methods or related entities. |
| [Recipient tests](../../backend/MaaChhatralaya.IntegrationTests/NotificationRecipientIntegrationTests.cs) | Active same-tenant and explicit internal recipient acceptance; foreign, missing and inactive recipient denial; deterministic admin and actor fallbacks; invalid reminder recipient rejection. | Does not verify database constraints or concurrent ownership changes. |
| [New evidence tests](../../backend/MaaChhatralaya.IntegrationTests/TenantIsolationEvidenceTests.cs#L21) | Two-tenant student/fee report results; recovery list isolation and foreign status change rejected with unchanged foreign row. | Does not prove all reports, missing tenant context, database RLS, or all repositories. |
| [S0-06 tests](../../backend/MaaChhatralaya.IntegrationTests/DatabaseBaselineTests.cs) | RLS template, transaction-local context, role and append-only behavior on disposable verification relations. | Not proof of applied policies on production/application tables. |

Release build: **passed**, 0 warnings, 0 errors. Focused tenant-isolation suite, including both new tests: **22 passed, 0 failed, 0 skipped**, test-runner duration 7 seconds. Tests used a disposable PostgreSQL Testcontainer. A process-scoped, nonfunctional connection-string placeholder satisfied startup parsing; `ApiFactory` replaces the test DbContext with the container connection. No persistent database migration was run.

Recipient-validation follow-up: Release build **passed**, 0 warnings and 0 errors; 71 targeted notification, reminder, RBAC, fee and tenant-isolation tests **passed**, with 0 failed and 0 skipped, in 20 seconds of test-runner time.

## Uncovered Paths and Recommended Fixes

1. **RLS / global enforcement — high:** Application-table RLS policy deployment and missing-context fail-closed behavior are not evidenced. Design and review per-table policies, runtime role privileges, transaction context propagation, migration sequencing and explicit platform/system exceptions before any database changes. Validate against real application tables with runtime-role integration tests.
2. **Notification recipient ownership — application-level fix implemented:** [NotificationController](../../backend/MaaChhatralaya.API/Controllers/NotificationController.cs#L24) accepts `UserId`, [NotificationService](../../backend/MaaChhatralaya.Application/Services/NotificationService.cs#L28) stamps the caller's tenant, and the repository now validates active recipient ownership for request and worker inserts. Add a separately reviewed database constraint and concurrency strategy if a durable cross-writer guarantee is required. Invalid historical worker recipients are rejected and require investigation.
3. **Entity-based writes — high:** Generic repository `Add`/`Update` operations and [InventoryService.UpdateAsync](../../backend/MaaChhatralaya.Application/Services/InventoryService.cs#L62) trust supplied entities. Verify every reachable caller, use caller-derived tenant ownership and tenant-scoped update predicates where appropriate, and add tests for foreign IDs/entities. Do not treat trusted platform/worker paths as tenant requests without an explicit design.
4. **Global and credential paths — medium:** Review platform user/role administration, nullable tenant roles, username/token lookups, and worker-wide reads against documented trust boundaries. Test that tenant-facing callers cannot invoke platform/global behavior and that worker outputs preserve source-tenant ownership.
5. **Incomplete cross-tenant test matrix — medium:** Extend two-tenant tests to audit logs, finance, report variants, recovery creation/reference ownership, subscription usage, role/session operations, missing tenant context, and all relevant create/read/update/delete and related-entity paths. Current results do not prove repository-wide closure.
6. **Cross-tenant reference integrity — medium:** Review composite tenant keys/FKs and service validations for every relationship. Introduce schema changes only through separately approved migration and data-verification work.

No JWT code, authorization policies, migrations, production configuration, or persistent database was changed by this review or the recipient-validation follow-up.
