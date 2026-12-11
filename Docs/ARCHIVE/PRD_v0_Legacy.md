# PRD — Maa Chhatralaya Management Software (SaaS-Ready)

## Vision & Strategy

### 1. Operational Foundation & Primary Reference

* **Primary Reference Model:** Maa Chhatralaya (~100–108 students, 3 floors, 6 flats, 24 rooms, school timing 8:30 AM–4:30 PM, 4-time meal schedule + lunch/tiffin/container bulk delivery).

* **Office-First Governance:** Operational model prioritizing strict owner governance, role-based access control (RBAC), and automated audit workflows to eliminate manual tracking errors.

### 2. Commercial Rollout & Business Modes

* **Commercial Strategy:** Office-first SaaS architecture built and tested at Maa Chhatralaya, then expanded into subscription plans (Basic, Pro, Enterprise) for commercial hostels, PGs, and schools.

* **Selectable Business Modes:**

  1. **Only Hostel Mode:** Residential room/bed management only; mess/kitchen/tiffin delivery features hidden.

  2. **Only Mess / Tiffin Center Mode:** Meal/tiffin plan subscriptions, kitchen inventory, and delivery routes only; room/bed features hidden.

  3. **Combined Mode:** Hostel + External Mess unified under one dashboard, kitchen, accounting/P&L, and staff login, with seamless upgrade/shift between Mess-Only customer and Hostel Resident (preserving customer ID and ledger history).

* **Mode Switch Rule:** Switching business modes preserves all historical data and ledgers while dynamically enabling or hiding module features.

### 3. Academic vs. Financial Session Engine

* **Academic Session Engine:** Supports clear separation and lifecycle across `Current Session`, `Previous Session`, `Session Lock`, `Session Archive`, and `Cross-Session Reporting` so multi-year student history, fee ledgers, annual promotions, and year-end closing remain clean and auditable.

### 4. Data Privacy & Super Admin Support Governance

* **Privacy Modes (`FULL`, `MASKED`, `APPROVAL`):** Supports tenant-level default privacy configurations and controlled cross-tenant support inspection:
  * **`MASKED` (Default Operational Mode):** Masks sensitive PII (such as mobile numbers and document references) and sensitive summaries by default during routine checks.
  * **`FULL` Mode:** Enables complete diagnostic/support visibility only when a mandatory reason is recorded.
  * **`APPROVAL` Mode:** Requires explicit owner/authorized approval before viewing sensitive tenant/student/financial records.
* **Support Access Audit Isolation (`support_access_requests`):** Every `FULL` or `APPROVAL` support access request logs `request_id`, `tenant_id`, `privacy_mode`, `requested_by`, `approved_by`, `reason`, and `approved_at` under `PLATFORM_SUPER_ADMIN` scope—strictly isolated from tenant/owner audit logs.

## Point 01 — User Roles, Permissions & Override Governance

### 1. Platform & Operational Roles

* **Super Admin:** Manage SaaS tenants/hostels, subscription plans/validity, and platform diagnostics. Super Admin has cross-tenant data visibility for support under `FULL`, `MASKED`, or `APPROVAL` modes; every Super Admin access records `Actor`, `Timestamp`, and `Reason` strictly in the Platform Audit Log (`support_access_requests` / Platform Audit Log, visible only to Super Admin and hidden from tenant users).

* **Hostel Owner / Admin:** Multi-branch switching & combined/separate view, accounting/academic year setup, fee/discount approvals, staff creation & custom role permissions, day/month/year lock controls, and full P&L / financial visibility.

* **Warden / Manager & Staff:** Daily operations, attendance, gate-pass, visitor log, admission entry, room/bed allocation, maintenance tickets (no P&L/bank access; hard-delete rights strictly restricted).

* **Mess / Kitchen Incharge:** Meal count by plan (Stay / Breakfast / Lunch / Snacks / Dinner) and lunch location (Hostel dining / School bulk container / Individual tiffin) + ration/grocery stock & vendor linkages.

* **Delivery Staff (Runner):** Route-wise tiffin/container delivery and empty container return tracking.

* **Parent / Student Portal:** Parent-primary portal. Attendance alerts, lunch delivery updates, fee receipts/PDC status, mess menu, and leave/outing requests (student view read-only; leave requests require parent authorization).

### 2. Override Matrix & Operational Governance

| Action / Permission | Primary Authority | Delegated Authority | Audit & Governance Rule |
| ----- | ----- | ----- | ----- |
| **Discount Approval** | Strictly **Owner** | None | Predefined reason mandatory; append-only audit log |
| **Penalty / Fine Waiver** | Strictly **Owner** | None | Waiver note mandatory; reversal voucher posted |
| **Deposit Settlement & Refund** | **Owner** | Delegated **Accountant** | Deduction order: Deposit − Damage − Fine − Fees |
| **PDC Bounce & Replacement** | **Accountant** / **Owner** | Owner Limits | Parent-child cheque chain preserved |
| **Room Shifting & Handover** | **Warden** / **Owner** | **Assistant Warden** (Floor Scope) | Inspection must pass before Bed transitions to Green |
| **Room Capacity Override** | **Owner** | None | Hard capacity validation by default; Owner override requires audit log |
| **Day / Month / Year Lock Reopen** | Strictly **Owner** | None | Mandatory audit log; prevents backdated edits in closed periods |
| **Staff Temporary Handover** | Strictly **Owner** | None | Auto-reverts upon staff return from leave |
| **Staff Exit Auto-Block** | System / **Owner** | None | Immediate session invalidation; Owner-only unlock |
| **Financial Reports & Export** | Strictly **Owner** | Explicitly Permitted Staff | Restricted P&L and Excel/PDF export access |

### 3. Accounting, Data Locking & Receipt Governance

* **Unified Financial Ledger:** CA-ready accounting/ledgers (`account_heads`, `ledgers`, `vouchers`, `voucher_entries`), expense & income tracking, and Profit & Loss reports.

* **Data Locking Rules:** Supports `Day Lock`, `Month Lock`, and `Year Lock` so closed periods cannot be edited casually; reopening is restricted strictly to the **Owner** with mandatory audit logging.

* **Receipt Cancellation & Reversal Rules:** Receipts are never hard-deleted; statuses include `Active`, `Cancelled`, and `Reversed` with mandatory reason and linked adjustment/reversal entries for wrong amounts or duplicate receipts.

* **Vendor Master:** Dedicated vendor entity tracking vendor details, contact, GST, opening balance, and ledger links for kitchen/ration and maintenance vendors.

## Point 02 — Dynamic Property Hierarchy & Live Bed Management

### 1. Property Hierarchy & Scope Isolation

* **5-Level Structure:** `Building / Wing` -> `Floor` -> `Optional Flat / Unit` -> `Room` -> `Bed`.

* **Flat Mode Toggle (`ON / OFF`):** Option to toggle the Flat/Unit level ON or OFF—enabled for properties like **Maa Chhatralaya** (3 floors, 6 flats, 24 rooms) and turned OFF where floors map directly to rooms or beds.

* **Tenant & Scope Isolation:** All records remain strictly isolated within their `TENANT`, and floor-scoped staff (e.g., Assistant Warden) only see their assigned floors.

### 2. Setup, Capacity Locks & Roommate Rules

* **Bulk Room & Bed Generator:** Tool to generate floors, rooms, and beds in bulk for faster setup.

* **Room & Bed Tagging:** Support for package pricing or room/seater-wise rent, `AC / Non-AC` room tags, and `Single Bed` or `Bunk Bed (Upper / Lower)` bed tags.

* **Strict Gender Lock:** Strict `Boys / Girls` gender lock at Building/Wing, Floor, or Room level. **Gender lock remains locked at all times** (occupied or vacant) to prevent wrong allotment; plus phase-wise floor lock and batch-based roommate matching.

* **Hard Room Capacity Validation:** Prevents allocating more students than room/bed capacity unless explicitly overridden by the **Owner** with audit logging.

### 3. Live 5-Color Bed Map

* **Green (Available):** Vacant bed ready immediately for admission after handover/inspection verification.

* **Yellow (Reserved / Future Joining / Token):** Bed reserved under a token booking or confirmed admission with future joining date (e.g., admission today, joining after 1 month). Bed remains `Yellow` until actual check-in.

* **Red (Occupied):** Occupied bed upon actual check-in. Clicking shows student photo, name, class/batch, fee status, and attendance.

* **Blue (Notice Period / Inspection Pending):** Bed under vacate notice or vacated bed where Warden/Owner inspection is pending. Bed cannot transition to `Green` without clean handover approval.

* **Grey (Maintenance / Closed):** Dedicated status for repairs (AC, bed, paint) or closed floors/rooms.

* **Concurrent Booking Lock (First-Save Wins):** If two operators attempt to book/lock the same bed simultaneously, system commits the first save and notifies the second operator that the bed has been locked.

### 4. Transfers, Assets & Maintenance

* **Room / Bed Shifting History:** Full history of mid-session room/bed changes with effective dates and pro-rata fee adjustment entries.

* **Asset & Inventory Tagging:** Room/bed inventory tracking with pre-configured default fine rules (Owner waiver required).

* **Maintenance Tickets, Sub-Meter & QR:** Maintenance tickets, optional sub-meter readings, and room/bed QR codes.

## Point 03 — Admission Form, Student Profile & Custom Fees / PDC Engine

### 1. Office-First Admission, Unique ID & Bed Lock Sync

* **Office-Controlled Workflow:** Admission form entry, bed mapping (`Point 02`), and fee setup follow a structured office workflow.

* **Tenant Unique Student ID:** Auto-generated unique student number per tenant (`UNIQUE (tenant_id, customer_code)`) that is never reused, avoiding duplicate IDs across sessions or scale while allowing independent code series across tenants.

* **Token (`Yellow`) vs. Actual Check-in (`Red`):** Token payment retains bed in `Yellow` state with due/follow-up date. Token expiry triggers parent reminders and Owner actions: **Confirm Admission**, **Extend Date**, or **Cancel & Release Bed** (with token refund/forfeiture ledger entry).

* **Student Profile & Document Vault:** Captures student details, parent/emergency contacts, blood group, health notes, and identity/academic documents (photo, ID proof, school/college ID, medical records) with uploader, upload date, expiry date, and version history.

* **Mid-Session Admission:** Pro-rata or custom fee calculation based on tenure start date.

### 2. Custom Fees, PDC Lifecycle & Security Deposit

* **Flexible Fee Models:** Annual package + 3 installments/PDC schedule for **Maa Chhatralaya**, as well as monthly rent and custom installments for SaaS hostels.

* **Refundable Security Deposit (Liability):** Security deposit collected at 1st installment is tracked separately under **Balance Sheet Liability** (not regular income). Checkout settlement deducts damage, fines, and fee dues before calculating final refund.

* **PDC Parent-Child Cheque Chain:** Tracks cheque status (*PendingDeposit*, *UnderClearance*, *Cleared*, *Bounced*, *ReplacementCheque*). When a PDC bounces, the original record is retained, a bounce penalty is posted, and a replacement cheque is linked via a parent-child chain.

### 3. Discounts, Waivers & Owner Governance

* **Predefined Discount Reasons:** Staff submit discount requests using predefined reasons (*Siblings*, *One-Time Payment*, *Other*), requiring strict **Owner approval**.

* **Penalty Waiver & Audit Trail:** Only the **Owner** can reduce or waive penalties, recording actor, timestamp, and reason in the tenant audit log.

## Point 04 — Attendance, Gate Pass, 2-Step Mess Plan, Notifications & Visitors

### 1. Attendance & Failover

* **Multi-Modal Attendance:** Biometric, RFID, QR, or Barcode scan for morning departure, evening return, and night roll-call.

* **Offline / Hardware Failover:** Manual attendance entry by Wardens during network/hardware outages.

* **Configurable Alerts:** Parent alerts for Out, In, and Late returns.

### 2. Gate Pass, Leave & Kitchen Cut-off Rules

* **Role-Scoped Dashboard:** Track students as *Out*, *On Leave*, *Returned*, or *Overdue*.

* **Immediate Leave Alert:** Parent alerts upon leave entry with out-time, expected return date, and authorization notes.

* **Fixed Meal Slots & Kitchen Cut-off:** Pre-defined meal timing slots (`Breakfast`, `Lunch`, `Evening Snacks`, `Dinner`). Changes apply strictly to future dates.

* **Time-Based Auto Meal Deduction:** Outing/leave automatically deducts upcoming meals during absence.

* **Actual Return & Cut-off Rule:** Marking **Actual Return** auto-reactivates future upcoming meals. If return occurs **before** Kitchen **Cut-off**, meal count auto-adjusts. If return occurs **after Kitchen Cut-off**, student return is logged as *Early/Late Return*, and meal reactivation requires Warden/Kitchen Incharge manual extra-plate approval.

* **Emergency Gate Pass:** Instant emergency entry/outing option for medical or urgent cases.

### 3. Lunch Delivery Routing & Runner Container Management

* **Headcount Split:** Distribution routing (`Hostel Dining`, `School Bulk Container`, `Individual Tiffin`).

* **Runner Delivery Tracking:** One-touch delivery confirmation on runner mobile view.

* **Container Return Carry-Forward:** Displays uncollected/pending empty containers tagged with **Student Name**, **Room Number**, and **Location**.

### 4. Central Notification Engine & Visitor Management

* **Central Notification Engine:** Template-based notification dispatch across **SMS, WhatsApp, App Notification, and Email** for events like Fee Due, Leave Alert, Late Return, and PDC Bounce.

* **Visitor Management:** Logs visitors (parents, relatives, couriers, vendors) with name, mobile, purpose, linked student (if applicable), entry time, and exit time.

## Point 05 — Checkout Handover, Settlement, Staff Accounts, Bulk Ops & Growth

### 1. Vacate Handover & Final Settlement

* **Handover Before Bed Release:** Bed transitions from `Blue` to `Green` or `Grey` only after handover inspection approval by Warden or Owner.

* **Settlement Deductions:** Deposit liability adjusted against damage fines and pending fee dues with Owner/Accountant authorization.

### 2. Staff Accounts, Non-Login Staff & Auto-Lock Rules

* **Staff Categories:** `Office Staff`, `Kitchen Staff`, `Temporary Staff`, `Housekeeping`, `Security` linked to payroll, salary advances, and deductions.

* **Non-Login Staff Attendance:** Wardens mark daily attendance for non-login staff (cooks, cleaners). Absence triggers **Owner Absence Alert** (no auto-lock) to allow temporary duty delegation.

* **Login-Enabled Staff Auto-Lock:** Consecutive `N` days of unexcused absence auto-locks system login, requiring Owner unlock.

* **Immediate Exit Auto-Block:** Marking staff as `Exited` immediately invalidates login sessions while preserving full history and audit logs.

### 3. Kitchen / Ration Stock Accounting & Bulk Operations

* **Ration & Cost Accounting:** Mess ration stock consumption and vendor settlements link directly to Accounts and P&L.

* **Bulk Operations:** Supports batch actions for 100+ students/records such as Bulk Room Transfer, Bulk Fee Generation, Bulk Messaging, Bulk Leave Approval, and Bulk Student Import.

### 4. Multi-Branch Transfer, Dashboard KPIs & Search

* **Branch Transfer:** Allows transferring a student from one branch to another while preserving full historical and ledger records.

* **Standard Dashboard KPIs:** Displays key metrics including Occupied Beds, Vacant Beds, Notice Beds, Mess Count, Fee Collection, Outstanding Dues, Today's Leave, and Late Returns.

* **Global Search:** Instant search across Student Name, Mobile, Parent, Room, Receipt, PDC, and Student ID.

## Point 06 — Audit Trail, Governance & Maintenance Management

### 1. Immutable Audit Engine (Append-Only Log)

* **Central Governance Rule:** **No Hard Delete**. All record cancellations or reversals are logged as `Void`, `Cancelled`, or `Reversed` with mandatory reason.

* **Append-Only Logging:** Captures `Actor ID`, `Timestamp`, `Action Summary`, `Old Value`, `New Value`, and `Reason Note` for all overrides, waivers, locks, and state transitions.

### 2. Staff Temporary Handover Governance

* **Owner-Driven Temporary Assignment:** When staff goes on leave, Owner delegates temporary duty scope to a replacement staff member. Privileges auto-revert upon actual return from leave.

### 3. Student Incident & Fine Management

* **Centralized Incident Entry:** Wardens log incident details with photo evidence, narration, and fine flag.

* **Fine Lifecycle:** Logged → Owner Review → Fine Posted to Student Ledger → Settled (Payment/Deposit Adjustment) or Waived (Owner Only).

### 4. Financial Reports & Export Governance

* **Restricted Access:** Financial ledgers, P&L statements, and Excel/PDF export features are restricted strictly to the Owner or explicitly permitted roles.

## Database Hardening & Analytics Layer (v1.6 / v1.7-Ready)

### 1. Multi-Tenant Data Integrity & Security
* **Tenant-Scoped Uniqueness:**
  * `customers`: `UNIQUE (tenant_id, customer_code)` so independent tenants can use their own code series (e.g., `STU001`) without collision.
  * `users`: `UNIQUE (tenant_id, username)` so usernames are scoped cleanly per tenant.
  * `system_roles`: `UNIQUE (tenant_id, role_code)` (indexed via `idx_system_roles_tenant`) to prevent duplicate role codes within a tenant while allowing platform-level roles (`tenant_id IS NULL`).
  * `vouchers`: `UNIQUE (tenant_id, branch_id, voucher_number)` to ensure clean branch-level voucher numbering across multi-tenant and multi-branch deployments.
* **Foreign Key Integrity:** `beds.current_occupant_id` references `customers(customer_id)` (`ON DELETE SET NULL`) to maintain valid occupant linkages.
* **Row-Level Security (RLS) Hardening:**
  * All tenant-scoped tables have RLS enabled and enforced with `FORCE ROW LEVEL SECURITY` so even table owners do not bypass policy checks unless explicitly authorized.
  * Dedicated policy (`rls_tenants_self_isolation`) on `tenants` ensures tenant isolation even where `tenant_id` is the primary key.
  * Strict platform isolation policy (`rls_support_access_requests_platform_only`) on `support_access_requests` keeps Super Admin support requests isolated from tenant audit views.

### 2. Enum Standardization & Query Performance Indexes
* Status and type fields (`admission_status_enum`, `customer_type_enum`, `stock_txn_type_enum`, `attendance_status_enum`, `installment_status_enum`, `notification_delivery_status_enum`, `privacy_mode_enum`, `support_access_status_enum`) are standardized as strong PostgreSQL ENUMs.
* High-volume performance indexes are configured on `attendance_logs (tenant_id, attendance_date)`, `audit_logs (tenant_id, created_at)`, `notifications (tenant_id, delivery_status)`, and `system_roles (tenant_id)`.

### 3. Analytics & Reporting Layer (Materialized Views)
* Pre-aggregated materialized views (`mv_dashboard_occupancy`, `mv_meal_counts`, `mv_outstanding_fees`, `mv_daily_revenue`) support high-scale dashboards and reporting.
* Every materialized view includes a `UNIQUE INDEX` (`idx_mv_dashboard_occupancy_tenant`, `idx_mv_meal_counts_tenant_date_slot`, `idx_mv_outstanding_fees_tenant_customer`, `idx_mv_daily_revenue_tenant_date`) so `REFRESH MATERIALIZED VIEW CONCURRENTLY` can execute without blocking active reads.
* **RLS Note:** Because PostgreSQL does not directly apply RLS policies to materialized views, application and reporting queries must always enforce `tenant_id` scoping.

## Appendix A — Master State Machine Architecture

### Central Governance Rules

1. **No Hard Deletion:** Records are never hard-deleted; status transitions to `Void`, `Cancelled`, or `Reversed`.

2. **Immutable Audit Entries:** Every state transition creates an append-only log entry containing `Actor`, `Timestamp`, `Reason`, `Old State`, and `New State`.

### A1. Bed Lifecycle

```
stateDiagram-v2
    [*] --> Available : Green
    Available --> Reserved : Token Paid / Future Joining (Yellow)
    Reserved --> Occupied : Actual Check-In (Red)
    Reserved --> Available : Cancel & Release Bed
    Occupied --> NoticePeriod : Vacate Notice (Blue)
    NoticePeriod --> InspectionPending : Student Exit (Blue Sub-state)
    InspectionPending --> Available : Clean Handover Passed (Green)
    InspectionPending --> Maintenance : Damage Found (Grey)
    Maintenance --> Available : Repair Complete (Green)
```

### A2. Student Admission Lifecycle

```
stateDiagram-v2
    [*] --> Enquiry
    Enquiry --> ApplicationCreated
    ApplicationCreated --> Reserved : Token Paid
    Reserved --> AdmissionConfirmed : Verification & Term Approval
    AdmissionConfirmed --> ActiveResident : Actual Check-In
    ActiveResident --> OnLeave : Gate Pass Issued
    OnLeave --> ActiveResident : Actual Return
    ActiveResident --> ExitProcess : Vacate Notice
    ExitProcess --> CheckedOut : Settlement & Handover Complete
    CheckedOut --> Archived
```

### A3. Leave & Gate Pass Lifecycle

```
stateDiagram-v2
    [*] --> Active
    Active --> Out : Gate Pass Approved
    Out --> EarlyReturn : Returned Before Expected Time
    Out --> Overdue : Expected Return Passed
    Out --> Returned : Actual Return On Time
    EarlyReturn --> Active
    Overdue --> Active : Late Return Logged & Verified
    Returned --> Active
```

### A4. Meal Eligibility Lifecycle (Kitchen Count Engine)

```
stateDiagram-v2
    [*] --> Eligible
    Eligible --> AutoExcluded : Leave / Gate Pass Active
    AutoExcluded --> Missed : Kitchen Cutoff Passed
    AutoExcluded --> Reactivated : Early Return (Before Cutoff / Manual Approval)
    Eligible --> Consumed : Meal Served
    Reactivated --> Consumed : Meal Served
    Consumed --> Closed
    Missed --> Closed
```

### A5. Fee Installment Lifecycle

```
stateDiagram-v2
    [*] --> Generated
    Generated --> Open
    Open --> PartiallyPaid : Partial Payment Received
    Open --> Overdue : Due Date Passed
    Open --> Adjusted : Owner Waiver Approved
    PartiallyPaid --> Paid : Balance Received
    Overdue --> Paid : Payment Received
    Adjusted --> Paid
    Open --> Void : Cancelled with Audit Reason
```

### A6. PDC Lifecycle (Parent-Child Cheque Chain)

```
stateDiagram-v2
    [*] --> Created
    Created --> PendingDeposit
    PendingDeposit --> UnderClearance : Deposited in Bank
    UnderClearance --> Cleared : Cheque Passed
    UnderClearance --> Bounced : Cheque Returned / Bounced
    Bounced --> ReplacementCheque : Linked New Cheque / Cash Received
    ReplacementCheque --> UnderClearance
    Cleared --> [*]
```

### A7. Deposit Lifecycle (Liability & Settlement Engine)

```
stateDiagram-v2
    [*] --> NotCollected
    NotCollected --> Collected : Deposit Received (Liability Ledger)
    Collected --> UnderSettlement : Checkout Initiated
    UnderSettlement --> DamageAdjusted : Asset Fines Deducted
    UnderSettlement --> FeeAdjusted : Overdue Fees Deducted
    DamageAdjusted --> RefundCalculated
    FeeAdjusted --> RefundCalculated
    RefundCalculated --> Refunded : Net Refund Paid to Student
    RefundCalculated --> Closed : Deposit Fully Consumed
```

### A8. Staff Lifecycle

```
stateDiagram-v2
    [*] --> Created
    Created --> Active
    Active --> OnLeave : Leave Applied
    OnLeave --> TemporaryHandover : Duty Delegated by Owner
    TemporaryHandover --> Active : Staff Returned
    Active --> AutoLocked : N Consecutive Days No Attendance (Alert Issued)
    AutoLocked --> Active : Owner Unlock Only
    Active --> Exited : Exit Block Initiated
    Exited --> [*]
```

### A9. Maintenance Ticket Lifecycle

```
stateDiagram-v2
    [*] --> Open
    Open --> Assigned : Staff / Vendor Tagged
    Assigned --> InProgress : Work Started
    InProgress --> Verification : Work Completed
    Verification --> Closed : Inspection Passed
    Verification --> Reopened : Issue Persists
    Reopened --> InProgress
```

### A10. Incident & Fine Lifecycle

```
stateDiagram-v2
    [*] --> IncidentReported
    IncidentReported --> UnderReview : Warden / Owner Review
    UnderReview --> NoFine : Dismissed / Minor Wear & Tear
    UnderReview --> FinePosted : Fine Amount Approved
    NoFine --> Closed
    FinePosted --> Waived : Owner Waiver Approved
    FinePosted --> Settled : Fine Paid / Deducted from Deposit
    Waived --> Closed
    Settled --> Closed
```

## Appendix B — Business Mode Visibility Matrix

### B1. Module Visibility Rules

| Module | Only Hostel | Only Mess/Tiffin | Combined |
| ----- | ----- | ----- | ----- |
| **Building/Wing** | ✅ | ❌ | ✅ |
| **Floor** | ✅ | ❌ | ✅ |
| **Flat/Unit** | ✅ | ❌ | ✅ |
| **Room** | ✅ | ❌ | ✅ |
| **Bed Management** | ✅ | ❌ | ✅ |
| **Bed Color Map** | ✅ | ❌ | ✅ |
| **Roommate Rules** | ✅ | ❌ | ✅ |
| **Room Maintenance** | ✅ | ❌ | ✅ |
| **Student Admission** | ✅ | ✅ | ✅ |
| **Resident Profile** | ✅ | ❌ | ✅ |
| **External Mess Customer** | ❌ | ✅ | ✅ |
| **Attendance** | ✅ | ❌ | ✅ |
| **Gate Pass** | ✅ | ❌ | ✅ |
| **Leave Management** | ✅ | ❌ | ✅ |
| **Meal Plan** | ✅ | ✅ | ✅ |
| **Kitchen Dashboard** | ❌ | ✅ | ✅ |
| **Ration Stock** | ❌ | ✅ | ✅ |
| **Vendor Management** | ❌ | ✅ | ✅ |
| **Tiffin Routing** | ❌ | ✅ | ✅ |
| **Container Tracking** | ❌ | ✅ | ✅ |
| **Delivery Runner App** | ❌ | ✅ | ✅ |
| **Deposit Management** | ✅ | Optional | ✅ |
| **PDC Management** | ✅ | ✅ | ✅ |
| **Accounting** | ✅ | ✅ | ✅ |
| **P&L** | ✅ | ✅ | ✅ |
| **Staff Management** | ✅ | ✅ | ✅ |
| **Visitor Management** | ✅ | Optional | ✅ |

### B2. Customer Entity Rule

* **Base Entity:** `Person / Customer Master`

* **Possible Roles / Types:** `Resident Student`, `External Mess Customer`, `Former Resident`, `Former Customer`, `Multi-Service Customer`.

### B3. Business Mode Switching Rule

* Mode change never deletes data; it only changes module visibility while keeping all historical ledgers and audit logs intact.

## Appendix C — Role Permission Matrix

### C1. Permission Levels

* `View`, `Create`, `Edit`, `Approve`, `Cancel`, `Delete (Never Physical Delete)`, `Export`, `Override`.

### C2. Role Matrix

| Role | Can | Cannot |
| ----- | ----- | ----- |
| **Super Admin** | Tenant management, subscription plans, platform diagnostics, tenant activation/suspension, governed support access (`FULL`/`MASKED`/`APPROVAL`) | Modify tenant accounting records, modify student ledger, approve discount, approve refund |
| **Owner** | Full access across hostel operations, accounting, P&L, staff, audit, configuration; exclusive rights for discount approval, penalty waiver, capacity override, period reopening, owner-level export, permission override | — |
| **Accountant** | Fee entry, receipt entry, deposit settlement, PDC tracking, vendor payment, accounting reports, voucher entry | Owner settings, waive fees, delete accounting records, modify audit logs, change permissions |
| **Warden** | Attendance, leave, gate pass, room allocation, room shift, inspection, visitor log | Accounting, P&L, bank accounts, discount approval |
| **Assistant Warden** | Floor-scoped attendance, floor-scoped leave, floor-scoped inspection, floor-scoped student view | Other floors, accounting, fee actions |
| **Kitchen Incharge** | Meal counts, kitchen production, ration consumption, vendor consumption entries, extra meal approval | Student fee, P&L, discounts, deposits |
| **Runner** | Delivery mark, container collection, delivery exception entry | Accounting, kitchen stock, student records |
| **Parent Portal** | View attendance, view fee status, download receipt, submit leave request, view meal plan, view delivery status | Edit student profile, edit ledger, delete records, approve requests |
| **Student Portal** | View own data, view attendance, view meal plan, view notices | Financial changes, leave approval, profile changes |

## Appendix D — Financial Voucher & Accounting Rules

### D1. Accounting Foundation

* Every financial transaction must generate a voucher (`No Voucher = No Accounting Entry`).

### D2. Voucher Types

* **Receipt Voucher (RV):** Fee collection, deposit collection, fine collection, PDC clearance (e.g., `RV00001`).

* **Payment Voucher (PV):** Vendor payment, salary, refund, expense payment (e.g., `PV00001`).

* **Journal Voucher (JV):** Penalty posting, adjustment entry, deposit deduction, waiver entry, transfer entry (e.g., `JV00001`).

* **Contra Voucher (CV):** Cash to bank, bank to cash (e.g., `CV00001`).

### D3. Deposit Settlement Sequence

* Checkout settlement follows: `Security Deposit − Damage Deduction − Fine Deduction − Outstanding Fee − Other Approved Charges = Refund Amount`.

### D4. Receipt Governance

* Allowed statuses: `Draft`, `Posted`, `Cancelled`, `Reversed`. Receipts are never deleted; cancellation requires a reason, and reversal creates a linked voucher.

### D5. Period Closing Rules

* **Day Close:** Locks cash collection, receipts, and expenses.

* **Month Close:** Locks ledgers, stock, and accounting entries.

* **Year Close:** Locks financial year, audit adjustments, and opening balance generation.

* **Reopen Rule:** Owner only, with mandatory reason and audit entry.

### D6. Opening Balance Import Rules

* Supported for cash, bank, student outstanding, security deposits, vendor payables, and vendor receivables, logging imported by, import date, source file, and remarks.

### D7. PDC Accounting Rules

* **Cheque Received:** PDC register entry only (no income posting).

* **Cheque Cleared:** Receipt voucher generated and ledger updated.

* **Cheque Bounced:** Bounce charge posted and installment returns to overdue.

* **Replacement Cheque:** Linked to parent cheque preserving the full chain.

### D8. Room Shift & Mess Plan Financial Rules

* **Effective Date Options:** `Immediate`, `Next Billing Cycle`, `Custom Effective Date`.

* **Adjustment Posting:** Increase posts a debit entry; decrease posts a credit adjustment.

### D9. Backup & Restore Governance

* **Backup:** Manual, scheduled, or before major import.

* **Restore:** Owner only, with mandatory reason, audit entry, and logged restore point.

## Appendix E — Database Entity Relationship (ERD Blueprint)

### E1. Core Tenant & Property Entities

* **`TENANTS`:** `TenantID (PK)`, `TenantName`, `BusinessMode`, `PlanType`, `Status`, `CreatedAt`.

* **`BUILDINGS`:** `BuildingID (PK)`, `TenantID (FK)`, `BuildingName`, `GenderLock`.

* **`FLOORS`:** `FloorID (PK)`, `BuildingID (FK)`, `FloorNumber`, `GenderLock`.

* **`FLATS`:** `FlatID (PK)`, `FloorID (FK)`, `FlatNumber` (Optional toggle).

* **`ROOMS`:** `RoomID (PK)`, `FlatID (FK)`, `RoomNumber`, `Capacity`, `ACStatus`.

* **`BEDS`:** `BedID (PK)`, `RoomID (FK)`, `BedCode`, `BedType`, `BedState` (`Green`, `Yellow`, `Red`, `Blue`, `Grey`).

### E2. Customer & Student Entities

* **`CUSTOMERS`:** `CustomerID (PK)`, `TenantID (FK)`, `CustomerCode`, `CustomerType` (`Resident`, `MessOnly`), `Name`, `Gender`, `Mobile`, `Status`.

* **`ADMISSIONS`:** `AdmissionID (PK)`, `CustomerID (FK)`, `BedID (FK)`, `AcademicSessionID (FK)`, `JoiningDate`, `ExitDate`, `Status`.

* **`GUARDIANS`:** `GuardianID (PK)`, `CustomerID (FK)`, `Name`, `Relation`, `Mobile`, `IsPrimary`.

* **`DOCUMENT_VAULT`:** `DocumentID (PK)`, `CustomerID (FK)`, `DocType`, `FilePath`, `UploadedBy`, `UploadedAt`.

### E3. Attendance, Gate Pass & Mess Entities

* **`ATTENDANCE_LOGS`:** `AttendanceID (PK)`, `CustomerID (FK)`, `Date`, `Type` (`IN`, `OUT`, `ROLLCALL`), `Source` (`Biometric`, `QR`, `Manual`).

* **`LEAVE_REQUESTS`:** `LeaveID (PK)`, `CustomerID (FK)`, `OutTime`, `ExpectedReturn`, `ActualReturn`, `Status` (`Active`, `EarlyReturn`, `Overdue`, `Returned`).

* **`MEAL_ELIGIBILITY`:** `EligibilityID (PK)`, `CustomerID (FK)`, `MealDate`, `MealSlot`, `Status` (`Eligible`, `AutoExcluded`, `Consumed`, `Missed`).

* **`CONTAINER_DELIVERIES`:** `DeliveryID (PK)`, `CustomerID (FK)`, `RunnerID (FK)`, `Location`, `Status` (`Delivered`, `Pending`, `ContainerReturned`).

### E4. Accounting, Fee & PDC Entities

* **`FEE_INSTALLMENTS`:** `InstallmentID (PK)`, `CustomerID (FK)`, `Amount`, `DueDate`, `Status` (`Generated`, `Open`, `Paid`, `Overdue`).

* **`SECURITY_DEPOSITS`:** `DepositID (PK)`, `CustomerID (FK)`, `Amount`, `Status` (`Collected`, `UnderSettlement`, `Refunded`).

* **`PDC_REGISTER`:** `PDCID (PK)`, `ParentPDCID (FK)`, `CustomerID (FK)`, `ChequeNo`, `Amount`, `Status` (`PendingDeposit`, `Cleared`, `Bounced`, `Replaced`).

* **`VOUCHERS`:** `VoucherID (PK)`, `TenantID (FK)`, `VoucherType` (`RV`, `PV`, `JV`, `CV`), `VoucherDate`, `RefNo`.

* **`VOUCHER_ENTRIES`:** `EntryID (PK)`, `VoucherID (FK)`, `LedgerID (FK)`, `Debit`, `Credit`.

### E5. Governance, Incident & Audit Entities

* **`INCIDENTS`:** `IncidentID (PK)`, `CustomerID (FK)`, `Narration`, `FineAmount`, `Status` (`Reported`, `FinePosted`, `Waived`, `Settled`).

* **`AUDIT_LOGS`:** `AuditID (PK)`, `TenantID (FK)`, `EntityType`, `EntityID`, `OldValue`, `NewValue`, `Action`, `ActorID`, `Reason`, `Timestamp`.

* **`SUPPORT_ACCESS_REQUESTS`:** `RequestID (PK)`, `TenantID (FK)`, `PrivacyMode` (`FULL`, `MASKED`, `APPROVAL`), `RequestedBy`, `ApprovedBy`, `Reason`, `ApprovedAt` (Platform-isolated).

## Appendix F — API Contract & Module-Wise Architecture

### F1. API Standards & Auth Protocols

* **Authentication:** JWT Based Authentication (`Access Token`, `Refresh Token`).

* **Tenant Scoped Access Header:** Every API request must carry tenant context:

```json
{
  "tenantId": "TENANT001",
  "userId": "USER001",
  "role": "OWNER"
}
```

* **Standard Response Format:**

```json
{
  "success": true,
  "message": "Operation Successful",
  "data": {}
}
```

* **Mandatory Audit Trigger Actions:** `Create`, `Update`, `Delete (Logical)`, `Approve`, `Override`, `Refund`, `Waiver`, `Transfer`.

### F2. Key Endpoint Summary

* **Auth Module:** `POST /api/auth/login`, `POST /api/auth/logout`, `POST /api/auth/refresh`

* **Customer & Admission:** `POST /api/customer`, `GET /api/customer/{id}`, `POST /api/customer/convert`, `POST /api/admission/confirm`, `POST /api/admission/checkin`

* **Property & Bed Map:** `GET /api/bed/live-map`, `POST /api/bed/allocate`, `POST /api/bed/shift`

* **Attendance & Gate Pass:** `POST /api/attendance`, `POST /api/leave`, `POST /api/leave/return`, `GET /api/leave/overdue`

* **Kitchen & Delivery:** `GET /api/kitchen/dashboard`, `POST /api/kitchen/extra-plate`, `GET /api/delivery/routes`, `POST /api/delivery/confirm`, `POST /api/delivery/container-return`

* **Fee, PDC & Accounting:** `POST /api/fees/generate`, `POST /api/fees/discount-approve`, `POST /api/pdc/bounce`, `POST /api/pdc/replacement`, `POST /api/voucher`, `GET /api/reports/profit-loss`

* **Branch Transfer, Maintenance & Analytics:** `POST /api/customers/transfer`, `POST /api/maintenance-tickets`, `POST /api/incidents`, `GET /api/analytics/occupancy`, `GET /api/analytics/revenue`

* **System & Audit:** `GET /api/audit`, `POST /api/system/backup`, `POST /api/system/restore`

## Appendix G — Physical Database Schema Specification

### G1. Global Table Standards

* Primary Key: `id BIGINT PRIMARY KEY`

* Multi-Tenant Foreign Key: `tenant_id BIGINT NOT NULL`

* Audit Columns: `created_at TIMESTAMP`, `created_by BIGINT`, `updated_at TIMESTAMP`, `updated_by BIGINT`, `is_active BOOLEAN DEFAULT TRUE`, `row_version BIGINT DEFAULT 1`

* Soft Delete Columns: `deleted_at TIMESTAMP NULL`, `deleted_by BIGINT NULL`

### G2. Key DDL Structure & Constraints

* **`customer` Table:** `id BIGINT PK`, `tenant_id BIGINT`, `customer_code VARCHAR(50)`, `customer_type VARCHAR(30)`, `full_name VARCHAR(200)`, `gender VARCHAR(15)`, `mobile VARCHAR(20)`, `current_status VARCHAR(30)` (Constraint: `UNIQUE(tenant_id, customer_code)`)

* **`bed` Table:** `id BIGINT PK`, `room_id BIGINT FK`, `bed_code VARCHAR(30)`, `bed_state VARCHAR(20)` (Constraint: `UNIQUE(room_id, bed_code)`)

* **`voucher` Table:** `id BIGINT PK`, `tenant_id BIGINT`, `branch_id BIGINT`, `voucher_number VARCHAR(64)`, `voucher_type VARCHAR(20)` (Constraint: `UNIQUE(tenant_id, branch_id, voucher_number)`)

* **`voucher_entry` Table:** `id BIGINT PK`, `voucher_id BIGINT FK`, `ledger_id BIGINT FK`, `debit_amount DECIMAL(18,2)`, `credit_amount DECIMAL(18,2)` (Constraint: `SUM(debit_amount) = SUM(credit_amount)`)

* **`pdc` Table:** `id BIGINT PK`, `parent_pdc_id BIGINT NULL`, `customer_id BIGINT FK`, `cheque_no VARCHAR(50)`, `amount DECIMAL(18,2)`, `status VARCHAR(30)`

* **`audit_log` Table:** `id BIGINT PK`, `tenant_id BIGINT`, `entity_type VARCHAR(50)`, `entity_id BIGINT`, `action_type VARCHAR(30)`, `old_value JSON`, `new_value JSON`, `actor_id BIGINT`, `reason TEXT`, `action_time TIMESTAMP`

## Appendix H — Screen Wireframes & Navigation Flow

### H1. Design Principles

1. **Office-First Workflow:** Optimized for fast office entry and warden daily actions.

2. **Minimum Click Operations:** One-click attendance, fast gate-pass verification, and direct bed selection.

3. **Mobile + Desktop Responsive:** Full desktop view for Owner/Accountant and clean mobile view for Warden/Runner/Parent.

4. **Role-Based Navigation:** Screen menus dynamically adjust based on user role and permissions.

5. **Color-Coded Status System:** Standardized status badges (Green, Yellow, Red, Blue, Grey) across Bed Map, Gate Pass, Fees, and Deliveries.

6. **Dashboard-Driven Operations:** KPI cards serve as direct links to action lists.

### H2. Login Screen

* **Layout:**

```
+---------------------------------------------------+
|        Maa Chhatralaya Management System          |
+---------------------------------------------------+
  Tenant Code [____________________]
  Username    [____________________]
  Password    [____________________]
              [    Login    ]
  Forgot Password?               Version 1.0 (SaaS)
+---------------------------------------------------+
```

* **Navigation Flow:** Login -> Authenticate Token & Tenant ID -> Role Check -> Redirect to Role Dashboard (Owner / Warden / Kitchen / Runner / Parent).

### H3. Owner Dashboard

* **Layout Structure:** Top Bar (Notifications, Search, Profile) + Left Sidebar Menu + Main KPI Cards + Operational Summaries.

* **KPI Cards:** `Occupied Beds`, `Vacant Beds`, `Reserved Beds`, `Notice Beds`, `Fee Collection`, `Outstanding Dues`, `Mess Count`, `Late Returns`, `PDC Pending`.

* **Wireframe Layout:**

```
------------------------------------------------------------
| Occupied (82) | Vacant (18) | Reserved (5) | Notice (3)  |
------------------------------------------------------------
| Fee Collected | Due Amount  | Security Deposit Liability  |
| ₹ 12,50,000   | ₹ 1,80,000  | ₹ 4,50,000                |
------------------------------------------------------------
| Today's Meal Headcount                                   |
| Breakfast: 85 | Lunch: 92 | Snacks: 76 | Dinner: 89    |
------------------------------------------------------------
```

### H4. Admission Screen

* **Layout Sections:** Student Personal Info -> Parent/Guardian Details -> Document Upload Vault -> Service & Meal Mapping -> Interactive Bed Selector.

* **Workflow:** Fill Admission Form -> Select Bed from Live Map (State changes from `Green` to `Yellow`/`Red`) -> Setup Installments & PDC -> Save & Generate Receipt Voucher.

### H5. Live Bed Management Screen

* **Live 5-Color Map Layout:**

  * 🟢 **Green:** Available (Click -> Open Admission)

  * 🟡 **Yellow:** Reserved/Token (Click -> Confirm / Extend / Cancel)

  * 🔴 **Red:** Occupied (Click -> View Student Card, Fee, Attendance)

  * 🔵 **Blue:** Notice/Inspection (Click -> Pass Handover / Report Damage)

  * ⚪ **Grey:** Maintenance (Click -> Re-open Bed)

* **Occupied Bed Popup Card:** Photo, Student Name, Room/Bed Code, Class/School, Fee Status, Gate Pass Status, Meal Plan, Shift History.

### H6. Attendance Dashboard

* **Summary Panel:** `Present (82)`, `Absent (7)`, `Out (5)`, `Overdue (2)`.

* **Quick Action Grid:** Student Photo + Name + Room + Scan/Manual Buttons (`IN`, `OUT`, `RETURN`).

### H7. Leave / Gate Pass Screen

* **Grid Columns:** Student Name, Room No, Departure Time, Expected Return Time, Actual Return Time, Approval Status.

* **Status Colors:** 🟢 **Green** (Returned), 🟡 **Yellow** (Currently Out), 🔴 **Red** (Overdue Return).

### H8. Kitchen Dashboard

* **Meal Headcount Cards:** Breakfast, Lunch, Evening Snacks, Dinner count auto-calculated after excluding active leave/outing students.

* **Routing Breakdown:** `Hostel Dining Hall`, `School Bulk Container`, `Individual Tiffin`.

* **Extra Plate Approval Modal:** Student Name, Return Time, Reason, Approver Dropdown (`Kitchen Incharge` / `Owner`).

### H9. Delivery Runner App (Mobile View)

* **Route List Screen:** Location Name (e.g., Narayana School), Container Quantity (e.g., 15 Containers), One-Touch `[ Delivered ]` Button.

* **Pending Return Screen:** List of uncollected empty steel containers tagged by Student Name, Location, and Days Overdue.

### H10. Fees Dashboard

* **Summary Widgets:** `Collected This Month`, `Pending Dues`, `Overdue Installments`, `PDC Clearance Queue`.

* **Installments Grid:** Student Name, Installment No, Due Date, Amount, Status Badge (🟢 Paid, 🟡 Partial, 🔴 Overdue).

### H11. Accounting Dashboard

* **Widgets:** `Cash Balance`, `Bank Balance`, `Receivables`, `Payables`, `Deposit Liability Ledger`.

* **Reports Action Bar:** Trial Balance, General Ledger, Profit & Loss Statement, Day Book, Cash/Bank Book.

### H12. Inventory Dashboard

* **Ration Stock Grid:** Item Name (Rice, Flour, Oil, Milk, Gas), Current Qty, Re-order Level.

* **Alert Panel:** Low Stock Warnings, Pending Vendor Payments, Recent Purchases.

### H13. Visitor Management Screen

* **Entry Modal:** Visitor Name, Mobile, Purpose, Linked Student, Entry Time Stamp.

* **Exit Panel:** Active Visitors List -> One-click `[ Checkout ]` -> Exit Time Stamp.

* **Overdue Alert:** Highlighted alert for visitors remaining past permitted visiting hours.

### H14. Staff Management Screen

* **Staff Directory Grid:** Employee Code, Name, Role/Designation, Attendance Status, Login Status (`Active`, `Locked`, `Exited`).

* **Staff Details Modal:** Attendance Log, Advance Salary Ledger, Floor Scope Assignment, Permission Checkbox Matrix.

### H15. Audit Dashboard

* **Search Filters:** Module Dropdown, Actor/User Filter, Action Type (`Create`, `Override`, `Waiver`, `Delete`), Date Range.

* **Audit Trail Table:** Timestamp | Actor | Action | Entity | Old Value | New Value | Reason Note.

### H16. Parent Portal

* **Home View:** Student Photo, Attendance Status (IN/OUT), Today's Meal Plan, Current Installment Status.

* **Action Menu:** View Attendance History, Download Fee Receipts, Submit Leave Request, View Notice Board.

### H17. Student Portal (Read-Only View)

* **Dashboard:** Personal Attendance Record, Daily Mess Menu, Assigned Room Details, Notice Board.

### H18. Global Search

* **Persistent Top-Bar Search:** Instant multi-entity lookup across Student Name, Mobile Number, Room No, Receipt ID, PDC Cheque No, and Tenant Student ID.

### H19. Branch Transfer Console (`SCR-022`)

* **Purpose:** Cross-branch resident transfer console preserving full student profile, academic records, and fee/ledger continuity.

* **Workflow:** Verify ledger clearance/transfer terms -> Select destination branch & vacant bed -> Set effective date & mandatory reason -> Execute audited transfer.

### H20. Maintenance & Incident Center (`SCR-023`)

* **Purpose:** Unified workspace for asset/room maintenance tickets, sub-meter/QR inspections, and student incident fine lifecycle (Logged -> Owner Review -> Posted/Waived/Settled).

### H21. Analytics Dashboard (`SCR-024`)

* **Purpose:** Dedicated analytics view powered by PostgreSQL Materialized Views (`mv_dashboard_occupancy`, `mv_meal_counts`, `mv_outstanding_fees`, `mv_daily_revenue`) refreshed via `REFRESH MATERIALIZED VIEW CONCURRENTLY`, keeping the main Owner Dashboard lightweight.

### H22. Complete Navigation Flow Architecture

```mermaid
graph TD
    A[Login Screen] -->|Auth Success| B{Role Resolver}
    B -->|Super Admin| C[Platform Admin Dashboard]
    B -->|Hostel Owner| D[Owner Master Dashboard]
    B -->|Warden| E[Warden Operational Dashboard]
    B -->|Kitchen Incharge| F[Kitchen Dashboard]
    B -->|Runner| G[Delivery Mobile App]
    B -->|Parent| H[Parent Portal]

    D --> D1[Dynamic Property & Bed Map]
    D --> D2[Admissions & Profiles]
    D --> D3[Fee & PDC Engine]
    D --> D4[CA Accounting & P&L]
    D --> D5[Audit Logs & Settings]
    D --> D6[Branch Transfer Console SCR-022]
    D --> D7[Analytics Dashboard SCR-024]

    E --> E1[Live 5-Color Bed View]
    E --> E2[Daily Attendance & Roll Call]
    E --> E3[Gate Pass & Leave Approval]
    E --> E4[Visitor Entry / Exit]
    E --> E5[Maintenance & Incident Center SCR-023]

    F --> F1[Meal Headcount Split]
    F --> F2[Extra Plate Approvals]
    F --> F3[Ration Stock & Vendor Issue]

    G --> G1[Route-Wise Container Delivery]
    G --> G2[Empty Container Return Log]
```

### H23. Mobile Navigation Rules

* **Runner Role:** Fixed 3-tab layout (`Delivery Routes`, `Pending Returns`, `Notifications`).

* **Parent Role:** Fixed 4-tab layout (`Attendance`, `Fee Receipts`, `Leave Request`, `Notice Board`).

* **Warden Role:** Responsive Drawer Menu (`Live Bed Map`, `Attendance`, `Gate Pass`, `Visitors`, `Maintenance & Incidents`).

## Appendix I — Module-Wise Development Sprint Plan

### I1. Development Strategy

* **Golden Rule:** `Foundation First` -> `Core Transactions Next` -> `Reports & Dashboards Last`. Never build UI or P&L reports before underlying tables, RBAC, and transaction engines are stabilized.

* **Recommended Delivery Model (12 Sprints):**

| Sprint | Focus Area | Goal / Target Modules | Deliverables | Dependency |
| :--- | :--- | :--- | :--- | :--- |
| **Sprint 1** | **Foundation Architecture** | System Login, Multi-Tenant Base, Authentication, RBAC, Role Matrix, Permission Engine, Audit Engine, Academic & Financial Session Engine, Business Modes, Privacy Modes | Login Screen, Role-Based Access, Tenant Isolation, Basic Audit Logs | None |
| **Sprint 2** | **Property Management Engine** | Property Structure (Building, Floor, Flat, Room, Bed, Bed States) | Live Bed Map, Capacity Validation, Gender Lock, Bulk Room Creation | Sprint 1 |
| **Sprint 3** | **Customer & Admission Engine** | Customer Master (`Person/Customer`), Guardian, Document Vault, Admission Lifecycle, Reservation, Check-In, Check-Out | Admission Form, Customer Profile, Unique Tenant Student ID, Bed Allocation | Sprint 2 |
| **Sprint 4** | **Attendance & Leave Engine** | Attendance Scan/Manual, Gate Pass, Leave Approval, Return Tracking, Overdue Tracking | Attendance Dashboard, Leave Dashboard, Overdue Alerts | Sprint 3 |
| **Sprint 5** | **Meal & Kitchen Engine** | Meal Plans, Meal Eligibility, Meal Count Engine, Kitchen Dashboard, Extra Plate Workflow | Breakfast, Lunch, Snacks, Dinner Headcount Cards & Approvals | Sprint 4 |
| **Sprint 6** | **Runner & Delivery Module** | Delivery Routes, Bulk Container Tracking, Runner App, School Delivery | Mobile Runner Screen, Delivery Confirmation, Container Return Tracking | Sprint 5 |
| **Sprint 7** | **Fees & Deposit Engine** | Fee Structure, Installments, Discount Requests, Owner Approval, Security Deposit Liability, Settlement | Fee Dashboard, Outstanding Dues Report, Security Deposit Ledger | Sprint 3 |
| **Sprint 8** | **PDC & Accounting Engine** | Chart of Accounts, Double-Entry Voucher System (`RV`, `PV`, `JV`, `CV`), PDC Parent-Child Chain, General Ledger, Cash/Bank Books | Voucher Entry Screen, PDC Tracking Queue, CA-Ready Ledgers | Sprint 7 |
| **Sprint 9** | **Inventory, Vendor, Maintenance & Incidents** | Vendor Master, Ration Stock, Stock Issue/Adjustment, Maintenance & Incident Center (`SCR-023`), Fine Lifecycle | Stock Ledger, Vendor Payable Ledger, Maintenance & Incident Center | Sprint 8 |
| **Sprint 10** | **Analytics, Reporting & Dashboards** | Analytics Dashboard (`SCR-024` via Materialized Views), Financial Statements, Attendance Summaries, Occupancy Analysis, Kitchen Reports | Analytics Views, P&L Statement, Trial Balance, Outstanding Dues, Occupancy Breakdown | Sprint 9 |
| **Sprint 11** | **Notification & Parent Portal** | Notification Engine (SMS, WhatsApp, Email, App), Parent Portal View | Leave Requests, Fee Receipt Download, Attendance View, Notification Logs | Sprint 10 |
| **Sprint 12** | **SaaS Expansion Layer & Transfers** | Commercial SaaS Subscription Plans (Basic, Pro, Enterprise), Plan Limits, Tenant Billing, Branch Transfer Console (`SCR-022`) | Subscription Management, Tenant Billing Engine, Cross-Branch Transfer Console | Sprint 11 |

### I2. Maa Chhatralaya MVP Cut (Pilot Launch)

If fast deployment is required for Maa Chhatralaya pilot testing, **MVP Version 1** consists of **Sprints 1, 2, 3, 4, 5, and 7**.

* **Included Core Capabilities:** Admission Form & Profiles, 5-Color Live Bed Management, Daily Attendance & Gate Pass, Leave-based Auto Meal Planning, Fee Collection & Installment Tracking, and Security Deposit Liability Management.

### I3. Recommended Technical Stack

* **Frontend:** React / Next.js, TypeScript, Tailwind CSS.

* **Backend:** ASP.NET Core (C#) OR Node.js (NestJS / TypeScript).

* **Database:** PostgreSQL (Primary Relational Store).

* **Caching & Realtime Session:** Redis.

* **Document / File Storage:** Azure Blob Storage / AWS S3.

* **Notification Gateways:** WhatsApp Business API, SMS Gateway, Email Service (SendGrid/SMTP).

### I4. Definition of Done (DoD)

A module or sprint item is classified as **COMPLETE** only when:
1. ✅ UI/UX Completed & Responsive (Desktop + Mobile).
2. ✅ REST APIs Built & Contract Verified.
3. ✅ Database Schema & Indexes Deployed.
4. ✅ RBAC Permissions Enforced.
5. ✅ Immutable Audit Log Triggers Active.
6. ✅ User Acceptance Testing (UAT) Passed.
7. ✅ Zero Critical / High Severity Bugs Open.

### I5. Final Product Maturity Roadmap

```
Phase 1: Maa Chhatralaya Internal Pilot Use
    ↓
Phase 2: Single-Hostel Commercial SaaS (Basic Plan)
    ↓
Phase 3: Multi-Branch Hostel SaaS (Pro Plan)
    ↓
Phase 4: Hostel + Mess / Tiffin SaaS (Combined Mode)
    ↓
Phase 5: Enterprise Educational Housing Platform
```

Appendix J — Strategic Growth, CRM, Compliance & Enterprise Expansion Roadmap
J1. Purpose

यह अध्याय Maa Chhatralaya Management Software को केवल Hostel ERP से आगे बढ़ाकर एक पूर्ण SaaS Business Platform बनाने की दीर्घकालीन रणनीति को परिभाषित करता है।

इस अध्याय का उद्देश्य:

Admissions बढ़ाना
Customer Retention सुधारना
Business Intelligence प्रदान करना
Compliance मजबूत करना
Enterprise Readiness बढ़ाना
Commercial SaaS Expansion सक्षम करना
Section A — Admission CRM & Growth Engine
A1. Admission CRM Lifecycle
Business Objective

Lead को Resident में convert करने की पूरी प्रक्रिया को track करना।

Lifecycle
Lead
↓
Follow-up
↓
Visit Scheduled
↓
Counselling Completed
↓
Token Received
↓
Admission Confirmed
↓
Resident
A2. Lead Master
Lead Information
Lead Number
Lead Source
Student Name
Parent Name
Mobile Number
City
School / College
Interested Course
Budget Range
Preferred Joining Date
Lead Sources
Walk-In
Referral
Existing Parent
Social Media
Website
Agent
School Reference
Advertisement
A3. Follow-Up Management

Each lead may have:

Multiple Calls
Multiple Meetings
Multiple Visits
Multiple Notes
Lead Status
New
↓
Contacted
↓
Interested
↓
Visit Scheduled
↓
Converted

OR

New
↓
Contacted
↓
Not Interested
↓
Lost
A4. Admission Funnel Dashboard
Metrics
Total Leads
Active Leads
Conversion Rate
Lost Leads
Admissions This Month
Revenue Pipeline
Section B — Communication & Relationship Management
B1. Unified Communication Timeline

Every Lead, Student, Parent and Alumni record must maintain a complete communication history.

Supported Activities
Calls
SMS
WhatsApp
Email
Office Meetings
Manual Notes
B2. Communication Record Structure
Track
Communication Date
Communication Type
Initiated By
Recipient
Communication Summary
Follow-Up Date
B3. Parent Relationship Dashboard
View
Last Contact Date
Fee Discussions
Counselling Notes
Complaints Raised
Leave History
Visit History
Section C — Occupancy Optimization Engine
C1. Waiting List Management

When no beds are available:

Admission Enquiry
↓
Waiting List
↓
Vacancy Created
↓
Automatic Notification
↓
Admission Offer
C2. Priority Rules
Waiting List Ranking
Token Paid
Application Date
Preferred Room Type
Preferred Floor
Gender Matching
C3. Occupancy Forecast
Predict
Vacancies Next 30 Days
Vacancies Next 60 Days
Vacancies Next 90 Days
C4. Forecast Inputs
Vacate Notices
Session End Dates
Historic Exit Patterns
Renewal Data
Section D — Business Intelligence & Analytics
D1. Owner Business Dashboard
Financial KPIs
Revenue
Collection Rate
Outstanding Dues
Revenue Per Student
Revenue Per Bed
D2. Operational KPIs
Occupancy %
Available Beds
Reserved Beds
Average Stay Duration
Student Retention Rate
D3. Admission KPIs
Lead Conversion %
Lead Source Performance
Cost Per Admission
Monthly Admission Trends
D4. Risk KPIs
Overdue Fees
Complaint Backlog
Pending Inspections
Document Expiry Count
Section E — Workflow & Approval Governance
E1. Central Approval Engine

Instead of isolated approvals:

Discount
Refund
Penalty Waiver
Deposit Adjustment
Capacity Override
Period Reopen

All approvals use the same workflow engine.

E2. Approval Lifecycle
Requested
↓
Under Review
↓
Approved

OR

Requested
↓
Rejected
E3. Approval Tracking

Track:

Requestor
Approver
Comments
Decision Time
Reason
Section F — Task & Follow-Up Management
F1. Internal Task System
Examples
Call Parent
Verify Documents
Repair Bed
Follow-Up Payment
Inspection Visit
F2. Task Assignment

Tasks may be assigned to:

Owner
Accountant
Warden
Assistant Warden
Kitchen Staff
F3. Task Status
Open
↓
In Progress
↓
Completed

OR

Open
↓
Cancelled
Section G — Escalation Management
G1. Complaint Escalation
Example
Complaint Created
↓
12 Hours
↓
Warden
 
24 Hours
↓
Manager
 
48 Hours
↓
Owner
G2. Maintenance Escalation
Escalation Levels
Normal
High
Critical
Emergency
Section H — Compliance & Governance
H1. Document Expiry Engine
Supported Documents
Aadhaar
PAN
Police Verification
Rent Agreements
Licenses
H2. Document Lifecycle
Uploaded
↓
Valid
↓
Expiring Soon
↓
Expired
 
H3. Renewal Notifications

Notify:

Student
Parent
Staff
Owner

Based on configured timelines.

Section I — Consent Management
I1. Supported Consents
Parent Consent
Medical Consent
Emergency Treatment Consent
Hostel Rules Acceptance
Privacy Policy Acceptance
I2. Consent History

Track:

Accepted By
Date
Version
Expiry Date
Section J — Student Risk Register
J1. Risk Categories
Medical Risks
Chronic Disease
Allergies
Medication Requirements
Behavioural Risks
Repeated Violations
Security Incidents
Operational Risks
Frequent Fee Delays
Repeated Leave Violations
Section K — Migration Center
K1. Bulk Import Framework

Supported:

Student Import
Parent Import
Room Import
Fee Import
K2. Import Validation
Validate
Duplicate Records
Missing Fields
Invalid Formats
K3. Dry Run Mode

Imports may be validated before actual execution.

Section L — Data Export & Exit Strategy
L1. Export Categories
Student Records
Attendance
Accounting
Fees
Audit Logs
Documents Metadata
L2. Customer Data Portability

Customers may export their operational data in standard formats.

Section M — Marketing & Referral Engine
M1. Referral Sources
Student Referral
Parent Referral
School Referral
Agent Referral
M2. Referral Analytics

Track:

Admissions Generated
Revenue Generated
Conversion Rate
Section N — Alumni Management
N1. Resident Lifecycle Extension
Lead
↓
Resident
↓
Checked Out
↓
Former Resident
↓
Alumni
N2. Alumni Features
Alumni Directory
Placement Tracking
Referral Tracking
Engagement Activities
Section O — Customer Success & SaaS Adoption
O1. SaaS Health Metrics

Track:

Login Frequency
Module Usage
Staff Activity
Feature Adoption
O2. Tenant Health Score

Based on:

Engagement
Renewals
Active Users
Operational Activity
Section P — Vendor Portal
P1. Vendor Access

Limited Role-Based Access

Examples:

Maintenance Vendor
Grocery Supplier
Service Provider
P2. Vendor Functions
View Assigned Work
Update Work Status
Upload Bills
Upload Completion Proof
Section Q — Mobile Workforce Platform
Q1. Mobile Applications
Warden App
Attendance
Leave
Inspection
Kitchen App
Meal Counts
Stock Adjustments
Security App
Visitor Entry
Gate Pass Verification
Maintenance App
Ticket Closure
Incident Upload
Section R — AI Intelligence Layer (Future)
R1. Predictive Analytics
Forecast
Occupancy Forecast
Revenue Forecast
Student Churn Risk
Fee Default Risk
R2. Recommendation Engine

Suggest:

Bed Allocation
Roommate Matching
Fee Collection Priority
Section S — Business Continuity & Disaster Recovery
S1. Emergency Contacts

Maintain:

Staff Emergency Contacts
Parent Emergency Contacts
Vendor Contacts
S2. Disaster Recovery

Track:

Backup Status
Restore Validation
Recovery History
Recovery Drills
S3. Business Continuity Dashboard
Visibility
Recovery Readiness
Backup Health
Critical Incidents
Open Risks
Strategic Priority Matrix
Phase 1 (Highest Priority)
Admission CRM
Communication Timeline
Waiting List Management
Occupancy Forecast
Business Intelligence Dashboard
Migration Center
Phase 2 (High Priority)
Approval Engine
Task Management
Escalation Matrix
Compliance Dashboard
Consent Management
Risk Register
Phase 3 (Growth Expansion)
Referral Engine
Alumni Management
SaaS Health Dashboard
Export Center
Phase 4 (Enterprise Expansion)
Vendor Portal
Mobile Workforce Apps
AI Predictions
Business Continuity Suite


