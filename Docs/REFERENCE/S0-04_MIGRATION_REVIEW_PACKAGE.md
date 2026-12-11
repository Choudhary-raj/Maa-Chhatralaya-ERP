# S0-04 Migration Review Package

**Status:** Governance approved; generated artifacts are ready for review
**Scope:** S0-04 database baseline primitives only
**Execution status:** Artifacts were generated for review only. No migration, provisioning script, or database update was executed.

This package consolidates the [pre-implementation decisions](./S0-04_PRE_IMPLEMENTATION_DECISIONS.md) and [migration design specification](./S0-04_MIGRATION_DESIGN_SPECIFICATION.md), against [Implementation Plan §11.2, S0-04](../MASTER/IMPLEMENTATION_PLAN_v1.0.md), [DDS §§1 and 7.2](../MASTER/DDS_v1.0.md), [PRD Appendix K, Part 2](../MASTER/PRD_v1.0.md), and [AAS §§3.5, 4.4, and 4.7](../MASTER/AAS_v1.0.md). The [API specification](../MASTER/API_SPECIFICATION_v1.0.md) is not changed by this database-baseline scope.

**Approval record:** The project owner confirmed that governance reviews are complete and authorized artifact generation. Persistent database execution and provisioning remain out of scope.

## 1. Exact Migration Object Inventory

### Single additive EF Core migration

One migration adds or verifies only the following database objects:

| # | Object | Exact scope | Counts / exclusions |
|---|---|---|---|
| 1 | PostgreSQL extension | `btree_gist` in the approved schema. If the migration identity cannot install it, provisioning installs it first and the migration verifies it. | One extension. No automatic drop; `uuid-ossp` and `pgcrypto` are not S0-04 requirements. |
| 2 | PostgreSQL enum types | The following exact 35 type names in `public`, with labels and order from the approved manifest. | 35 types; no legacy-column conversion. |
| 3 | Row-version trigger function | One reusable function: on update, increment an existing row's `row_version` from its stored value exactly once. | One function; no attachment to existing tables. |
| 4 | Append-only rejection trigger function | One reusable function: reject `UPDATE` and `DELETE` on an explicitly designated append-only relation. | One function; no attachment to the current audit table. Runtime privileges separately deny update/delete/truncate. |
| 5 | EF migration-history entry | EF records the new migration on the explicitly approved target, under the migration identity. | One entry, only after successful migration completion. |

#### Exact enum names and labels

| Type | Ordered labels |
|---|---|
| `tenant_status_enum` | Active, Suspended |
| `subscription_status_enum` | Activated, Expired, Suspended |
| `bed_type_enum` | Single, BunkUpper, BunkLower |
| `attendance_type_enum` | In, Out, RollCall |
| `attendance_source_enum` | Biometric, Rfid, Qr, Barcode, Manual |
| `meal_slot_enum` | Breakfast, Lunch, EveningSnacks, Dinner |
| `lunch_location_enum` | HostelDining, SchoolBulkContainer, IndividualTiffin |
| `visitor_type_enum` | Parent, Relative, Courier, Vendor, Other |
| `ticket_priority_enum` | Normal, High, Critical, Emergency |
| `account_head_type_enum` | Asset, Liability, Income, Expense |
| `audit_scope_enum` | Tenant, Platform, SupportAccess, System |
| `audit_retention_category_enum` | Operational, Financial, Platform, SupportAccess |
| `approval_request_type_enum` | Discount, Refund, PenaltyWaiver, DepositAdjustment, CapacityOverride, PeriodReopen |
| `notification_channel_enum` | Sms, WhatsApp, App, Email |
| `usage_metric_type_enum` | Login, ModuleUse, StaffActivity, FeatureUse |
| `user_type_enum` | Platform, Staff, Parent, Student |
| `user_login_status_enum` | Active, Locked, Exited |
| `staff_category_enum` | Office, Kitchen, Temporary, Housekeeping, Security |
| `vendor_category_enum` | Grocery, Maintenance, Service, Other |
| `period_lock_type_enum` | Day, Month, Year |
| `period_lock_status_enum` | Locked, Reopened |
| `lead_source_enum` | WalkIn, Referral, ExistingParent, SocialMedia, Website, Agent, SchoolReference, Advertisement |
| `follow_up_type_enum` | Call, Meeting, Visit, Sms, WhatsApp, Email, Note |
| `document_type_enum` | Photo, IdProof, SchoolCollegeId, Medical, Aadhaar, Pan, PoliceVerification, RentAgreement, License, IncidentEvidence, Other |
| `consent_type_enum` | Parent, Medical, EmergencyTreatment, HostelRules, PrivacyPolicy |
| `consent_status_enum` | Active, Expired, Revoked |
| `session_revoke_reason_enum` | Logout, RoleChanged, UserLocked, UserExited, PasswordChanged, TokenReuseDetected, AdminRevoked, Expired |
| `discount_reason_enum` | Siblings, OneTimePayment, Other |
| `fee_effective_mode_enum` | Immediate, NextBillingCycle, Custom |
| `outbox_status_enum` | Pending, Processed, Dead |
| `sequence_type_enum` | CustomerCode, ReceiptVoucher, PaymentVoucher, JournalVoucher, ContraVoucher, LeadNumber, EmployeeCode, SubscriptionInvoice |
| `leave_approval_status_enum` | Requested, Approved, Rejected, Cancelled |
| `payment_mode_enum` | Cash, BankTransfer, Upi, Cheque, Card |
| `system_ledger_role_enum` | Cash, Bank, AccountsReceivable, FeeIncome, PenaltyIncome, FineIncome, DamageRecoveryIncome, DiscountAllowed, SecurityDepositLiability, TokenAdvanceLiability, StockInHand, RationExpense, VendorPayable |
| `education_level_enum` | School, College, Coaching, Other |

**Existing-object rule:** Before adopting any existing extension or type, inspect its schema, ordered labels/version, owner, and dependencies. An incompatible definition or unexpected schema stops the migration. Do not silently skip, shadow, convert, replace, or drop it.

### Separate artifacts and runtime behavior—not EF migration objects

- **Roles and grants:** Separate, controlled provisioning establishes `maa_chhatralaya_app` (runtime) and `maa_chhatralaya_migrator` (migration). A separate authorized provisioning administrator handles role creation and any required extension privilege.
- **Tenant context:** Persistence binds validated tenant identity to an explicit transaction using transaction-local `app.tenant_id`. No tenant value is stored or initialized by the migration.
- **RLS template:** A versioned, parameterized-by-design policy template uses `app.tenant_id`, enabled and forced RLS, and tenant predicates for visibility and writes. No caller-settable platform bypass. Exercise on disposable relations only.
- **Test relations:** Disposable test setup creates relations, applies the template and attaches the two functions. These are not product tables and are discarded with the isolated test database.

The migration does **not** create or alter legacy business tables, attach policies or triggers to existing relations, seed data, modify credentials, convert existing columns, or rewrite migration history.

## 2. Exact Files to Be Created or Modified

This table records the approved generation plan. The exact files actually created or modified in this task are listed in §7.

| Action | Exact path | Purpose |
|---|---|---|
| Create | `Docs\SQL\s0_04_role_bootstrap.sql` | Provisioning-only role and grant artifact, after role names and ownership boundaries are approved. Credentials are supplied externally; no secret values in the file. |
| Create | `Docs\SQL\s0_04_rls_policy_template.sql` | Reviewed reusable policy template; applied only to disposable test relations in S0-04. |
| Create | `Docs\REFERENCE\S0-04_ENUM_MANIFEST.json` | Reviewable record of the 35 exact type names, `public` schema, and ordered labels. Migration operations remain self-contained and do not load this file at deployment. |
| Create | `backend\MaaChhatralaya.Persistence\Migrations\<timestamp>_AddS004DatabaseBaseline.cs` | Single additive EF migration containing the extension verification/install, enums, and reusable trigger functions. Timestamp/name assigned at implementation. |
| Not created | `backend\MaaChhatralaya.Persistence\Migrations\20261211155730_AddS004DatabaseBaseline.Designer.cs` | Migration attributes are declared on the migration class. This baseline adds no EF-mapped model changes, so no generated target-model companion is needed. |
| Not modified | `backend\MaaChhatralaya.Persistence\Migrations\HostelDbContextModelSnapshot.cs` | No EF-mapped entities or columns were added; preserve the current snapshot unchanged. |
| Modify | `backend\MaaChhatralaya.Persistence\DependencyInjection.cs` | Register the approved runtime connection and Persistence tenant-context support without exposing migration credentials to API services. |
| Modify | `backend\MaaChhatralaya.Persistence\UnitOfWork.cs` | Establish the tenant context in the explicit tenant-scoped transaction boundary before its first tenant-scoped statement. |
| Modify | `backend\MaaChhatralaya.Application\Common\ICurrentUserService.cs` | Only if the approved tenant-context contract requires a missing typed identity member; avoid unrelated claim changes. |
| Modify | `backend\MaaChhatralaya.Persistence\HostelDbContextFactory.cs` | Remove hard-coded/fallback target selection and require the explicit migration target and migration connection. |
| Delete only with separate explicit approval | `backend\MaaChhatralaya.Persistence\Contexts\HostelDbContextFactory.cs` | Remove the duplicate design-time factory after confirming no callers depend on it; retain `backend\MaaChhatralaya.Persistence\HostelDbContextFactory.cs` as the single explicit-target factory. If deletion is not approved, resolve EF factory discovery unambiguously before migration generation and update this file list for review. |
| Modify | `backend\MaaChhatralaya.IntegrationTests\PostgresFixture.cs` | Maintain isolated PostgreSQL setup while separating migration/setup/cleanup identity from restricted runtime assertions. |
| Create | `backend\MaaChhatralaya.IntegrationTests\DatabaseBaselineTests.cs` | Disposable catalog, effective-role, transaction-context, RLS, row-version, and append-only contract tests. |
| Modify | `backend\DEPLOYMENT_GUIDE.md` | Document explicit target selection, provisioning versus migration roles, credential isolation, rehearsal and rollback gates. |

**Scope note:** This file list deliberately does not include every repository that currently opens its own database transaction. S0-04 does not activate RLS on the existing tables. A complete conversion of those legacy transaction paths must precede any later policy activation on the corresponding tables and be planned as table-by-table adoption work. If implementation reveals a required S0-04 dependency beyond this list, stop and return it for review rather than silently expanding scope.

## 3. Upgrade Sequence

1. **Approve this package and its prerequisite decisions.** Confirm enum scope, roles, schema, target strategy, credentials, and legacy boundary.
2. **Select an isolated disposable target.** Record PostgreSQL version, database name, host/container identity, and expected starting migration head. Persistent environments are excluded.
3. **Run a read-only preflight.** For upgrade rehearsal, inspect EF migration history, role identities/attributes/membership/effective grants, current schema ownership, extension placement, enum schemas/ordered labels/owners/dependencies, and existing function names.
4. **Provision separately.** An authorized setup identity prepares runtime and migration roles. Install `btree_gist` with that identity if the migrator cannot do so. Never promote the runtime role.
5. **Generate and review exactly one additive EF migration.** Verify it contains only the inventory in §1, has no legacy business-table operations, and targets no hard-coded connection.
6. **Run the upgrade rehearsal.** Apply the current migration chain through its existing head, then run the baseline migration as `maa_chhatralaya_migrator`.
7. **Inspect post-migration catalog.** Verify only approved extension/type/function changes and the new EF migration-history entry. Compare legacy relations and data with the preflight inventory.
8. **Run runtime contract tests.** Connect as `maa_chhatralaya_app`; exercise tenant context, RLS template, row-version function, append-only function, and privilege restrictions on disposable relations.
9. **Run the fresh-install rehearsal.** Install the complete migration chain into a second empty disposable database, then confirm the same baseline objects and run the restricted tests.
10. **Retain evidence and discard disposable targets.** Record identities and observed checks. Do not report a persistent database as migrated or verified.

## 4. Rollback Sequence

### Disposable failure

1. Stop at the first discrepancy; record the exact step, identity, target, and catalog state.
2. Do not loosen permissions or skip incompatible objects to force a pass.
3. Discard and recreate only the disposable database/container through its isolated test lifecycle.
4. Review the migration artifact, then rerun both upgrade and fresh-install paths plus restricted-role tests.

### Application rollback after baseline objects exist

1. Roll back application binaries/configuration independently if needed.
2. Retain the compatible additive extension, types, trigger functions, and migration history.
3. Do not disable RLS, weaken grants, or supply migration/admin credentials to the application as a recovery measure.

### Database object removal

1. Object removal is not the default rollback and is not authorized by this package.
2. Before removal, inventory dependent objects, application versions, target identity, backup/recovery readiness, ownership, and required privileges.
3. Obtain separate explicit approval. Prefer a reviewed forward correction where dependencies or shared objects exist.
4. Never automatically drop `btree_gist`, pre-existing or shared enum types, shared trigger functions, or migration history.

For any future persistent rollout, migration failure or partial state requires read-only catalog inspection before remediation; do not assume every PostgreSQL provider rolls back extension/type changes identically.

## 5. Verification Sequence

1. **Identity and target:** Confirm connection identity, database, server/container, PostgreSQL version, and expected EF migration head before and after each run.
2. **Role catalog:** Verify effective attributes, membership/inheritance, ownership, schema privileges, `PUBLIC`, default privileges, and that runtime cannot assume migration or administrator privileges.
3. **Extension:** Verify `btree_gist` schema and installed version. Confirm no unintended extension removal.
4. **Enums:** Verify exactly 35 names in `public`, with labels and order byte-for-byte equivalent to the approved manifest. Prove matching existing definitions are handled safely and incompatible definitions abort.
5. **Change scope:** Compare pre/post catalog and data. Confirm no legacy business table, column, constraint, data, migration history, or trigger attachment changed; confirm only the one new migration-history entry was added.
6. **Tenant transaction context:** On one reused physical connection, verify the positive validated tenant is bound before protected statements, foreign and missing contexts fail closed, and context does not survive commit or rollback.
7. **RLS:** On a disposable two-tenant relation, verify RLS is both enabled and forced. Runtime can read/write its own tenant; foreign reads are invisible; foreign inserts and tenant reassignment are rejected; inspect stored state after denied writes. Confirm no platform bypass setting exists.
8. **Row-version:** Verify test row begins at 1, each successful update advances exactly once, and rollback leaves the stored version unchanged.
9. **Append-only:** Prove insert succeeds for the authorized test writer. With a controlled test identity that otherwise has row-level mutation permission, prove the function rejects update and delete. Independently prove runtime privileges deny update, delete, and truncate.
10. **Two-path acceptance:** Repeat all applicable catalog and behavior checks on both the upgrade rehearsal and a fresh-install rehearsal. Any mismatch blocks acceptance.
11. **Evidence:** Record actual role identities, target identity, catalog checks, expected/observed results, test run identifiers, and clean-up outcome. Never place credential values in evidence.

## 6. Risk Assessment

| Severity | Risk | Mitigation / gate |
|---|---|---|
| **Critical** | Runtime identity or inherited grants permit superuser, `BYPASSRLS`, ownership, delete, truncate, or role assumption. | Verify effective privileges, not just role flags. Block test acceptance if the real runtime identity is not proven. |
| **Critical** | An incompatible or unexpected existing enum is silently accepted, shadowed, or replaced. | Strict catalog preflight; stop without automatic conversion or drop. |
| **High** | Tenant context is omitted, set after the first query, or leaks through pooled connections. | Central transaction contract plus missing-context, rollback, commit, and same-connection reuse tests. |
| **High** | The policy template protects reads but allows foreign inserts or tenant reassignment, or a platform override bypasses it. | Exercise `USING` and write checks with two tenants; prohibit caller-settable bypass; verify forced RLS. |
| **High** | A privileged fixture makes RLS tests pass without exercising the runtime identity. | Keep setup and cleanup separate; assert the actual restricted login for every runtime test. |
| **High** | Wrong database is modified because design-time configuration falls back to a hard-coded or ambient connection. | Require explicit target and migration connection; verify identity immediately before execution; reject missing/ambiguous targets. |
| **High** | Extension installation requires privileges unavailable to the migration role. | Pre-provision with an authorized administrator when required; migration verifies extension; never elevate runtime. |
| **High** | Destructive rollback removes shared enums, extension, trigger functions, or migration history with dependents. | Additive-first rollback; retain compatible objects; require dependency inventory and separate approval for removal. |
| **Medium** | Row-version trigger passes but stale-write detection is absent from application updates. | Scope trigger verification to S0-04; require future API/EF version adoption before claiming endpoint concurrency protection. |
| **Medium** | Append-only trigger test passes only because the test identity lacks UPDATE/DELETE. | Independently test trigger rejection using a controlled identity with row mutation privileges, and separately test runtime grants. |
| **Medium** | Applying the template to legacy tables before all code paths establish transaction context causes failures or unsafe exceptions. | No legacy policy activation in S0-04; perform table-by-table adoption before each later activation. |

## Approval Checklist

- [x] Pre-implementation governance decisions approved for artifact generation.
- [x] Exact one-migration object inventory and separate provisioning artifacts used.
- [x] S0-04 versus later legacy-adoption boundary preserved.
- [x] Upgrade, rollback, and verification sequences supplied for review.
- [x] Persistent database execution remains unapproved and out of scope.

## 7. Generated Artifact Status

| Action | Exact path | Result |
|---|---|---|
| Create | `backend\MaaChhatralaya.Persistence\Migrations\20261211155730_AddS004DatabaseBaseline.cs` | One additive migration; no historical migration modified. Its `Down` deliberately refuses destructive rollback. |
| Create | `Docs\REFERENCE\S0-04_ENUM_MANIFEST.json` | Exact 35-type manifest, also consumed by integration verification. |
| Create | `Docs\SQL\s0_04_role_bootstrap.sql` | Explicitly gated role setup; contains no credentials. |
| Create | `Docs\SQL\s0_04_rls_policy_template.sql` | RLS template restricted to the disposable `s0_04_verification` relation. |
| Create | `Docs\SQL\s0_04_rollback_disposable.psql` | Opt-in teardown for the specifically named disposable integration database only; not a persistent rollback. |
| Create | `backend\MaaChhatralaya.IntegrationTests\DatabaseBaselineTests.cs` | Catalog, role, transaction-local context, forced-RLS, row-version, and append-only verification scaffolding. |
| Modify | `backend\MaaChhatralaya.IntegrationTests\PostgresFixture.cs` | Keeps historical migrations under setup identity and applies the new baseline through the separate migrator identity when tests are run. |
| Modify | `backend\MaaChhatralaya.IntegrationTests\MaaChhatralaya.IntegrationTests.csproj` | Copies the enum manifest and RLS template for integration verification. |
| Modify | `backend\MaaChhatralaya.Persistence\UnitOfWork.cs` | Sets validated positive tenant ID transaction-locally; absent/non-positive tenant context is cleared so RLS fails closed. |
| Modify | `Docs\REFERENCE\S0-04_PRE_IMPLEMENTATION_DECISIONS.md` | Records governance approval for artifact generation only. |
| Modify | `Docs\REFERENCE\S0-04_MIGRATION_DESIGN_SPECIFICATION.md` | Records approval and implementation review status. |
| Modify | `Docs\REFERENCE\S0-04_MIGRATION_REVIEW_PACKAGE.md` | Records generated artifacts and the unchanged execution gate. |

`HostelDbContextModelSnapshot.cs` and every historical migration remain unchanged because this baseline adds no EF-mapped entities or columns. No legacy business table receives RLS or a trigger.

The existing design-time factories remain unchanged. Do not invoke EF tooling against a persistent target until the hard-coded factory paths identified in §2 are resolved through the separately approved explicit-target configuration.

### Verification checklist

- [ ] Review the migration SQL and generated object names against the manifest; verify a schema/type mismatch aborts without replacement.
- [ ] Review role attributes, role membership checks, grants, default privileges, and external credential provisioning.
- [ ] Verify `app.tenant_id` is set before operation code and is cleared by transaction commit/rollback on a reused connection.
- [ ] Verify the disposable policy has both `ENABLE` and `FORCE`, hides foreign rows, and rejects foreign writes.
- [ ] Verify row version starts at 1, increments once, and rolls back with its transaction.
- [ ] Verify append-only trigger rejection independently from runtime privilege denial of delete/truncate.
- [ ] Verify the fixture runs the existing migration chain as setup identity and the baseline migration as `maa_chhatralaya_migrator`.
- [ ] Verify the disposable teardown's database/user/opt-in checks; never run it against a persistent environment.
- [ ] Confirm no migration, provisioning script, or database update was executed as part of this artifact-generation task.
