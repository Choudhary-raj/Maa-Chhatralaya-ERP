# Software Requirements Specification (SRS)
## Maa Chhatralaya Management Software (SaaS-Ready)

- **Version:** 1.3
- **Document Type:** Software Requirements Specification (SRS)
- **Reference PRD:** PRD — Maa Chhatralaya Management Software (SaaS-Ready)
- **Primary Reference Site:** Maa Chhatralaya (~100–108 students, 3 floors, 6 flats, 24 rooms, school timing 8:30 AM–4:30 PM, 4-time meals + lunch/container/tiffin delivery)

---

## 1. Introduction

### 1.1 Purpose
This document specifies the technical and functional requirements for the **Maa Chhatralaya Management Software**, built first for Maa Chhatralaya and architected for multi-tenant Hostel/Mess/Tiffin SaaS rollout.

The system SHALL govern:
- Admissions & Customer Lifecycle
- Property Hierarchy & Live Bed Management
- Attendance, Gate Pass & Leave Management
- Meal Plans, Kitchen Cutoff & Container/Tiffin Delivery
- Fee Plans, Installments, PDC Chains & Security Deposit Settlement
- Double-Entry Accounting, Period Locks & Financial/Operational Reporting
- Staff Lifecycle, Role-Based Access Control (RBAC) & Tamper-Proof Audit Trail
- Multi-Tenant Isolation & SaaS Subscription Control

### 1.2 Scope & Selectable Business Modes
The system SHALL support three selectable business modes while preserving historical data and ledgers when switching modes:
1. **Only Hostel (Maa Chhatralaya Mode):** Residential room/bed management with 2-step mess plan (Hostel Dining / Bulk Container Delivery); external mess customer features hidden.
2. **Only Mess / Tiffin Center:** Meal/tiffin operations only; room/bed features hidden.
3. **Combined (Hostel + External Mess):** Unified dashboard, kitchen, accounting/P&L, and staff login with seamless conversion between Mess-Only customer and Hostel Resident while preserving Customer ID and ledger history.

### 1.3 User Roles & Actors
- **Super Admin (Platform):** Manages SaaS tenants, plans/validity, and platform-level support/privacy controls.
- **Hostel Owner / Admin:** Full operational and financial control, multi-branch switching, approvals/waivers, day/month/year locks, and P&L access.
- **Accountant:** Fee/expense/voucher entry and ledger visibility without delete rights or unauthorized overrides.
- **Warden / Assistant Warden:** Daily operations, attendance, gate pass, admissions/bed allocation, maintenance tickets, and non-login staff attendance (no P&L/bank access).
- **Kitchen Incharge:** Meal headcounts by meal plan/location, cutoff/extra-plate requests, and ration/kitchen stock tracking.
- **Delivery Staff (Runner):** Route-wise container/tiffin delivery and pending empty-container return tracking.
- **Parent / Student:** Attendance alerts, lunch/container updates, fee/PDC status, and meal menu visibility.

---

## 2. System Architecture & Multi-Tenant Requirements

- **SR-001 Multi-Tenant Architecture:** The system SHALL support multiple tenants, multi-branch structures per tenant, tenant-specific configuration, and academic/financial session lifecycles (Current, Previous, Session Lock, Archive).
- **SR-002 Tenant Isolation & Super Admin Governance:** Tenant A data MUST NOT be visible to Tenant B. Super Admin support access SHALL be strictly logged (`Actor`, `Timestamp`, `Reason`) in a Platform Audit Log isolated from tenant users.
- **SR-003 SaaS Subscription Control:** The system SHALL support **Basic**, **Pro**, and **Enterprise** plans with validity tracking and capacity/feature limits.
- **SR-004 Mode Switch Integrity:** Changing business modes SHALL dynamically show/hide relevant modules without deleting or corrupting historical records or ledgers.
- **SR-005 Mode Change Downgrade Validation:** The system SHALL prevent downgrading or switching business modes (for example, `Combined -> Only Hostel`) when active records or dependencies exist on modules that would be disabled, until resolved or explicitly handled per rule.

---

## 3. Authentication & Authorization

- **SR-100 Login:** Users MUST authenticate via registered identifier (Mobile/Email/Username) with Password or OTP, with **Optional 2FA Support**.
- **SR-101 Session Security:** The system SHALL issue JWT/session tokens, track active login sessions, and enforce immediate logout/session revocation on exit, lock, or password/role change.
- **SR-102 Role-Based Access Control (RBAC):** Access SHALL be enforced by combining **Role**, **Custom Permission Overrides**, and **Scope Assignment** (such as branch or floor restriction).
- **SR-103 Concurrent Session Policy:** The system SHALL support a configurable session policy per tenant allowing either **Single Active Session** or **Multiple Concurrent Sessions** (for example, Owner signed in on PC and mobile simultaneously, or strict single-session enforcement).
- **SR-104 Platform vs Business Roles (approved 2026-12-19; partly implemented):** SUPER_ADMIN is for the platform team only; the customer Business Owner is ADMIN. Platform-team access to customer data SHALL require authorization, a reason and an audit record (NOT IMPLEMENTED). Existing access SHALL NOT be removed abruptly.
- **SR-105 Student Data Permissions (approved principle 2026-12-19; `student.view` implemented, the rest NOT IMPLEMENTED):** Student access SHALL be permission-first with separate list, detail, contact and create permissions. Contact data SHALL be readable only with its own permission. The list permission SHALL NOT grant private details.

---

## 4. Property Management Requirements

- **SR-200 Property Hierarchy & Flat Mode Toggle:** The system SHALL support `Building / Wing -> Floor -> Optional Flat / Unit -> Room -> Bed`, with a configurable **Flat Mode (`ON / OFF`)** and bulk room/bed generation.
- **SR-201 Bed States & 5-Color Live Map:** The system SHALL track bed states and map colors:
  - **Available (`Green`):** Vacant bed ready for check-in after handover/inspection clearance.
  - **Occupied (`Red`):** Active resident assigned upon actual check-in; clicking shows student/batch/fee/attendance summary.
  - **Reserved / Token (`Yellow`):** Reserved via token/future joining until check-in; on token expiry, Owner gets three actions: *Confirm Admission*, *Extend Date*, or *Cancel & Release*.
  - **Notice / Inspection Pending (`Blue`):** Vacate notice or pending handover/damage inspection; transitions to `Available (Green)` only after inspection clearance, or `Maintenance (Grey)` if repair is needed.
  - **Maintenance / Closed (`Grey`):** Under repair (AC, bed, paint, plumbing) or temporarily closed.
- **SR-202 Capacity & Roommate Rules:** The system SHALL prevent over-allocation unless **Owner Override** with recorded reason is granted, and SHALL support room/bed tags (AC/Non-AC, Single/Bunk) and batch/class/gender roommate matching.
- **SR-203 Gender Lock Validation:** Gender lock (`Boys` / `Girls`) at building/wing/floor/room level SHALL be strictly validated before allocation.
- **SR-204 Capacity Reduction Protection:** Room/bed capacity SHALL NOT be reduced below current occupancy or active allocations unless all capacity/occupancy violations are resolved (or governed by explicit authorized override with audit log).

---

## 5. Admission & Customer Master Requirements

- **SR-300 Customer Master & Lifecycle Status:** The system SHALL maintain a unified **Customer Master** supporting resident students and external mess/tiffin customers, including a `LifecycleStatus` field supporting values such as `Lead`, `Applicant`, `Resident`, `MessCustomer`, `FormerResident`, `Alumni`, and `Inactive`.
- **SR-301 Customer Types:** Supported operational types/statuses SHALL include `Resident`, `Mess Customer`, `Former Resident`, `Former Customer`, and `Alumni`.
- **SR-302 Unique Customer Code:** The system MUST generate a unique Customer Code per tenant and preserve it across mode conversions or re-admissions.
- **SR-303 Admission Workflow:** The system SHALL enforce state transitions across `Enquiry -> Application -> Reserved -> Confirmed -> Checked-In -> Active -> Checkout -> Archived` (with `Red` occupied state triggered on actual Check-In, not mere token/application).
- **SR-304 Registration vs Admission (approved 2026-12-19; NOT IMPLEMENTED):** Registration SHALL create the person record without a bed and without hostel-attendance eligibility; Admission SHALL be a separate step that assigns an available bed. See `backend/DECISIONS_LOG.md`, 'Registration and Admission Are Separate; Re-admission Rules'.
- **SR-305 Re-admission (approved 2026-12-19; NOT IMPLEMENTED):** A re-admission SHALL retain the person, the Customer Code (see SR-302) and the history, and SHALL create a new agreement with the current plan and pricing; earlier agreements and prices SHALL NOT change.
- **SR-306 Duplicate Contacts (approved 2026-12-19; NOT IMPLEMENTED):** The system SHALL warn about a duplicate mobile or email and SHALL NOT block automatically; an acknowledgement SHALL be audited.
- **SR-307 Only Food (approved 2026-12-19; NOT IMPLEMENTED):** An Only Food customer SHALL be served without a Hostel Admission or bed, on a subscription, with advance and partial payments allowed and an optional refundable Security Deposit.
- **SR-308 Legacy Data (approved 2026-12-19):** Legacy student, bed and allocation data SHALL NOT be assumed valid and SHALL NOT be repaired automatically.

---

## 6. Bed Allocation & Transfer Requirements

- **SR-400 Single Active Bed:** An active resident SHALL hold at most one active bed at a time.
- **SR-401 Token Reservation Rule:** Token/future joining SHALL keep the bed `Yellow` until actual Check-In converts it to `Red`.
- **SR-402 Concurrent Lock:** Concurrent bed bookings SHALL follow **First-Save Wins** with atomic state locking to prevent double booking.
- **SR-403 Allocation & Shifting History:** All bed assignments and mid-session room/bed transfers SHALL be preserved in chronological history along with fee/rent adjustment records.

---

## 7. Attendance Requirements

- **SR-500 Attendance Sources:** The system SHALL support `Biometric`, `RFID`, `QR`, `Barcode`, and `Manual` attendance entries.
- **SR-501 Manual Failover:** Manual attendance entry SHALL remain available whenever automated devices fail or are offline.
- **SR-502 Morning, Evening & Night Roll Call:** The system SHALL support scheduled roll calls and morning/evening/night attendance tracking.
- **SR-503 Central Attendance Engine (PROPOSED 2026-12-19; not approved; NOT IMPLEMENTED):** Configurable methods (QR, Barcode, RFID, Face, Fingerprint, manual) and Entry/Exit tracking through one central engine, refining SR-500 and SR-501.

---

## 8. Leave & Gate Pass Requirements

- **SR-600 Gate Pass & Leave Timestamps:** Leave/gate-pass records SHALL capture `Out Time`, `Expected Return`, and `Actual Return`, and record an `Early Return` indicator when returning ahead of schedule.
- **SR-601 Overdue Detection:** The system SHALL automatically flag overdue/late returns past expected return time.
- **SR-602 Emergency Exit Mode:** Emergency exits SHALL support expedited/bypass approval flow while capturing mandatory audit details and notifications.

---

## 9. Meal Management Requirements

- **SR-700 Meal Plans:** The system SHALL support `Breakfast`, `Lunch`, `Snacks`, and `Dinner` in any valid combination (plus `Only Stay` where meals are off).
- **SR-701 Daily Meal Eligibility:** The system SHALL compute daily eligible meal counts per active customer/resident.
- **SR-702 Leave & Return Integration:** Approved/active leave SHALL automatically deduct affected meals, and marking `Actual Return` SHALL automatically re-enable subsequent eligible meals.
- **SR-703 Kitchen Cutoff:** Changes or returns before the configured **Kitchen Cutoff** SHALL auto-update counts; post-cutoff additions SHALL require **Manual Extra Plate Approval**.
- **SR-704 Meal Service Tracking (PROPOSED 2026-12-19; not approved; NOT IMPLEMENTED):** Independent tracking of Breakfast, Lunch, Snacks and Dinner service with eligibility, duplicate prevention, manual confirmation, a dashboard, audit and a future hardware integration point. Meal receipt, actual consumption and hostel attendance SHALL remain separate records.

---

## 10. Delivery & Container Requirements

- **SR-800 Distribution Routes:** The system SHALL support `Hostel Dining`, `School Container` (bulk/school delivery), and `Individual Tiffin` routes.
- **SR-801 Runner Mobility:** Delivery runners SHALL have mobile-friendly screens for route dispatch and delivery confirmation.
- **SR-802 Container Return Tracking:** The system SHALL track `Delivered`, `Returned`, and `Pending` containers and carry forward pending empty containers with `Student Name`, `Room Number`, and `Location` to subsequent delivery rounds.

---

## 11. Fee Management Requirements

- **SR-900 Fee Structures:** The system SHALL support `Annual Package`, `Monthly Rent`, and `Custom Package` structures (including multi-installment plans such as 50%, 30%, 20%).
- **SR-901 Installment Schedule:** The system SHALL generate and track installment due dates and amounts.
- **SR-902 Discounts & Waivers:** Fee discounts, late-fee waivers, or penalty waivers SHALL require **Owner Approval** with a recorded reason.
- **SR-903 Due Status Monitoring:** The system SHALL track installment/invoice statuses as `Open`, `Partial`, `Paid`, and `Overdue`.

---

## 12. Security Deposit Requirements

- **SR-1000 Separate Deposit Liability:** Security deposits SHALL be recorded in a dedicated **Security Deposit Liability** ledger separate from operational fee income.
- **SR-1001 Settlement Sequence:** During checkout/settlement, deductions and refunds SHALL follow the strict sequence: `Damage -> Fine -> Outstanding Fee -> Refund` (with Owner waiver support where applicable).

---

## 13. Post-Dated Cheque (PDC) Requirements

- **SR-1100 PDC Tracking:** The system SHALL track `Cheque Number`, `Bank`, `Amount`, `Due Date`, and `Status` (`Received`, `Deposited`, `Cleared`, `Bounced`, `Replaced`).
- **SR-1101 Bounce Handling:** When a cheque bounces, the system SHALL revert the corresponding installment to `Overdue` / pending balance and record bounce details.
- **SR-1102 Parent-Child Cheque Chain:** Replacement or re-issued cheques SHALL remain linked to the original/parent cheque in a traceable chain.

---

## 14. Accounting & Period Lock Requirements

- **SR-1200 Double-Entry Accounting:** Every financial transaction SHALL generate a balanced double-entry voucher.
- **SR-1201 Voucher Types:** The system SHALL support `RV` (Receipt Voucher), `PV` (Payment Voucher), `JV` (Journal Voucher), and `CV` (Contra Voucher).
- **SR-1202 Ledger Integrity:** For every voucher and trial balance period, total debits MUST equal total credits.
- **SR-1203 Period Locks & Reversals:** The system SHALL support `Day`, `Month`, and `Year` locks; locked periods SHALL block unauthorized edits, and posted entries SHALL be corrected via reversal/adjustment vouchers rather than direct overwrite.
- **SR-1204 Opening Balance Lock:** Opening balances SHALL be importable/set once per setup/session lock, and any subsequent correction SHALL occur only through a controlled adjustment/journal voucher with full audit trail.

---

## 15. Inventory & Maintenance Requirements

- **SR-1300 Stock & Maintenance Tracking:** The system SHALL track ration/kitchen/asset `Purchase`, `Issue`, `Consumption`, and `Adjustment`, as well as room/bed `Maintenance Tickets` and asset tags.
- **SR-1301 Minimum Stock Alerts:** The system SHALL generate alerts when stock drops below configured minimum thresholds.

---

## 16. Staff Lifecycle & Handover Requirements

- **SR-1400 Staff Lifecycle & Auto-Lock:** Staff statuses SHALL support `Created`, `Active`, `On Leave`, `Auto-Locked`, and `Exited` (exited staff immediately blocked). Login-enabled staff SHALL auto-lock after `N` consecutive days of unapproved absence, requiring **Owner** unlock.
- **SR-1401 Non-Login Staff:** Staff without system login (such as kitchen/cleaning/helper staff) SHALL have attendance recorded by authorized staff/Warden and alert the Owner on absence without triggering login auto-lock.
- **SR-1402 Temporary Handover:** The Owner SHALL be able to assign temporary role/responsibility handover during staff leave and automatically revert privileges upon return.

---

## 17. Notification Requirements

- **SR-1500 Notification Channels & Template Versioning:** The system SHALL support `SMS`, `WhatsApp`, `Email`, and `App Notification` for attendance, leave, delivery, fee due, and alerts, with **Template Versioning** so historical notifications remain auditable against the exact template version used.
- **SR-1501 Delivery Status Tracking:** Every notification SHALL track delivery state (`Queued`, `Sent`, `Delivered`, `Failed`, `Retrying`).
- **SR-1502 Notification Escalation:** For critical notifications (such as `Fee Due`, `Late Return`, or `PDC Bounce`), the system SHALL support configurable escalation rules when primary channels fail or remain unacknowledged.
- **SR-1503 Escalation Window:** The escalation time window SHALL be configurable (for example, `30 Minutes`, `2 Hours`, or `24 Hours`) before triggering the next escalation step or alert.

---

## 18. Visitor Management Requirements

- **SR-1600 Visitor Entry:** Visitor logs SHALL capture `Name`, `Mobile`, `Purpose`, linked student/resident (if applicable), `In Time`, and `Out Time`.
- **SR-1601 Overdue Visitor Flagging:** The system SHALL flag visitors still inside past expected or daily closing hours without an exit entry.

---

## 19. Audit & Governance Requirements

- **SR-1700 No Hard Delete:** Core operational and financial records SHALL use status transitions (`Cancelled`, `Reversed`, `Voided`, `Archived`) instead of hard deletion.
- **SR-1701 Immutable Audit Fields & Retention:** Every state change or Owner override MUST record `Actor`, `Timestamp`, `Reason`, `Old Value`, and `New Value` in an append-only audit log. **Audit records SHALL never be deleted and SHALL have a minimum retention period of 7 years.**
- **SR-1702 Audit Searchability:** Audit logs SHALL support filtering and search by `Entity Type`, `Entity ID`, `User`, `Date Range`, and `Action Type`.

---

## 20. Reporting & Export Requirements

- **SR-1800 Operational Reports:** The system SHALL provide `Occupancy / 5-Color Bed Status`, `Attendance`, `Leave & Gate Pass`, `Meal Counts & Delivery`, `Inventory / Stock`, and `Visitor Logs`.
- **SR-1801 Financial Reports & Exports:** The system SHALL provide `Fee Outstanding`, `PDC Status`, `Ledger`, `Trial Balance`, `Profit & Loss (P&L)`, and `Security Deposit Liability`, supporting export in **`Excel`, `PDF`, and `CSV`** formats for authorized roles.

---

## 21. Non-Functional Requirements (NFR)

- **NFR-001 Performance:** Dashboard load in `<= 3 sec`, search in `<= 2 sec`, and typical API responses in `<= 1 sec`.
- **NFR-002 Availability:** Target `99.5%` uptime.
- **NFR-003 Security:** `HTTPS`-only transport, salted/hashed passwords, strict tenant isolation, RBAC enforcement, and append-only audit logging.
- **NFR-004 Scalability:** Support `100+` students initially (Maa Chhatralaya) up to `1,000+` students, multiple branches, and multiple tenants.
- **NFR-005 Backup & Restore:** Support scheduled backups, manual backups, and audited restore operations.
- **NFR-006 Backup Frequency:** Automated **Daily** backups SHALL be executed and verified.
- **NFR-007 Recovery Objective (SLA):** Target **RTO <= 4 Hours** (Recovery Time Objective) and **RPO <= 24 Hours** (Recovery Point Objective).
- **NFR-008 Themes (approved 2026-12-19; NOT IMPLEMENTED):** The user interface SHALL offer Light, Dark and System themes, with System as the default.

---

## 22. Acceptance Criteria

The software SHALL NOT be marked complete until all of the following pass:
- [ ] PRD Compliant (all locked rules and edge cases verified)
- [ ] API & State Machine Tested
- [ ] Append-Only Audit & Override Logging Tested
- [ ] RBAC & Scope Isolation Tested
- [ ] Double-Entry Accounting & Period Locks Validated
- [ ] PDC Bounce & Parent-Child Chain Validated
- [ ] Security Deposit Settlement Order Validated
- [ ] Business Mode Switching & Tenant Isolation Validated
- [ ] Data Migration Tested
- [ ] Backup Restore Tested
- [ ] Performance Benchmarks Validated
- [ ] Security Review Completed
- [ ] User Acceptance Testing (UAT) Approved

---

## 23. Business Rule Specification (BRS)

- **BR-001 Single Active Admission per Branch:** One Customer = Maximum One Active Admission per Branch.
- **BR-002 Single Active Bed per Resident:** One Resident = Maximum One Active Bed at any time.
- **BR-003 Occupied Bed Protection:** An `Occupied` bed CANNOT be assigned to another resident without prior vacate/checkout and inspection clearance.
- **BR-004 Non-Reusable Customer Code:** A Customer Code, once generated within a tenant, SHALL NEVER be reused.
- **BR-005 Controlled Gender Lock Change:** Gender lock (`Boys` / `Girls`) changes on a wing, floor, or room SHALL NOT be allowed while active residents exist on that unit, and SHALL require **Owner Approval**, **Full Audit Logging**, and **Reallocation Validation**.
- **BR-006 Token vs. Check-In Color Rule:** Token/future joining keeps the bed `Yellow`; actual Check-In transitions it to `Red`.
- **BR-007 Deposit Liability & Settlement Order:** Security deposit stays in a separate Liability ledger and settles strictly in the order: `Damage -> Fine -> Outstanding Fee -> Refund`.
- **BR-008 Controlled Offline Queue (V1):** Limited offline queueing/failover is permitted for manual attendance/gate-pass and runner delivery status updates, syncing upon connectivity restoration.

---

## 24. Error & Exception Handling

- **ER-001 Double Bed Allocation Attempt:** If a bed is already locked/allocated concurrently or occupied, **Reject Transaction** and display a clear validation error (`First-Save Wins`).
- **ER-002 Duplicate Receipt Number:** If a duplicate receipt number is submitted within a tenant/scope, **Reject Save** and display a validation error.
- **ER-003 PDC Amount Mismatch (`PDC Amount != Installment Amount`):** Flag mismatch and **Require Owner Approval** with recorded reason before posting/accepting.
- **ER-004 Period Locked:** If a transaction or edit targets a `Day`, `Month`, or `Year` locked period, **Block Transaction** and inform the user (reopening requires Owner authorization + audit log).
- **ER-005 Gender Lock Mismatch:** If a resident's gender conflicts with the target wing/floor/room gender lock, **Reject Allocation** and display a validation error.
- **ER-006 Post-Cutoff Meal Addition Without Approval:** If a return/addition occurs after Kitchen Cutoff without manual extra-plate approval, **Hold/Reject Auto-Addition** and route for required approval.

---

## 25. Data Migration Requirements

- **DM-001 Supported Import Formats & Entities:** The system SHALL support **Excel/CSV Import** for:
  - `Student / Customer Import`
  - `Fee & Outstanding Balance Import`
  - `Security Deposit Import`
  - `Vendor Import`
  - `Opening Balances & Chart/Ledger Import`
- **DM-002 Pre-Import Validation & Preview:** Before committing imported records, the system SHALL run validation checks, display a **Preview**, and generate a downloadable **Error Report** for invalid rows.
- **DM-003 Rollback Option:** Failed or erroneous migration batches SHALL support a **Rollback Option** (or atomic batch reversal) with full audit logging.
- **DM-004 Dry Run Import:** The system SHALL support a **Dry Run** validation mode that checks and previews import rows and errors without saving any records.

---

## 26. Integration Requirements

- **IR-001 Attendance Hardware:** Integration support/interfaces for `Biometric Devices`, `RFID`, and `Barcode / QR` scanners/readers.
- **IR-002 Messaging & Notification Providers:** Integration support for `SMS Gateway`, `WhatsApp Provider`, and `Email Provider`.
- **IR-003 Payment Gateway:** Integration support for online `Payment Gateway` collection/reconciliation where enabled.

---

## 27. Out of Scope (Version 1)

The following items are explicitly **Out of Scope for Version 1** to prevent scope creep and keep V1 delivery focused:
- Face Recognition attendance
- GPS Tracking for vehicles/runners/students
- Full School ERP or Learning Management System (LMS)
- Public Online Admission Portal
- AI Chatbot
- Full Payroll Processing engine
- Full multi-device Offline Sync engine (beyond V1 controlled manual attendance/gate-pass and runner delivery queue)
```[cite: 1, 2, 3, 4]

---

गुरुजी, `Docs/SRS.md` (`v1.3`) के साथ आपका तकनीकी स्पेसिफिकेशन पूरा हो गया है[cite: 1, 2, 3, 4]। अब **Task-by-Task Build Instructions** तैयार करें या **Database Schema & Core APIs** की ओर चलें[cite: 2, 3]?