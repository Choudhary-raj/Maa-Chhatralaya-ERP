# User Stories, Backlog & Traceability
## Maa Chhatralaya Management Software (SaaS-Ready)

- **Version:** 1.4
- **Document Type:** Epics, Features, User Stories, Release Tags, Ownership, Dependencies & Traceability Matrix
- **Reference Docs:** `Docs/PRD.md` & `Docs/SRS.md` (v1.3)
- **Primary Reference Site:** Maa Chhatralaya (~100–108 students / initial ~72–108 capacity, 3 floors, 6 flats, 24 rooms, school timing 8:30 AM–4:30 PM, 4-time meals + lunch/container/tiffin delivery)

> **Standard Technical Acceptance (Definition of Done — All Stories):**
> - [ ] Unit Test Passed
> - [ ] API / Contract Documented
> - [ ] Audit Implemented (where applicable)
> - [ ] RBAC & Scope Enforced
> - [ ] Mobile Responsive UI
> - [ ] Error & Exception Handling Covered

---

## Epic 01 — Platform Foundation & Multi-Tenant Core

### Feature F-1.1: Tenant Management
**User Story US-1.1.1** (`Size: M` | `Points: 5` | `Release: R1` | `Owner: Backend + Frontend`): As a Super Admin, I want to create a new tenant so that a new hostel or mess business can start using the platform.
- [ ] Tenant Code generated automatically
- [ ] Tenant Name mandatory
- [ ] Business Mode selectable (`Only Hostel`, `Only Mess / Tiffin`, `Combined`)
- [ ] Subscription Plan selectable (`Basic`, `Pro`, `Enterprise`) with validity & limits
- [ ] Mode downgrade validation enforced when active dependent records exist
- [ ] Platform Audit Log created and Tenant Isolation activated

### Feature F-1.2: Authentication & Session Policy
**User Story US-1.2.1** (`Size: M` | `Points: 5` | `Release: R1` | `Owner: Backend + Frontend`): As a User, I want to login securely so that I can access my authorized modules.
- [ ] Login via Mobile / Email / Username
- [ ] Password validation and optional OTP / Optional 2FA supported
- [ ] JWT / session token issued and active sessions tracked
- [ ] Concurrent Session Policy enforced per tenant (`Single Active Session` vs. `Multiple Concurrent Sessions`)
- [ ] Immediate logout / session revocation on exit, lock, or password/role change
- [ ] Invalid login blocked and login audit stored

---

## Epic 02 — RBAC & Governance

### Feature F-2.1: Role Management
**User Story US-2.1.1** (`Size: M` | `Points: 5` | `Release: R1` | `Owner: Backend + Frontend`): As an Owner, I want to assign roles so that users see only authorized modules.
- [ ] Role assignment supported (`Owner`, `Accountant`, `Warden`, `Assistant Warden`, `Kitchen Incharge`, `Runner`, `Parent`, `Student`, `CA / Auditor View-Only`)
- [ ] Permission matrix enforced (including custom overrides and scope limits)
- [ ] Scope-based access supported (branch / floor / module restrictions)
- [ ] Audit log created

### Feature F-2.2: Owner Override
**User Story US-2.2.1** (`Size: S` | `Points: 3` | `Release: R1` | `Owner: Backend + Frontend`): As an Owner, I want to approve special exceptions so that business operations continue under governance.
- [ ] Mandatory reason recorded
- [ ] Previous value preserved
- [ ] New value logged
- [ ] Append-only audit trail created (and Super Admin support access logged separately in Platform Audit Log, hidden from tenant users)

---

## Epic 03 — Property Management

### Feature F-3.1: Building Structure
**User Story US-3.1.1** (`Size: L` | `Points: 8` | `Release: R1` | `Owner: Backend + Frontend`): As an Owner, I want to define buildings, floors, flats, and rooms so that hostel structure is represented accurately.
- [ ] Building / Wing creation
- [ ] Floor creation
- [ ] Flat Mode (`ON / OFF`) toggle supported
- [ ] Room creation and capacity configuration
- [ ] Gender lock (`Boys` / `Girls`) validated before allocation and protected when active residents exist (requiring Owner approval, reallocation validation, and full audit)
- [ ] Capacity reduction blocked below current occupancy unless resolved/authorized

### Feature F-3.2: Bed Management
**User Story US-3.2.1** (`Size: L` | `Points: 13` | `Release: R1` | `Owner: Backend + Frontend`): As a Warden, I want to view live bed availability so that admissions and occupancy can be managed efficiently.
- [ ] Green beds (`Available`) displayed
- [ ] Yellow beds (`Reserved / Token`) displayed with expiry actions (*Confirm Admission*, *Extend Date*, *Cancel & Release*)
- [ ] Red beds (`Occupied`) displayed with student/batch/fee/attendance summary on click
- [ ] Blue beds (`Notice / Inspection Pending`) displayed until handover/damage inspection is cleared
- [ ] Grey beds (`Maintenance / Closed`) displayed
- [ ] Real-time counts visible

---

## Epic 04 — Customer & Admission

### Feature F-4.1: Customer Master
**User Story US-4.1.1** (`Size: M` | `Points: 5` | `Release: R1` | `Owner: Backend + Frontend`): As an Office User, I want to create customers so that admissions and mess registrations can be managed.
- [ ] Unique Customer Code generated per tenant and never reused
- [ ] `LifecycleStatus` (`Lead`, `Applicant`, `Resident`, `MessCustomer`, `FormerResident`, `Alumni`, `Inactive`) supported
- [ ] Customer Type (`Resident`, `Mess Customer`, `Former Resident`, `Former Customer`, `Alumni`) supported
- [ ] Duplicate code prevented
- [ ] Cross-mode / admission history preserved

### Feature F-4.2: Admission Process
**User Story US-4.2.1** (`Size: L` | `Points: 8` | `Release: R1` | `Owner: Backend + Frontend`): As a Warden, I want to admit a resident so that a bed becomes occupied officially.
- [ ] Admission created along workflow (`Enquiry -> Application -> Reserved -> Confirmed -> Checked-In -> Active -> Checkout -> Archived`)
- [ ] Documents attached
- [ ] Bed allocated
- [ ] Check-In required
- [ ] Bed becomes Red only after actual Check-In (token/future joining stays Yellow)

---

## Epic 05 — Bed Allocation & Transfers

### Feature F-5.1: Bed Allocation
**User Story US-5.1.1** (`Size: M` | `Points: 8` | `Release: R1` | `Owner: Backend + Frontend`): As a Warden, I want to allocate beds so that students occupy assigned rooms.
- [ ] Maximum one active bed per active resident
- [ ] Gender lock validation enforced
- [ ] Capacity validation enforced (over-allocation blocked without Owner override + reason)
- [ ] First-save-wins concurrent locking applied

### Feature F-5.2: Bed Transfer
**User Story US-5.2.1** (`Size: M` | `Points: 5` | `Release: R1` | `Owner: Backend + Frontend`): As a Warden, I want to shift a student so that room/bed changes are tracked.
- [ ] Old allocation closed and inspection status handled
- [ ] New allocation created
- [ ] Chronological shifting history preserved
- [ ] Fee / rent adjustment generated where applicable

---

## Epic 06 — Attendance & Leave

### Feature F-6.1: Attendance
**User Story US-6.1.1** (`Size: M` | `Points: 5` | `Release: R1` | `Owner: Backend + Frontend`): As a Warden, I want to mark attendance so that student presence and roll calls are tracked.
- [ ] Biometric, RFID, QR, Barcode, and Manual entries supported
- [ ] Manual failover available when hardware/network is unavailable
- [ ] Morning, evening, and night roll call supported
- [ ] Attendance source recorded

### Feature F-6.2: Gate Pass & Leave
**User Story US-6.2.1** (`Size: M` | `Points: 8` | `Release: R1` | `Owner: Backend + Frontend`): As a Warden, I want to issue leave and gate passes so that student movement is controlled.
- [ ] Out Time recorded
- [ ] Expected Return recorded
- [ ] Actual Return recorded (including `Early Return` indicator when returning ahead of schedule)
- [ ] Overdue / late return auto-detected
- [ ] Emergency exit flow and real-time parent alerts supported

---

## Epic 07 — Kitchen & Meal Management

### Feature F-7.1: Meal Plans
**User Story US-7.1.1** (`Size: S` | `Points: 3` | `Release: R1` | `Owner: Backend + Frontend`): As an Office User, I want to assign meal combinations so that kitchen planning and mess billing are accurate.
- [ ] Breakfast, Lunch, Snacks, and Dinner selectable in combinations (plus `Only Stay`)
- [ ] Effective date supported

### Feature F-7.2: Meal Eligibility
**User Story US-7.2.1** (`Size: L` | `Points: 8` | `Release: R1` | `Owner: Backend + Frontend`): As Kitchen Incharge, I want daily meal counts so that food preparation is accurate.
- [ ] Leave automatically adjusts meal counts
- [ ] Actual Return automatically re-enables subsequent eligible meals
- [ ] Kitchen Cutoff respected (post-cutoff additions require Manual Extra Plate Approval)
- [ ] Eligible meal count generated

---

## Epic 08 — Delivery & Container Tracking

### Feature F-8.1: Runner Delivery
**User Story US-8.1.1** (`Size: M` | `Points: 5` | `Release: R2` | `Owner: Backend + Frontend`): As a Runner, I want to confirm deliveries so that meal/container distribution is tracked.
- [ ] Route visible (`Hostel Dining`, `School Container`, `Individual Tiffin`)
- [ ] Delivery recorded
- [ ] Timestamp captured
- [ ] Mobile-friendly screen (with controlled offline queue failover)

### Feature F-8.2: Container Returns
**User Story US-8.2.1** (`Size: M` | `Points: 5` | `Release: R2` | `Owner: Backend + Frontend`): As a Runner, I want pending containers listed so that I can collect empty containers later.
- [ ] Pending status tracked alongside Delivered and Returned
- [ ] Student Name / Room Number visible
- [ ] Location visible
- [ ] Carry-forward to subsequent delivery rounds supported

---

## Epic 09 — Fees & Deposit Management

### Feature F-9.1: Installments
**User Story US-9.1.1** (`Size: M` | `Points: 8` | `Release: R1` | `Owner: Backend + Frontend`): As an Accountant, I want installment schedules so that fee collection and dues are controlled.
- [ ] Due dates generated (including multi-installment plans such as 50%, 30%, 20%)
- [ ] Open, Partial, Paid, and Overdue statuses tracked
- [ ] Discounts and waivers require Owner approval with reason

### Feature F-9.2: Security Deposit
**User Story US-9.2.1** (`Size: M` | `Points: 8` | `Release: R1` | `Owner: Backend + Frontend`): As an Accountant, I want deposit settlement so that checkout deductions and refunds are accurate.
- [ ] Security deposit held in separate Liability ledger
- [ ] Settlement order enforced: `Damage -> Fine -> Outstanding Fee -> Refund`
- [ ] Final refund / balance calculated with audit trail

---

## Epic 10 — PDC Engine

### Feature F-10.1: Post Dated Cheques
**User Story US-10.1.1** (`Size: M` | `Points: 5` | `Release: R1` | `Owner: Backend + Frontend`): As an Accountant, I want cheque tracking so that PDC collections and bounces are auditable.
- [ ] Received, Deposited, Cleared, Bounced, and Replaced statuses tracked
- [ ] Mismatch between PDC amount and installment amount flagged for Owner approval
- [ ] Bounce returns installment to Overdue / pending balance

### Feature F-10.2: Parent Child Chain
**User Story US-10.2.1** (`Size: S` | `Points: 3` | `Release: R1` | `Owner: Backend + Frontend`): As an Accountant, I want replacement linkage so that cheque history remains intact.
- [ ] Parent cheque preserved
- [ ] Child / replacement cheque linked
- [ ] Full parent-child chain visible

---

## Epic 11 — Accounting Engine

### Feature F-11.1: Vouchers
**User Story US-11.1.1** (`Size: XL` | `Points: 13` | `Release: R1` | `Owner: Backend + Frontend`): As an Accountant, I want double-entry voucher entry so that accounting remains balanced and auditable.
- [ ] `RV`, `PV`, `JV`, and `CV` supported
- [ ] Debit = Credit validation enforced (duplicate receipt numbers rejected)
- [ ] Reversal / adjustment vouchers used instead of direct overwrite

### Feature F-11.2: Period Locks
**User Story US-11.2.1** (`Size: M` | `Points: 5` | `Release: R1` | `Owner: Backend + Frontend`): As an Owner, I want accounting periods and opening balances locked so that historical data cannot be altered unchecked.
- [ ] Day lock, Month lock, and Year lock supported
- [ ] Opening balance import/lock rules enforced
- [ ] Reopen audit and Owner authorization mandatory

---

## Epic 12 — Inventory & Maintenance

### Feature F-12.1: Inventory
**User Story US-12.1.1** (`Size: M` | `Points: 5` | `Release: R2` | `Owner: Backend + Frontend`): As Kitchen Incharge, I want stock tracking so that ration/kitchen/store inventory remains controlled.
- [ ] Purchase, Issue, Consumption, and Adjustment tracked
- [ ] Minimum stock / low-stock alert generated

### Feature F-12.2: Maintenance
**User Story US-12.2.1** (`Size: S` | `Points: 3` | `Release: R2` | `Owner: Backend + Frontend`): As a Warden, I want maintenance tickets so that room/bed/facility repairs are tracked.
- [ ] Ticket creation
- [ ] Assignment
- [ ] Progress tracking
- [ ] Closure and asset/cost linkage

---

## Epic 13 — Staff Management

### Feature F-13.1: Staff Lifecycle
**User Story US-13.1.1** (`Size: M` | `Points: 5` | `Release: R2` | `Owner: Backend + Frontend`): As an Owner, I want staff records, attendance, and handovers maintained so that operations are governed.
- [ ] Active, On Leave, Auto-Locked, and Exited statuses supported
- [ ] Login-enabled staff auto-locked after `N` days of unapproved absence (Owner unlock required); Non-Login staff absence alerts Owner without login lock
- [ ] Exited staff immediately blocked
- [ ] Temporary handover supported during leave and reverted on return

---

## Epic 14 — Notifications

### Feature F-14.1: Notification Engine
**User Story US-14.1.1** (`Size: M` | `Points: 8` | `Release: R2` | `Owner: Backend + Frontend`): As System, I want automated and escalatable notifications so that stakeholders stay informed.
- [ ] SMS, WhatsApp, Email, and App Notification supported
- [ ] Template Versioning supported for auditability
- [ ] Delivery status tracked (`Queued`, `Sent`, `Delivered`, `Failed`, `Retrying`)
- [ ] Escalation rules and configurable time window (e.g., 30 min / 2 hr / 24 hr) supported for critical alerts

---

## Epic 15 — Audit & Security

### Feature F-15.1: Audit Log
**User Story US-15.1.1** (`Size: M` | `Points: 5` | `Release: R1` | `Owner: Backend + Frontend`): As an Owner, I want all critical actions logged and searchable so that compliance and governance are maintained.
- [ ] Actor, Timestamp, Old Value, New Value, and Reason captured in append-only log (no hard delete)
- [ ] Minimum 7-year retention enforced
- [ ] Search & filter by Entity Type, Entity ID, User, Date Range, and Action Type supported

---

## Epic 16 — Reports & Dashboards

### Feature F-16.1: Operational Dashboard
**User Story US-16.1.1** (`Size: M` | `Points: 5` | `Release: R2` | `Owner: Frontend + Backend`): As an Owner, I want real-time operational KPI visibility so that decisions are data-driven.
- [ ] Occupied, Vacant (Green), Reserved (Yellow), Notice/Inspection (Blue), and Maintenance (Grey) bed visibility
- [ ] Meal counts and delivery/container status visible
- [ ] Outstanding fees and alerts visible

### Feature F-16.2: Financial Reports
**User Story US-16.2.1** (`Size: M` | `Points: 8` | `Release: R2` | `Owner: Frontend + Backend`): As an Owner, I want financial reports and exports so that business performance is measurable.
- [ ] Ledger, Trial Balance, P&L, PDC Status, and Security Deposit Liability available
- [ ] Export to PDF, Excel, and CSV supported for authorized roles

---

## Epic 17 — Data Migration & Import

### Feature F-17.1: Customer & Master Import
**User Story US-17.1.1** (`Size: M` | `Points: 8` | `Release: R3` | `Owner: Backend + Frontend`): As an Owner, I want to import existing customers and master records from Excel/CSV so that migration to the new system is fast and error-free.
- [ ] Excel / CSV upload supported
- [ ] Preview screen displayed before final save
- [ ] Downloadable Error Report generated for invalid rows
- [ ] Dry Run validation supported without saving records
- [ ] Import batch audit log and rollback option supported

### Feature F-17.2: Opening Balance Import
**User Story US-17.2.1** (`Size: M` | `Points: 5` | `Release: R3` | `Owner: Backend`): As an Accountant, I want to import opening balances so that accounting starts accurately.
- [ ] Customer Outstanding balances supported
- [ ] Security Deposit balances supported
- [ ] Vendor balances supported
- [ ] Cash and Bank opening balances supported
- [ ] Opening balance lock & audit log enforced

---

## Epic 18 — Business Mode Management

### Feature F-18.1: Mode Switching
**User Story US-18.1.1** (`Size: M` | `Points: 5` | `Release: R3` | `Owner: Backend + Frontend`): As an Owner, I want to switch business modes so that system behavior matches operations.
- [ ] Hostel Mode (`Only Hostel`), Mess Mode (`Only Mess / Tiffin`), and `Combined Mode` supported
- [ ] Dependency validation blocks unsafe mode downgrade when active dependent records exist
- [ ] Historical data and ledgers preserved; audit log created

### Feature F-18.2: Visibility Engine
**User Story US-18.2.1** (`Size: S` | `Points: 3` | `Release: R3` | `Owner: Frontend + Backend`): As System, I want modules shown dynamically so that users see only relevant screens and APIs remain protected.
- [ ] Mode visibility matrix applied across UI navigation and screens
- [ ] Hidden modules inaccessible in active mode
- [ ] Backend APIs also enforce mode/permission restrictions

---

## Epic 19 — Backup & Recovery

### Feature F-19.1: Backup
**User Story US-19.1.1** (`Size: S` | `Points: 3` | `Release: R3` | `Owner: Backend + DevOps`): As an Owner, I want backups generated so that business data remains safe.
- [ ] Scheduled automated daily backups supported (RTO <= 4h, RPO <= 24h)
- [ ] Manual backup trigger supported
- [ ] Backup history and restore points recorded

### Feature F-19.2: Restore
**User Story US-19.2.1** (`Size: M` | `Points: 5` | `Release: R3` | `Owner: Backend + DevOps`): As an Owner, I want controlled restore so that data can be recovered safely when required.
- [ ] Restricted to authorized Owner / Super Admin workflow
- [ ] Mandatory reason recorded
- [ ] Full audit log created
- [ ] Post-restore verification supported

---

## Epic 20 — SaaS Administration

### Feature F-20.1: Plan Enforcement
**User Story US-20.1.1** (`Size: S` | `Points: 3` | `Release: R3` | `Owner: Backend + Frontend`): As a Super Admin, I want subscription plan limits enforced so that Basic, Pro, and Enterprise tiers remain clearly differentiated.
- [ ] Student / resident limits enforced
- [ ] Staff limits enforced
- [ ] Branch limits enforced
- [ ] Plan-based feature limits enforced

### Feature F-20.2: Tenant Suspension
**User Story US-20.2.1** (`Size: S` | `Points: 3` | `Release: R3` | `Owner: Backend + Frontend`): As a Super Admin, I want tenant suspension and reactivation support so that expired or non-compliant tenants are controlled cleanly.
- [ ] Suspend tenant action supported
- [ ] Reactivate tenant action supported
- [ ] Tenant data preserved during suspension
- [ ] Audit log created

---

## Backlog Prioritization Matrix

| Priority Tier | Meaning | Release | Epics Included |
| :--- | :--- | :--- | :--- |
| **P0 (MVP — Must Have)** | Core tenant/auth/RBAC, property & 5-color bed map, customer/admission/shifting, attendance/leave/meal cutoff, fee/PDC/deposit/double-entry accounting, and audit | **Release R1** | **Epic 01, Epic 02, Epic 03, Epic 04, Epic 05, Epic 06, Epic 07, Epic 09, Epic 10, Epic 11, Epic 15** |
| **P1 (Should Have)** | Runner delivery/containers, inventory/maintenance, staff lifecycle, notifications/escalation, and operational/financial dashboards & reports | **Release R2** | **Epic 08, Epic 12, Epic 13, Epic 14, Epic 16** |
| **P2 (Nice To Have / Scale)** | Excel/CSV data migration & opening balances, business mode switching & visibility engine, backup/restore governance, and SaaS plan/suspension controls | **Release R3** | **Epic 17, Epic 18, Epic 19, Epic 20** |

---

## Epic Dependency Matrix

| Epic | Depends On | Key Reason |
| :--- | :--- | :--- |
| **Epic 01** (Platform Foundation) | None | Base tenant isolation, auth & session policy |
| **Epic 02** (RBAC & Governance) | Epic 01 | Needs tenants & user sessions to enforce roles, scope & overrides |
| **Epic 03** (Property Management) | Epic 01, Epic 02 | Needs tenant/branch scope & role permissions for property & bed map |
| **Epic 04** (Customer & Admission) | Epic 01, Epic 02, Epic 03 | Needs customer master, RBAC & available/token beds for admission |
| **Epic 05** (Bed Allocation & Transfers) | Epic 03, Epic 04 | Needs bed states, gender/capacity rules & active admissions |
| **Epic 06** (Attendance & Leave) | Epic 02, Epic 04 | Needs resident records, role scopes & attendance/gate-pass workflows |
| **Epic 07** (Kitchen & Meal Management) | Epic 04, Epic 06 | Needs active residents/customers & leave/return events for meal counts |
| **Epic 08** (Delivery & Container Tracking) | Epic 04, Epic 07 | Needs meal eligibility & resident/location details for routes/containers |
| **Epic 09** (Fees & Deposit Management) | Epic 04, Epic 11 | Needs customer/admission & double-entry vouchers/ledgers |
| **Epic 10** (PDC Engine) | Epic 04, Epic 09, Epic 11 | Links directly to admission fee installments, bounce & accounting vouchers |
| **Epic 11** (Accounting Engine) | Epic 01, Epic 02 | Needs tenant/branch scope, role permissions & period lock governance |
| **Epic 12** (Inventory & Maintenance) | Epic 02, Epic 03, Epic 11 | Links property/kitchen items & stock/repair costs to ledgers |
| **Epic 13** (Staff Management) | Epic 01, Epic 02 | Extends user/staff lifecycle, attendance lock & temporary handover |
| **Epic 14** (Notifications) | Epic 01, Epic 02, Epic 06, Epic 09 | Delivers attendance/leave, fee/PDC & escalation alerts |
| **Epic 15** (Audit & Security) | Epic 01, Epic 02 | Cross-cutting append-only audit log for all state changes & overrides |
| **Epic 16** (Reports & Dashboards) | Epic 03–Epic 11, Epic 15 | Aggregates live beds, meals, dues, PDCs, ledgers & P&L |
| **Epic 17** (Data Migration & Import) | Epic 01, Epic 03, Epic 04, Epic 11 | Imports customers, property/admissions & opening balances safely |
| **Epic 18** (Business Mode Management) | Epic 01, Epic 02 | Controls module visibility & mode downgrade validation |
| **Epic 19** (Backup & Recovery) | Epic 01, Epic 02, Epic 15 | Protects tenant/system data with audited backup & restore |
| **Epic 20** (SaaS Administration) | Epic 01, Epic 15, Epic 18 | Enforces subscription plan quotas & tenant suspension with audit |

---

## End-to-End Requirement Traceability Matrix

| PRD Ref | SRS Ref | Epic | User Story | API Ref | DB Tables | Test Suite |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| Vision & Business Modes | SR-001 → SR-005 | Epic 01, Epic 18 | US-1.1.1, US-18.1.1, US-18.2.1 | F1, F2 | `tenants`, `tenant_config` | TS-001 |
| Roles & Governance | SR-100 → SR-103 | Epic 01, Epic 02 | US-1.2.1, US-2.1.1, US-2.2.1 | F3, F4 | `users`, `roles`, `permissions`, `user_roles` | TS-002 |
| Property Hierarchy | SR-200 → SR-204 | Epic 03 | US-3.1.1 | F5 | `buildings`, `floors`, `flats`, `rooms` | TS-003 |
| 5-Color Bed Engine | SR-201, SR-400 → SR-403 | Epic 03, Epic 05 | US-3.2.1, US-5.1.1, US-5.2.1 | F6, F7 | `beds`, `bed_allocations` | TS-004 |
| Customer Master & Admission | SR-300 → SR-303 | Epic 04 | US-4.1.1, US-4.2.1 | F8, F9 | `customers`, `admissions`, `guardians`, `documents` | TS-005 |
| Fees & Deposits | SR-900 → SR-1001 | Epic 09 | US-9.1.1, US-9.2.1 | F10, F11 | `fee_plans`, `installments`, `deposits` | TS-006 |
| PDC Engine | SR-1100 → SR-1102 | Epic 10 | US-10.1.1, US-10.2.1 | F12, F13 | `pdc_cheques` | TS-007 |
| Attendance | SR-500 → SR-502 | Epic 06 | US-6.1.1 | F14 | `attendance` | TS-008 |
| Leave & Gate Pass | SR-600 → SR-602 | Epic 06 | US-6.2.1 | F15 | `gate_passes`, `leave_requests` | TS-009 |
| Meal Eligibility | SR-700 → SR-703 | Epic 07 | US-7.1.1, US-7.2.1 | F16 | `meal_plans`, `meal_eligibility` | TS-010 |
| Delivery & Containers | SR-800 → SR-802 | Epic 08 | US-8.1.1, US-8.2.1 | F17, F18 | `deliveries`, `container_logs` | TS-011 |
| Accounting Engine | SR-1200 → SR-1204 | Epic 11 | US-11.1.1, US-11.2.1 | F19, F20 | `vouchers`, `voucher_entries`, `ledgers` | TS-012 |
| Inventory | SR-1300 → SR-1301 | Epic 12 | US-12.1.1 | F21 | `items`, `stock_transactions` | TS-013 |
| Maintenance | SR-1300 | Epic 12 | US-12.2.1 | F22 | `maintenance_tickets` | TS-014 |
| Staff Lifecycle | SR-1400 → SR-1402 | Epic 13 | US-13.1.1 | F23 | `staff`, `staff_attendance` | TS-015 |
| Notifications | SR-1500 → SR-1503 | Epic 14 | US-14.1.1 | F24 | `notifications`, `templates` | TS-016 |
| Visitor Management | SR-1600 → SR-1601 | Epic 06 / Additional | Future Story | F25 | `visitors` | TS-017 |
| Audit Engine | SR-1700 → SR-1702 | Epic 15 | US-15.1.1 | F26 | `audit_logs` | TS-018 |
| Reports & Dashboards | SR-1800 → SR-1801 | Epic 16 | US-16.1.1, US-16.2.1 | F27 | DB Views / Aggregations | TS-019 |
| Data Migration | DM-001 → DM-004 | Epic 17 | US-17.1.1, US-17.2.1 | F28 | `staging_imports` | TS-020 |
| Backup & Recovery | NFR-005 → NFR-007 | Epic 19 | US-19.1.1, US-19.2.1 | F29 | `backup_history` | TS-021 |
| SaaS Administration | SR-003 | Epic 20 | US-20.1.1, US-20.2.1 | F30 | `plan_limits`, `tenant_status` | TS-022 |