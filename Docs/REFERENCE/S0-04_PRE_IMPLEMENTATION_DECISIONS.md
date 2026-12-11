# S0-04 Database Baseline: Pre-Implementation Decisions

**Status:** Approved for artifact generation on 2026-12-11
**Gate:** Approval permits preparation of the baseline migration and provisioning artifacts for review. It does not authorize role creation, credential issuance, access to a persistent database, or migration execution.

The project owner confirmed that S0-04 governance reviews are complete and authorized generation of reviewable artifacts. This confirmation does not authorize artifact execution or a persistent database change.

These decisions implement the approved S0-04 Database Baseline Manifest and Implementation Change Plan. The controlling references are [Implementation Plan §11.2, S0-04](../MASTER/IMPLEMENTATION_PLAN_v1.0.md), [DDS §§1 and 7.2](../MASTER/DDS_v1.0.md), and [AAS §§3.5, 4.7 and 6.3](../MASTER/AAS_v1.0.md).

## 1. Exact Enum Scope

The baseline contains **exactly the 35 PostgreSQL enum types in DDS §7.2**, mirrored in [PRD Appendix K, Part 2](../MASTER/PRD_v1.0.md). All 35 baseline types belong to the `public` schema. Labels are case-sensitive and their order below is authoritative. Appendix K, Part 1 remains binding where applicable, but its types are not created by S0-04.

| PostgreSQL type | Labels, in order |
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

An existing type may be adopted only after its schema, name, and ordered labels are verified to match and its ownership and dependencies are reviewed. An incompatible definition or a type in an unexpected schema blocks adoption. Do not silently skip, shadow, convert, or replace it. Legacy business columns remain unchanged.

## 2. Runtime Role Naming

**Exact PostgreSQL login role:** `maa_chhatralaya_app`.

This is the restricted identity for the API and the baseline's runtime tests. It receives only the object privileges needed by the application. It must not be a superuser, bypass RLS, own application objects, change schema or roles, delete business rows, or truncate business tables. It must not inherit or be able to assume a role that restores those privileges. Verify effective access, including privileges granted through `PUBLIC`, rather than relying on role attributes alone.

## 3. Migration Role Naming

**Exact PostgreSQL login role:** `maa_chhatralaya_migrator`.

This identity is reserved for controlled EF migration execution. It manages application schema objects and EF migration history within the approved target. It is not the cluster administrator, has no standing superuser, role-administration, or `BYPASSRLS` privileges, and is never used by the API or background workers. Any ownership or grant prerequisite on a legacy database must be reviewed before execution; do not transfer ownership wholesale to make a run succeed.

## 4. Provisioning Strategy

1. An authorized provisioning administrator verifies the target and establishes both roles, their ownership boundaries, and effective privileges. Role bootstrap is separate from EF and does not embed credentials in versioned artifacts.
2. The deployment identity runs **one additive EF migration** for the approved database primitives: `btree_gist`, the enum types, and the reusable row-version and append-only trigger functions. If the migration role cannot install `btree_gist`, the administrator provisions it first and the migration verifies it. `uuid-ossp` and `pgcrypto` are not S0-04 requirements.
3. Keep the tenant context and RLS template versioned with the baseline. Verify the template, including enabled and forced RLS, on disposable test relations under the runtime role. The baseline does not install policies on legacy business tables.
4. First verify both a fresh database and an upgrade from the current EF migration head in disposable PostgreSQL. Rehearse cleanup there. Persistent rollback prefers reverting the application while retaining compatible additive objects, or applying a reviewed forward fix. Never automatically drop shared extensions, pre-existing types, or objects with dependents.

## 5. Database Target Strategy

| Path | Target decision |
|---|---|
| **Disposable verification** | Use the [integration fixture](../../backend/MaaChhatralaya.IntegrationTests/PostgresFixture.cs) convention: PostgreSQL 16 and `maa_chhatralaya_integration` in an isolated container. Setup, migration, and runtime verification use their designated identities on the same disposable database; the runtime connection is never used for seed or cleanup. |
| **Local development** | Require an explicitly selected database and role for each operation. Neither the existing EF development default nor the Compose default is authority to select a migration target. |
| **Staging and production** | No target is selected or authorized by this document. Before execution, record the environment, server or cluster identity, host, port, database name, intended role, and verified EF migration head in the execution approval. |

PostgreSQL roles are cluster-wide. The exact role names are scoped to a single environment per PostgreSQL role namespace; do not share these login roles across environments on the same cluster. If an intended deployment shares a role namespace, stop and approve an environment-specific naming amendment before provisioning.

The EF design-time path must reject a missing or ambiguous target. It must not fall back to the API connection, hard-coded development settings, or Compose defaults. Verify the actual database and connected role before any migration begins. The API does not run migrations at startup.

## 6. Credential Strategy

| Consumer | Configuration key | Delivery |
|---|---|---|
| API runtime | `ConnectionStrings:DefaultConnection` (`ConnectionStrings__DefaultConnection` in the environment) | Preserve the existing runtime key. Local runtime secrets come from .NET User Secrets or equivalent secret injection; deployed values come from the environment's secret store. The value identifies `maa_chhatralaya_app`. |
| EF design time and deployment migration | `ConnectionStrings:MigrationConnection` (`ConnectionStrings__MigrationConnection` in the environment) | Inject only into the authorized local migration process or deployment migration job. Do not make it available to the API or worker process. The value identifies `maa_chhatralaya_migrator`. |
| Provisioning and disposable setup | Separate administrator credential or managed identity | Provide only to the provisioning operation or isolated test setup. Do not reuse it for runtime validation. |

Credentials are distinct per role and environment. Do not put credential values or complete connection strings in source control, migration artifacts, checked-in environment files, or logs. Rotate credentials through the applicable secret-management process, not through an EF migration.

## 7. Legacy Adoption Boundary

**In S0-04:** Create the additive baseline objects, establish the `app.tenant_id` transaction contract and the RLS template, and prove role separation and database behavior on disposable relations.

**Not in S0-04:** Rewrite migration history; apply the reference schema; rename legacy objects; convert existing status columns; add DDS standard columns or composite tenant keys to legacy tables; repair historical data; attach new triggers or RLS to existing business tables; change authentication or worker flows; create Sprint 1 business tables; or cut a persistent API over to the restricted role.

Legacy adoption requires a separate table-by-table review. Before enabling policies or switching credentials on a persistent database, verify data and ownership, composite references, every affected read and write path, and compatibility with the deployed application. Do not use blanket grants or a platform bypass as a transition mechanism.

## Approval Gate

- The project owner and database reviewer approve the exact catalogue, role names, target-selection rules, credential separation, and legacy boundary in this document.
- After approval, prepare the separate provisioning artifact and **one** additive EF migration for review. Do not amend historical migrations.
- Before any persistent execution, separately approve the generated artifacts, exact target, effective privileges, disposable verification evidence, compatibility, and recovery procedure.
