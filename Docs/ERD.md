# Entity Relationship Diagram (ERD)

## Maa Chhatralaya Management Software (SaaS-Ready)

* **Version:** 1.2
* **Status:** APPROVED, FINAL & FROZEN
* **Document Type:** Detailed Implementation Entity Relationship Diagram & Data Model Specification
* **Reference Docs:** `Docs/PRD.md`, `Docs/SRS.md` (`v1.3`), `Docs/USER_STORIES.md` (`v1.3`)
* **Primary Reference Site:** Maa Chhatralaya (~100–108 students, 3 floors, 6 flats, 24 rooms, school timing 8:30 AM–4:30 PM, 4-time meals + lunch/container/tiffin delivery)

---

## 1. Core Entities Overview

* **Tenant, Governance & Staff:**
  * `TENANT` — Top-level SaaS tenant boundary, business mode (`ONLY_HOSTEL`, `ONLY_MESS`, `COMBINED`), subscription plan (`Basic`, `Pro`, `Enterprise`), and global settings.
  * `BRANCH` — Physical hostel/mess branch under a tenant with operational and direct accounting ledger scopes (`BRANCH` → `LEDGER` for Branch-wise P&L, Cashbook, and Outstanding reporting).
  * `USER` — Authenticated system users, roles, custom permission overrides, floor/branch scopes, and active session tokens.
  * `STAFF` — Staff members (Cook, Warden, Security, Cleaner, Delivery Runner, etc.) with optional direct link to `USER` (`STAFF ||--o| USER : login_account`) for login-enabled roles.
  * `STAFF_ATTENDANCE` — Attendance logs, shift timing, payroll flags, auto-lock status, and temporary leave handover tracking.

* **Property & Live Bed Map:**
  * `BUILDING` → `FLOOR` → `FLAT` (optional via Flat Mode `ON/OFF`) → `ROOM` → `BED` — 5-level dynamic physical hierarchy.
  * `BED_ALLOCATION` — Active and historical resident-to-bed occupancy assignments with first-save-wins lock logic.
  * `BED_STATE_HISTORY` — Dedicated state transition log (`BedID`, `OldState`, `NewState`, `Reason`, `Actor`, `Timestamp`) tracking dynamic 5-color bed lifecycle (`Green` Available, `Yellow` Reserved, `Red` Occupied, `Blue` Notice Period, `Grey` Maintenance/Closed).

* **Customer, Lifecycle, Admission & Operations:**
  * `CUSTOMER` — Unified customer master with non-reusable `customer_code`, customer type (`Hostel Resident`, `External Mess Customer`), and active status.
  * `CUSTOMER_STATUS_HISTORY` — Audit-grade chronological lifecycle status tracking (`Lead -> Applicant -> Resident -> Former Resident -> Alumni -> Inactive`) with transition timestamp, actor, and rationale.
  * `GUARDIAN` — Parent, local guardian, and emergency contact details linked to customers (`CUSTOMER ||--o{ GUARDIAN : has`).
  * `DOCUMENT` — Vault for student identity, medical, academic, and legal documents (`DocumentID`, `CustomerID`, `DocumentType`, `FileURL`, `Version`, `ExpiryDate`).
  * `ADMISSION` — Admission application and workflow state (`Enquiry -> Application -> Reserved -> Confirmed -> Checked-In -> Active -> Checkout -> Archived`).
  * `ATTENDANCE` & `LEAVE_GATE_PASS` — Biometric/RFID/QR/Barcode/Manual attendance, roll call, `Out Time`, `Expected Return`, `Actual Return`, `Early Return`, and overdue tracking.
  * `VISITOR` — Visitor logs (`VisitorID`, `CustomerID`, `VisitorName`, `Mobile`, `Purpose`, `VisitDate`, `EntryTime`, `ExitTime`) with overdue outing alerts.
  * `MEAL_PLAN`, `MEAL_ELIGIBILITY` & `DELIVERY_CONTAINER` — 4-time meal combinations + `Only Stay`, leave/return headcount adjustments, kitchen cutoff approvals, and tiffin container dispatch/return logs.

* **Finance, Collections, PDC, Accounting, Lock & Audit:**
  * `FEE_PLAN` & `FEE_INSTALLMENT` — Annual/monthly/custom fee structures, 3-installment schedule (e.g., 50%, 30%, 20%), due dates, and discount/penalty records.
  * `PAYMENT_TRANSACTION` — Dedicated payment collection table (`TransactionID`, `CustomerID`, `InstallmentID`, `Mode`: `Cash`/`UPI`/`Cheque`/`PDC`/`NEFT`, `ReferenceNo`, `Amount`, `Status`) enabling partial payment tracking and direct generation of vouchers (`PAYMENT_TRANSACTION ||--o{ VOUCHER : generates`).
  * `PDC_CHEQUE` — Post-Dated Cheque ledger with replacement chain (`parent_pdc_id`), bounce penalty entries, and clearance tracking.
  * `SECURITY_DEPOSIT` — Balance Sheet liability tracking and checkout settlement order (`Damage -> Fine -> Outstanding Fee -> Refund`).
  * `ACCOUNT_HEAD` — Chart of Accounts master (`AccountHeadID`, `BranchID`, `Name`, `Type`: `Asset`/`Liability`/`Income`/`Expense`) structuring ledger categorization.
  * `VOUCHER`, `VOUCHER_ENTRY` & `LEDGER` — Double-entry financial vouchers (`RV`, `PV`, `JV`, `CV`), split entries, branch-level ledgers, and cashbook/bankbook links.
  * `PERIOD_LOCK` — Financial and operational accounting period lock engine (`LockID`, `TenantID`, `BranchID`, `LockType`: `DAY`/`MONTH`/`YEAR`, `LockedBy`, `LockedAt`) enforcing immutability on historical transactions.
  * `VENDOR`, `ITEM_MASTER`, `PURCHASE` & `STOCK_TRANSACTION` — Vendor master, kitchen/hostel inventory catalog, purchase orders, and stock movement logs.
  * `NOTIFICATION_TEMPLATE`, `NOTIFICATION` & `NOTIFICATION_LOG` — Template engine, system triggers, dispatch queue, and delivery status logs.
  * `AUDIT_LOG` — Immutable, append-only system audit trail (`Actor`, `Timestamp`, `Reason`, `Old Value`, `New Value`) with tenant vs platform isolation.

---

## 2. High-Level Relationship Tree

```text
TENANT
 ├── BRANCH
 │    ├── BUILDING ─▶ FLOOR ─▶ FLAT (Optional) ─▶ ROOM ─▶ BED ─▶ BED_ALLOCATION
 │    │                                                    └── BED_STATE_HISTORY
 │    ├── STAFF (optional link ─▶ USER) ─▶ STAFF_ATTENDANCE
 │    ├── VENDOR ─▶ PURCHASE ─▶ STOCK_TRANSACTION (linked to ITEM_MASTER)
 │    ├── ACCOUNT_HEAD ─▶ LEDGER (Branch Chart of Accounts)
 │    ├── VOUCHER ─▶ VOUCHER_ENTRY ─▶ LEDGER
 │    ├── PERIOD_LOCK (DAY / MONTH / YEAR accounting locks)
 │    └── AUDIT_LOG
 ├── USER ─▶ ROLE_PERMISSION
 ├── NOTIFICATION_TEMPLATE ─▶ NOTIFICATION ─▶ NOTIFICATION_LOG
 └── CUSTOMER
      ├── GUARDIAN
      ├── DOCUMENT
      ├── CUSTOMER_STATUS_HISTORY
      ├── ADMISSION
      ├── BED_ALLOCATION
      ├── ATTENDANCE
      ├── LEAVE_GATE_PASS
      ├── VISITOR
      ├── NOTIFICATION_LOG
      ├── MEAL_PLAN ─▶ MEAL_ELIGIBILITY ─▶ DELIVERY_CONTAINER
      ├── FEE_PLAN ─▶ FEE_INSTALLMENT ─▶ PAYMENT_TRANSACTION ─▶ VOUCHER
      ├── PDC_CHEQUE (Self-referencing parent_pdc_id chain)
      └── SECURITY_DEPOSIT
```

---

## 3. Mermaid Entity Relationship Diagram

```mermaid
erDiagram
    TENANT ||--|{ BRANCH : owns
    TENANT ||--|{ USER : manages
    TENANT ||--|{ CUSTOMER : registers
    TENANT ||--|{ NOTIFICATION_TEMPLATE : configures
    TENANT ||--|{ AUDIT_LOG : records

    BRANCH ||--|{ BUILDING : has
    BRANCH ||--|{ STAFF : employs
    BRANCH ||--|{ VENDOR : works_with
    BRANCH ||--|{ ACCOUNT_HEAD : defines
    ACCOUNT_HEAD ||--|{ LEDGER : categorizes
    BRANCH ||--|{ LEDGER : maintains_books
    BRANCH ||--|{ VOUCHER : posts
    BRANCH ||--o{ PERIOD_LOCK : enforces

    STAFF ||--o| USER : login_account
    STAFF ||--o{ STAFF_ATTENDANCE : tracks

    BUILDING ||--|{ FLOOR : contains
    FLOOR ||--o{ FLAT : optional_unit
    FLOOR ||--|{ ROOM : contains
    FLAT ||--o{ ROOM : groups
    ROOM ||--|{ BED : contains
    BED ||--o{ BED_STATE_HISTORY : transitions

    CUSTOMER ||--o{ GUARDIAN : has
    CUSTOMER ||--o{ DOCUMENT : uploads
    CUSTOMER ||--|{ CUSTOMER_STATUS_HISTORY : tracks_journey
    CUSTOMER ||--|{ ADMISSION : has
    CUSTOMER ||--o{ BED_ALLOCATION : occupies
    BED ||--o{ BED_ALLOCATION : assigned_in

    CUSTOMER ||--o{ ATTENDANCE : logs
    CUSTOMER ||--o{ LEAVE_GATE_PASS : requests
    CUSTOMER ||--o{ VISITOR : receives
    CUSTOMER ||--o{ NOTIFICATION_LOG : notified_about

    NOTIFICATION_TEMPLATE ||--|{ NOTIFICATION : instantiates
    NOTIFICATION ||--|{ NOTIFICATION_LOG : delivers

    CUSTOMER ||--o{ MEAL_PLAN : subscribes
    MEAL_PLAN ||--o{ MEAL_ELIGIBILITY : generates
    MEAL_ELIGIBILITY ||--o{ DELIVERY_CONTAINER : dispatches

    CUSTOMER ||--o{ FEE_PLAN : enrolled_in
    FEE_PLAN ||--|{ FEE_INSTALLMENT : schedules
    CUSTOMER ||--o{ PAYMENT_TRANSACTION : makes
    FEE_INSTALLMENT ||--o{ PAYMENT_TRANSACTION : collects
    PAYMENT_TRANSACTION ||--o{ PDC_CHEQUE : processed_via
    PAYMENT_TRANSACTION ||--o{ VOUCHER : generates
    PDC_CHEQUE |o--o{ PDC_CHEQUE : replaces_parent

    CUSTOMER ||--o| SECURITY_DEPOSIT : holds_liability
    VOUCHER ||--|{ VOUCHER_ENTRY : balances
    LEDGER ||--|{ VOUCHER_ENTRY : posts_to

    VENDOR ||--o{ PURCHASE : supplies
    ITEM_MASTER ||--o{ STOCK_TRANSACTION : records_stock
    PURCHASE ||--o{ STOCK_TRANSACTION : adds_stock

    USER ||--o{ AUDIT_LOG : performs
```

---

## 4. Architectural Rules & Implementation Notes

1. **Branch-Level Chart of Accounts:** `ACCOUNT_HEAD` structures Assets, Liabilities, Income, and Expenses per branch, connecting directly to `LEDGER` for strict CA-ready Trial Balance, Balance Sheet, and P&L reports.
2. **Collection Tracking & Voucher Generation:** `PAYMENT_TRANSACTION` separates payment collection modes (Cash, UPI, Cheque, PDC, NEFT) from installments, allowing exact partial payment tracking and direct generation of accounting vouchers (`PAYMENT_TRANSACTION ||--o{ VOUCHER : generates`).
3. **Staff Login Decoupling:** Non-administrative staff exist solely in `STAFF`, while login-enabled staff (wardens, managers, owners) link optionally to `USER` (`STAFF ||--o| USER`).
4. **Audit-Grade State & History Tracking:**
   * `BED_STATE_HISTORY` captures all bed status transitions (`Green` → `Yellow` → `Red` → `Blue` → `Grey`) with required rationale and actor metadata.
   * `CUSTOMER_STATUS_HISTORY` preserves the complete lifetime funnel (`Lead` to `Alumni`) for CRM analytics and historical compliance.
5. **Immutable Period Locking:** The `PERIOD_LOCK` table strictly prevents backend mutation or deletion of vouchers, entries, and operational state logs once a Day, Month, or Financial Year lock is executed by an authorized Owner or Accountant.