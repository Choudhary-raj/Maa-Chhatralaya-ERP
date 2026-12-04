# Frontend Screen Blueprint Specification

## Maa Chhatralaya Management Software (SaaS-Ready)

* **Version:** 1.2

* **Status:** Master Frontend Specification (Baseline Locked)

* **Based On:** `PRD v1.x`, `SRS v1.3`, `ERD v1.2`, `SCHEMA.sql v1.6 (v7)`, `API_BLUEPRINT v1.1`

## 1. UX/UI Core Principles

1. **Office-First Governance:** High-density desktop layouts optimized for rapid data entry, keyboard shortcuts, and minimal modal hopping for Office Staff & Accountants.

2. **Mobile Operational Efficiency:** Touch-optimized, PWA-friendly responsive screens for Wardens, Kitchen Staff, and Delivery Runners.

3. **5-Color Standardized Visual Language:** Consistent status colors across Bed Map, Gate Passes, Attendance, Fees, and Deliveries:

   * 🟢 **Green:** Available / Active / Present / Cleared / On-Time

   * 🟡 **Yellow:** Reserved / Token / Pending / Out / Under Inspection

   * 🔴 **Red:** Occupied / Bounced / Overdue / Absent / Alert

   * 🔵 **Blue:** Notice Period / Maintenance Pending / In-Transit

   * ⚪ **Grey:** Closed / Blocked / Inactive / Cancelled

4. **Data Privacy Governance:** Built-in UI awareness for active Privacy Modes (`FULL`, `MASKED`, `APPROVAL`). PII (Student phone numbers, document numbers) and sensitive financial figures are masked by default (`****`) with visual badges indicating active privacy state.

5. **Role-Driven Layouts:** Dynamic drawer menus and action bars strictly rendered based on JWT claims and granular RBAC permissions.

## 2. Screen Inventory & Mapping

| Screen ID | Screen Name | Intended Primary Roles | Associated Module | Key APIs | 
| ----- | ----- | ----- | ----- | ----- | 
| **SCR-001** | Global Login & Tenant Resolver | All Users | Authentication & SaaS Scope | `/auth/login`, `/auth/refresh` | 
| **SCR-002** | Owner Master Executive Dashboard | Hostel Owner / Admin | Governance & Operations | `/dashboard/owner`, `/dashboard/reports` | 
| **SCR-003** | Admission Workflow & Bed Selector | Warden, Accountant, Owner | Admissions & Bed Map | `/admissions`, `/beds/live-map`, `/customers` | 
| **SCR-004** | Customer Master & Resident Profile | Warden, Owner | Resident CRM | `/customers`, `/documents`, `/guardians` | 
| **SCR-005** | Document Vault & ID Verification | Warden, Owner | Compliance & Vault | `/documents`, `/documents/verify` | 
| **SCR-006** | Live 5-Color Bed Map & Shifting | Warden, Owner | Property & Live Beds | `/beds/live-map`, `/beds/shift`, `/rooms` | 
| **SCR-007** | Attendance Console & Failover | Warden, Security | Attendance Engine | `/attendance`, `/attendance/bulk` | 
| **SCR-008** | Gate Pass & Leave Management | Warden, Parent, Security | Gate & Outing Engine | `/leave-passes`, `/leave-passes/return` | 
| **SCR-009** | Visitor Register & Security Log | Security, Warden | Visitor Operations | `/visitors`, `/visitors/checkout` | 
| **SCR-010** | Kitchen Headcount & Cut-off Console | Kitchen Incharge, Owner | Mess Operations | `/meal-eligibility`, `/meal-plans` | 
| **SCR-011** | Delivery Runner Mobile Dashboard | Delivery Runner | Tiffin Logistics | `/container-deliveries`, `/container-deliveries/return` | 
| **SCR-012** | Fee Installment & Payment Console | Accountant, Owner | Collections & Fees | `/fees/installments`, `/payments` | 
| **SCR-013** | Discount & Penalty Waiver Console | Owner | Governance & Waivers | `/fees/discount-requests`, `/fees/waive` | 
| **SCR-014** | PDC Cheque Management Chain | Accountant, Owner | Banking & PDC | `/pdc-cheques`, `/pdc-cheques/bounce` | 
| **SCR-015** | Security Deposit Settlement Console | Accountant, Owner | Deposit Liability | `/security-deposits/settle` | 
| **SCR-016** | CA Double-Entry Accounting Suite | Accountant, Owner | Financial Accounting | `/vouchers`, `/reports/trial-balance`, `/reports/profit-loss` | 
| **SCR-017** | Kitchen Inventory & Stock Ledger | Kitchen Incharge, Accountant | Ration & Inventory | `/items`, `/purchases`, `/stock` | 
| **SCR-018** | Versioned Notification Center | Owner, Warden | Communications | `/notifications`, `/notification-templates` | 
| **SCR-019** | Reports & Export Center | Owner, Accountant | Analytics & Export | `/reports/occupancy`, `/reports/export` | 
| **SCR-020** | Immutable Audit Trail Inspector | Owner, Super Admin | Security & Audit | `/audit-logs`, `/support-access-requests` | 
| **SCR-021** | System Settings & Tenant Controls | Owner, Super Admin | SaaS Configuration | `/tenants/settings`, `/users`, `/roles` | 
| **SCR-022** | Branch Transfer Console | Owner, Super Admin | Multi-Branch Operations | `/customers/transfer`, `/admissions/transfer` | 
| **SCR-023** | Maintenance & Incident Center | Warden, Owner, Accountant | Assets & Fines | `/incidents`, `/maintenance-tickets` | 
| **SCR-024** | Analytics Dashboard | Owner, Accountant | Materialized Views Analytics | `/analytics/occupancy`, `/analytics/revenue` | 

## 3. Screen Specifications & Layout Blueprints

### SCR-001: Global Login & Tenant Resolver

* **Purpose:** Multi-tenant entry point supporting direct username/password authentication, tenant isolation, and session setup.

* **Layout Structure:** Single-card desktop-centered view with high contrast inputs.

```
+-------------------------------------------------------------+
|               Maa Chhatralaya SaaS Platform                 |
+-------------------------------------------------------------+
| Tenant Code : [ TENANT001                                 ] |
| Username    : [ admin_owner                               ] |
| Password    : [ *****************                         ] |
|                                                             |
|               [           LOGIN TO DASHBOARD           ]    |
|                                                             |
| Forgot Password? | Support Request       v1.6 SaaS Ready    |
+-------------------------------------------------------------+
```

* **UI Controls & Validation:**

  * Auto-formats tenant code to uppercase.

  * Checks session state and retrieves JWT Access Token and Refresh Token.

  * Redirects dynamically to role-scoped home path based on `role_code` (`OWNER` -> SCR-002, `WARDEN` -> SCR-006, `KITCHEN` -> SCR-010, `RUNNER` -> SCR-011).

### SCR-002: Owner Master Executive Dashboard

* **Purpose:** High-level operational command center for Hostel Owners.

* **Layout Structure:** Responsive grid layout featuring KPI widgets, live meal status, fee collection summary, and real-time operational alerts.

* **Key Components:**

  1. **Top Privacy Mode Indicator Bar:** Displays current Privacy Mode (`MASKED` default badge with toggle option for `FULL` mode requiring access reason entry).

  2. **Bed Map Summary KPI Cards:** Total Beds, Occupied 🔴, Available 🟢, Reserved 🟡, Notice 🔵, Maintenance ⚪.

  3. **Financial Snapshot:** Collected Fees (Month), Pending Dues, Total Security Deposit Liability.

  4. **Daily Operations Panel:** Today's Attendance %, Active Leaves, Overdue Return Alerts, PDC Clearance Due Today.

  5. **Kitchen Summary Card:** Breakfast, Lunch, Snacks, Dinner headcount and tiffin dispatches.

### SCR-003: Admission Workflow & Bed Selector

* **Purpose:** Step-by-step office admission interface linking student records, documents, bed allocation, and initial fee vouchers.

* **Layout Structure:** Stepper Form (1. Personal Details -> 2. Guardian Details -> 3. Document Vault -> 4. Bed Selector -> 5. Fee Plan & PDC -> 6. Summary & Print Voucher).

* **Interactive Bed Selector Element:**

```
+-----------------------------------------------------------------------+
| Select Building: [ Main Wing v ] Floor: [ Floor 2 v ] Flat: [ 201 v ]|
|-----------------------------------------------------------------------|
| Room 201-A:  [ Bed 1: 🟢 Available ]  [ Bed 2: 🔴 Occupied (STU-012) ] |
| Room 201-B:  [ Bed 1: 🟡 Reserved  ]  [ Bed 2: 🔵 Notice (Vacating)  ] |
+-----------------------------------------------------------------------+
```

* **Governance Enforcement:**

  * Hard Gender Lock check: Throws visual error if student gender conflicts with building/floor gender restriction.

  * Bed Selection locks bed atomically via first-save wins policy.

### SCR-004: Customer Master & Resident Profile

* **Purpose:** Comprehensive 360-degree customer view for residents and mess-only members.

* **Layout Structure:** Header summary profile with tabbed detail navigation (Profile Info, Bed History, Attendance Logs, Fee Ledger, PDC Chain, Incidents & Fines, Audit History).

* **Privacy Controls:** Mobile numbers, emergency contact details, and bank account numbers are displayed in masked format (`****5678`) when `MASKED` privacy mode is active. Clicking unmask triggers SCR-020 audit logging.

### SCR-005: Document Vault & ID Verification

* **Purpose:** Compliance document management for identity proofs, medical records, and academic documents.

* **Features:**

  * Drag-and-drop secure file upload directly linked to Azure Blob Storage.

  * Document verification workflow with verification badges (Verified 🟢, Pending 🟡, Expired 🔴).

  * Masked reference code preview for national ID proofs.

### SCR-006: Live 5-Color Bed Map & Shifting Console

* **Purpose:** Visual interactive representation of all hostel properties and beds with one-click action capabilities.

* **Visual Grid Blueprint:**

```
+-----------------------------------------------------------------------+
|  BUILDING A - FLOOR 1 (BOYS ONLY)                                     |
|  +-------------------+  +-------------------+  +-------------------+  |
|  | Room 101          |  | Room 102          |  | Room 103          |  |
|  | [B1: 🟢 Vacant]   |  | [B1: 🔴 STU-004]  |  | [B1: 🔵 Notice]   |  |
|  | [B2: 🔴 STU-001]  |  | [B2: 🟡 Token ]   |  | [B2: ⚪ Maint ]   |  |
|  +-------------------+  +-------------------+  +-------------------+  |
+-----------------------------------------------------------------------+
```

* **Actions Available on Click:**

  * 🟢 **Vacant:** Click to launch SCR-003 Admission.

  * 🔴 **Occupied:** Click to open Resident Summary modal or initiate Room Shift workflow.

  * 🔵 **Notice:** Click to initiate Checkout Inspection.

  * ⚪ **Maintenance:** Click to view or close Maintenance Ticket.

### SCR-007: Attendance Console & Hardware Failover

* **Purpose:** Daily attendance recording, biometric log monitoring, and manual failover interface.

* **Features:**

  * Slot-wise tracking: Morning Exit, Evening Entry, Night Roll Call.

  * High-speed search and manual toggle buttons (`PRESENT`, `ABSENT`, `LEAVE`, `OUT_PASS`).

  * Instant overdue indicator for students missing night roll call without approved gate pass.

### SCR-008: Gate Pass & Leave Management

* **Purpose:** Management of short gate passes, emergency outings, and multi-day home leaves.

* **Layout Structure:** Split view—Left panel: Leave Application/Issuance Form; Right panel: Live Outing & Overdue Monitor Grid.

* **Status Colors:**

  * 🟡 **Out:** Currently out on valid pass.

  * 🟢 **Returned:** Checked in on time.

  * 🔴 **Overdue:** Expected return time elapsed without check-in.

  * 🔵 **Early Return:** Checked in before cut-off time.

### SCR-009: Visitor Register & Security Log

* **Purpose:** Main gate security log for tracking parents, vendors, and official visitors.

* **Features:**

  * Quick visitor check-in modal capturing Visitor Name, Relation, Linked Resident, Mobile Number, Vehicle Number, Purpose, and Photo.

  * Real-time Active Visitors counter with visual warning highlight for entries exceeding 2 hours.

### SCR-010: Kitchen Headcount & Cut-off Console

* **Purpose:** Kitchen operational console for managing meal preparation quantities, auto-exclusions, and extra plate approvals.

* **Layout Structure:**

```
+-----------------------------------------------------------------------+
| DATE: 2026-12-04 | MEAL SLOT: [ LUNCH v ] | CUT-OFF STATUS: [ OPEN 🟢]|
+-----------------------------------------------------------------------+
| Total Resident Base : 108                                            |
| On Leave (Auto-Excluded) : -12                                        |
| Net Eligible Count  : 96 Plates                                      |
| Extra Plates Approved : +4 Plates                                     |
| Final Cook Quantity  : 100 PLATES                                    |
+-----------------------------------------------------------------------+
| ROUTE BREAKDOWN:                                                      |
| - Hostel Dining Hall      : 70 Plates                                 |
| - School Bulk Containers  : 20 Plates (Route A)                       |
| - Individual Tiffin Delivery: 10 Tiffins                              |
+-----------------------------------------------------------------------+
```

### SCR-011: Delivery Runner Mobile Dashboard

* **Purpose:** Mobile-first PWA screen for delivery staff tracking tiffin and bulk container dispatches.

* **Features:**

  * Touch-optimized route cards: Destination Name, Container Count, Dispatch Time.

  * One-tap delivery confirmation (`MARK DELIVERED`).

  * Empty container return tracker: Carry-forward list of unreturned containers tagged with student name and room number.

### SCR-012: Fee Installment & Payment Console

* **Purpose:** Fee collection, installment generation, and payment receipt issuance.

* **Features:**

  * Comprehensive ledger summary: Total Package, Paid Amount, Waived Amount, Net Outstanding.

  * Multi-mode payment recording: Cash, UPI/Online, Bank Transfer, Cheque.

  * Auto-generation of CA-compliant Receipt Voucher (`RV`) upon posting.

### SCR-013: Discount & Penalty Waiver Console

* **Purpose:** Owner-only interface for reviewing discount requests and posting fine waivers.

* **Governance Rules:**

  * Mandatory reason field enforcement (minimum 5 characters).

  * Discount requests require Owner digital authorization.

  * Waivers automatically post Reversal Journal Vouchers (`JV`) to accounting ledgers.

### SCR-014: PDC Cheque Management Chain

* **Purpose:** Post-dated cheque registry tracking the entire life-cycle of student cheques.

* **Features:**

  * Cheque state tracking: `CREATED`, `PENDING_DEPOSIT`, `UNDER_CLEARANCE`, `CLEARED`, `BOUNCED`, `REPLACED`.

  * Bounced Cheque Workflow: Retains original cheque, posts bounce penalty fee, and links new replacement cheque via parent-child relationship.

### SCR-015: Security Deposit Settlement Console

* **Purpose:** Resident vacate financial clearance and deposit refund calculation.

* **Calculation Order Enforcement:**

```
  Total Security Deposit Collected (Liability Ledger)
  - Asset Damage Deductions
  - Unpaid Fine Deductions
  - Overdue Fee Dues
  ---------------------------------------------------
  = NET REFUNDABLE AMOUNT (or Net Amount Recoverable)
```

* **Actions:** Generates final settlement Payment Voucher (`PV`) or Journal Voucher (`JV`).

### SCR-016: CA Double-Entry Accounting Suite

* **Purpose:** Complete double-entry accounting suite for accountants and owners.

* **Sub-Modules & Views:**

  1. **Voucher Entry Panel:** Receipt Voucher (`RV`), Payment Voucher (`PV`), Journal Voucher (`JV`), Contra Voucher (`CV`). Strictly validates $\sum \text{Debit} = \sum \text{Credit}$.

  2. **Chart of Accounts & Ledgers:** Account heads and sub-ledger statements.

  3. **Financial Reports:** Trial Balance, Profit & Loss Statement, Balance Sheet, Day Book.

  4. **Period Closing Controls:** Interface for Day Close, Month Close, and Year Close locks.

### SCR-017: Kitchen Inventory & Stock Ledger

* **Purpose:** Inventory management for kitchen groceries, rations, and hostel consumables.

* **Features:**

  * Item master with category tags (`RATION`, `CLEANING`, `MAINTENANCE`), units of measure, and reorder levels.

  * Stock Inward (Purchase) and Stock Issue (Kitchen Consumption) logging.

  * Automatic low-stock warnings when current stock falls below reorder threshold.

### SCR-018: Versioned Notification Center

* **Purpose:** Communication management interface for multi-channel dispatches (SMS, WhatsApp, Email, In-App).

* **Features:**

  * Template manager with version control (`v1`, `v2`).

  * Live delivery status log: `PENDING`, `QUEUED`, `SENT`, `DELIVERED`, `FAILED`.

  * One-click retry trigger for failed dispatches.

### SCR-019: Reports & Export Center

* **Purpose:** Centralized reporting hub for operational analytics and data exports.

* **Key Reports:**

  * Bed Occupancy & Vacancy Breakdown.

  * Monthly Fee Collection & Outstanding Ledger.

  * Daily Meal Consumption & Tiffin Summary.

  * Audit Trail & Override Activity Report.

* **Export Options:** PDF, Excel (`.xlsx`), CSV (restricted by `Export` permission).

### SCR-020: Immutable Audit Trail Inspector

* **Purpose:** System-wide audit log inspector for security governance and compliance tracking.

* **Layout & Features:**

  * Search filters by Tenant, Actor, Module, Entity Type, Action Type, and Date Range.

  * Side-by-side JSON diff preview showing `Old Values` vs `New Values`.

  * Super Admin Support Access log tab (`support_access_requests`) visible exclusively under Super Admin session scope.

### SCR-021: System Settings & Tenant Controls

* **Purpose:** SaaS tenant administration, RBAC role definitions, and privacy settings configuration.

* **Features:**

  * Business Mode Switcher (`ONLY_HOSTEL`, `ONLY_MESS`, `COMBINED`).

  * Default Tenant Privacy Mode Selector (`FULL`, `MASKED`, `APPROVAL`).

  * User account management, floor-scope assignments, and auto-lock reset controls.

### SCR-022: Branch Transfer Console

* **Purpose:** Cross-branch resident transfer console ensuring complete preservation of student history, identity, and fee ledgers.

* **Workflow Structure:**

```
+-----------------------------------------------------------------------+
| Resident Search : [ STU-084 - Rahul Sharma                          ] |
| Current Location: Branch A (Main Hostel) - Room 204 (Bed 2)           |
+-----------------------------------------------------------------------+
| STEP 1: Ledger Clearance Check  -> Outstanding: ₹ 0.00 [ CLEAR 🟢 ]   |
| STEP 2: Destination Selection   -> Branch: [ Branch B (North Wing) v ]|
| STEP 3: Destination Bed Select  -> Room: 102 [ Bed 1: 🟢 Available ]  |
| STEP 4: Transfer Effective Date -> [ 2026-12-10                     ] |
| STEP 5: Reason & Authorization  -> [ Parent Relocation Request     ] |
|                                                                       |
|               [      EXECUTE CROSS-BRANCH TRANSFER      ]             |
+-----------------------------------------------------------------------+
```

* **Governance Rules:**

  * Outstanding fee dues must be settled or explicitly approved for ledger transfer by the Owner.

  * Auto-vacates current bed (initiates Blue status for handover inspection) and locks destination bed (Yellow -> Red on effective date).

  * Full transfer log generated in audit trail.

### SCR-023: Maintenance & Incident Center

* **Purpose:** Centralized asset maintenance ticketing, room inspections, and student incident fine lifecycle management.

* **Tabbed Architecture:**

  * **Tab A: Maintenance & Asset Tickets**

    * Log issues (AC repair, plumbing, bed damage, electrical).

    * Track ticket state (`OPEN`, `ASSIGNED`, `IN_PROGRESS`, `VERIFICATION`, `CLOSED`).

    * Sub-meter reading inputs and Room/Bed QR Code inspection logs.

  * **Tab B: Student Incidents & Fine Lifecycle**

    * Incident logging with photo attachments and warden narration.

    * Fine approval matrix: Logged -> Owner Review -> Fine Posted (JV) -> Settled or Waived.

    * Directly links damage deductions to Security Deposit Settlement (SCR-015).

### SCR-024: Analytics Dashboard (Materialized View Driven)

* **Purpose:** Dedicated high-performance analytics dashboard powered by PostgreSQL Materialized Views (`mv_dashboard_occupancy`, `mv_meal_counts`, `mv_outstanding_fees`, `mv_daily_revenue`). Keeps the primary Owner Executive Dashboard (SCR-002) lightweight and responsive.

* **Key Analytic Visualizations:**

  1. **Occupancy & Capacity Trends (`mv_dashboard_occupancy`):** Historic occupancy rate percentage, bed state distribution over time, and room tier utilization.

  2. **Meal Production & Wastage Metrics (`mv_meal_counts`):** Eligible vs. consumed meals, extra plates trends, and tiffin vs. dining hall ratio.

  3. **Outstanding Dues & Aging Analysis (`mv_outstanding_fees`):** Aging breakdown of pending fees (0-30 days, 31-60 days, 60+ days) per resident.

  4. **Daily & Monthly Revenue Streams (`mv_daily_revenue`):** Revenue charts by payment modes (Cash, UPI, Cheque), cashflow velocity, and voucher debit/credit balances.

* **Performance Rule:** Renders from materialized views; background non-blocking refresh executed via `REFRESH MATERIALIZED VIEW CONCURRENTLY`.

## 4. Global Navigation & Mobile Layout Rules

### 4.1 Desktop Navigation Structure

* **Fixed Left Sidebar Drawer:** Collapsible navigation organized into logical module groups (Dashboard, Analytics, Occupancy & Beds, Residents & Admissions, Gate Pass & Attendance, Kitchen & Logistics, Accounting & Fees, Inventory & Maintenance, System Audit).

* **Persistent Top Bar:**

  * Tenant Name & Code Display.

  * Global Search Bar (Instant lookup for Resident Name, Phone, Room Number, Voucher Number, Cheque Number).

  * Active Privacy Mode Status Badge.

  * User Profile & Role Switcher Dropdown.

### 4.2 Mobile Navigation Layout Rules

* **Delivery Runner View (SCR-011):** Fixed 3-tab bottom navigation (`Routes`, `Pending Returns`, `Profile`).

* **Warden Mobile View:** Responsive slide-out drawer with quick action buttons for `Mark Attendance`, `Issue Gate Pass`, `Visitor Check-In`, and `Log Maintenance/Incident`.

* **Parent Portal Mobile View:** 4-tab bottom navigation (`Attendance`, `Fees & Receipts`, `Leave Request`, `Notices`).

## 5. Screen Transition Architecture

```
graph TD
    SCR001[SCR-001: Global Login] -->|Auth Success: Owner| SCR002[SCR-002: Owner Dashboard]
    SCR001 -->|Auth Success: Warden| SCR006[SCR-006: Live Bed Map]
    SCR001 -->|Auth Success: Kitchen| SCR010[SCR-010: Kitchen Console]
    SCR001 -->|Auth Success: Runner| SCR011[SCR-011: Runner App]

    SCR002 --> SCR003[SCR-003: Admission Workflow]
    SCR002 --> SCR012[SCR-012: Fee Console]
    SCR002 --> SCR016[SCR-016: Accounting Suite]
    SCR002 --> SCR020[SCR-020: Audit Inspector]
    SCR002 --> SCR022[SCR-022: Branch Transfer]
    SCR002 --> SCR024[SCR-024: Analytics Dashboard]

    SCR006 -->|Select Vacant Bed| SCR003
    SCR006 -->|Select Occupied Bed| SCR004[SCR-004: Resident Profile]
    SCR006 -->|Select Notice/Maint| SCR023[SCR-023: Maintenance & Incidents]
    SCR004 --> SCR005[SCR-005: Document Vault]
    SCR004 -->|Initiate Transfer| SCR022

    SCR007[SCR-007: Attendance Console] --> SCR008[SCR-008: Gate Pass Console]
    SCR008 -->|Auto Exclude Meals| SCR010
    SCR010 -->|Dispatch Route| SCR011
```