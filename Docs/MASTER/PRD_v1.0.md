PRD — Maa Chhatralaya Management Software (SaaS-Ready)

Reorganized edition: one numbering scheme, grouped by Part. Content of the original PRD is preserved; duplicates are merged and conflicting items are listed in Part E (Open Items).

Contents

- Part A — Vision & Strategy: foundation, business modes, sessions, privacy governance
- Part B — Functional Modules (M1–M6): roles, property & beds, admission & fees, attendance & meals, checkout & staff, audit & incidents
- Part C — Platform & Technical Design: database hardening, state machines, ERD, API, schema, accounting rules
- Part D — Product Design & Delivery: business-mode matrix, permission matrix, screens, sprint plan, stack, DoD, roadmap
- Part E — Growth & Enterprise Roadmap (Appendix J), Appendix K (Master Enumerations), Appendix L (Data Dictionary), Appendix M (Event Catalog), Appendix N (Audit Event Matrix), Appendix O (Non-Functional Requirements) and Open Items

---

Part A — Vision & Strategy

A1. Operational Foundation

- Primary reference model: Maa Chhatralaya — about 100–108 students, 3 floors, 6 flats, 24 rooms; school timing 8:30 AM–4:30 PM; 4-time meal schedule plus lunch / tiffin / container bulk delivery.
- Office-first governance: strict owner governance, role-based access control (RBAC) and automated audit workflows to remove manual tracking errors.

A2. Commercial Rollout & Business Modes

- Strategy: office-first SaaS built and tested at Maa Chhatralaya, then sold as subscription plans (Basic, Pro, Enterprise) to commercial hostels, PGs and schools.
- Selectable business modes:

| Mode | Scope |
| Only Hostel | Room/bed management only; mess, kitchen and tiffin features hidden |
| Only Mess / Tiffin Center | Meal/tiffin subscriptions, kitchen inventory, delivery routes only; room/bed features hidden |
| Combined | Hostel + external mess under one dashboard, kitchen, accounting/P&L and staff login; seamless shift between Mess-Only customer and Hostel Resident, keeping customer ID and ledger history |

- Mode switch rule: switching mode never deletes data; it only shows/hides modules while all ledgers and audit logs stay intact.

A3. Academic vs Financial Session Engine

Clear separation and lifecycle across Current Session, Previous Session, Session Lock, Session Archive and Cross-Session Reporting, so multi-year student history, fee ledgers, annual promotions and year-end closing stay clean and auditable.

A4. Data Privacy & Super Admin Support Governance

Tenant-level default privacy configuration with controlled cross-tenant support inspection:

| Mode | Behaviour |
| MASKED (default) | Masks sensitive PII (mobile numbers, document references) and sensitive summaries during routine checks |
| FULL | Complete diagnostic visibility only when a mandatory reason is recorded |
| APPROVAL | Explicit owner/authorized approval required before viewing sensitive tenant, student or financial records |

Support access audit isolation: every FULL or APPROVAL request logs request_id, tenant_id, privacy_mode, requested_by, approved_by, reason, approved_at in support_access_requests under PLATFORM_SUPER_ADMIN scope — strictly isolated from tenant/owner audit logs and invisible to tenant users.

---

Part B — Functional Modules

M1. User Roles, Permissions & Override Governance

M1.1 Roles

| Role | Responsibilities |
| Super Admin | Manage SaaS tenants, subscription plans/validity, platform diagnostics; governed cross-tenant support access (FULL/MASKED/APPROVAL), every access logged with Actor, Timestamp, Reason in the Platform Audit Log |
| Hostel Owner / Admin | Multi-branch switching and combined/separate view, accounting/academic year setup, fee/discount approvals, staff creation and custom role permissions, day/month/year lock control, full P&L visibility |
| Warden / Manager & Staff | Daily operations, attendance, gate pass, visitor log, admission entry, room/bed allocation, maintenance tickets; no P&L/bank access; hard-delete rights restricted |
| Mess / Kitchen Incharge | Meal count by slot (Breakfast / Lunch / Evening Snacks / Dinner) and by meal plan type (e.g. Full Day Meal) and lunch location (Hostel dining / School bulk container / Individual tiffin); ration/grocery stock and vendor linkage |
| Delivery Staff (Runner) | Route-wise tiffin/container delivery and empty container return tracking |
| Parent / Student Portal | Parent-primary portal: attendance alerts, lunch delivery updates, fee receipts/PDC status, mess menu, leave/outing requests (student view read-only; leave requests need parent authorization) |

M1.2 Override Matrix

| Action | Primary Authority | Delegated | Audit & Governance Rule |
| Discount approval | Owner only | None | Predefined reason mandatory; append-only audit |
| Penalty / fine waiver | Owner only | None | Waiver note mandatory; reversal voucher posted |
| Deposit settlement & refund | Owner | Accountant | Deduction order: Deposit − Damage − Fine − Fees |
| PDC bounce & replacement | Accountant / Owner | Owner limits | Parent-child cheque chain preserved |
| Room shifting & handover | Warden / Owner | Assistant Warden (floor scope) | Inspection must pass before bed turns Green |
| Room capacity override | Owner | None | Hard validation by default; override audited |
| Day / Month / Year lock reopen | Owner only | None | Mandatory audit; blocks backdated edits |
| Staff temporary handover | Owner only | None | Auto-reverts on staff return |
| Staff exit auto-block | System / Owner | None | Immediate session invalidation; Owner-only unlock |
| Financial reports & export | Owner only | Explicitly permitted staff | Restricted P&L and Excel/PDF export |

M1.3 Accounting, Locking & Receipts

- Unified ledger: CA-ready accounting (account_heads, ledgers, vouchers, voucher_entries), income/expense tracking, P&L.
- Data locking: Day Lock, Month Lock, Year Lock; reopening is Owner-only with mandatory audit.
- Receipts: never hard-deleted; statuses Active, Cancelled, Reversed with mandatory reason and linked reversal entries for wrong or duplicate receipts.
- Vendor master: vendor details, contact, GST, opening balance and ledger links for kitchen/ration and maintenance vendors.

M2. Dynamic Property Hierarchy & Live Bed Management

M2.1 Hierarchy & Isolation

- Locked hierarchy: Tenant → Hostel → Branch → Building/Wing (optional) → Floor (optional) → Flat/Unit (optional) → Room → Bed (Amendment 8). A Hostel is the parent organisational unit within a Tenant and a Branch is an operational location of one Hostel. Branch is mandatory, never optional (Branch Transfer, branch-wise voucher numbering, multi-branch view and branch reporting depend on it). Reporting scope: Tenant level (all branches) or Branch level (single branch).
- Flat mode toggle (ON/OFF): ON for Maa Chhatralaya (3 floors, 6 flats, 24 rooms); OFF where floors map directly to rooms or beds.
- Isolation: all records strictly within their tenant; floor-scoped staff (e.g. Assistant Warden) see only assigned floors.

M2.2 Setup, Capacity & Roommate Rules

- Bulk generator for floors, rooms and beds.
- Tagging: package or room/seater-wise rent; AC / Non-AC; Single Bed or Bunk Bed (Upper/Lower).
- Strict gender lock (Boys / Girls) at Building/Wing, Floor or Room level — remains locked at all times (occupied or vacant); plus phase-wise floor lock and batch-based roommate matching.
- Hard capacity validation: no allocation beyond capacity unless Owner overrides with audit.

M2.3 Live 5-Color Bed Map

| Color | State | Meaning |
| 🟢 Green | Available | Vacant, ready after handover/inspection verification |
| 🟡 Yellow | Reserved / Future joining / Token | Token booking or confirmed admission with future joining date; stays Yellow until actual check-in |
| 🔴 Red | Occupied | Actual check-in; click shows photo, name, class/batch, fee status, attendance |
| 🔵 Blue | Notice / Inspection pending | Vacate notice, or vacated bed awaiting Warden/Owner inspection; cannot turn Green without clean handover |
| ⚪ Grey | Maintenance / Closed | Repairs (AC, bed, paint) or closed floors/rooms |

Concurrent booking lock (first-save wins): if two operators book the same bed, the first save commits and the second is notified.

M2.4 Transfers, Assets & Maintenance

- Room/bed shifting history with effective dates and pro-rata fee adjustments.
- Asset & inventory tagging with default fine rules (Owner waiver required).
- Maintenance tickets, optional sub-meter readings, room/bed QR codes.

M3. Admission, Student Profile & Custom Fees / PDC Engine

M3.1 Admission Workflow

- Office-controlled workflow: admission form → bed mapping (M2) → fee setup.
- Tenant unique student ID: auto-generated, never reused, UNIQUE (tenant_id, customer_code); independent series per tenant.
- Token (Yellow) vs check-in (Red): token keeps the bed Yellow with a due/follow-up date. On token expiry, parents are reminded and the Owner chooses Confirm Admission, Extend Date, or Cancel & Release Bed (token refund/forfeiture ledger entry).
- Profile & document vault: student details, parent/emergency contacts, blood group, health notes, identity/academic documents (photo, ID proof, school/college ID, medical records) with uploader, upload date, expiry date and version history.
- Mid-session admission: pro-rata or custom fee from tenure start date.

M3.2 Fees, Deposit & PDC

- Fee models: annual package + 3 installments/PDC schedule (Maa Chhatralaya); monthly rent and custom installments for SaaS hostels.
- Refundable security deposit: collected with the 1st installment, tracked as a Balance Sheet liability (not income); checkout deducts damage, fines and fee dues before refund.
- PDC parent-child chain: statuses PendingDeposit, UnderClearance, Cleared, Bounced, ReplacementCheque. On bounce, the original is retained, a bounce penalty is posted and a replacement cheque is linked.

M3.3 Discounts & Waivers

- Staff request discounts using predefined reasons (Siblings, One-Time Payment, Other); Owner approval mandatory.
- Only the Owner can reduce or waive penalties; actor, timestamp and reason go to the tenant audit log.

M4. Attendance, Gate Pass, Mess Plan, Notifications & Visitors

M4.1 Attendance

- Biometric, RFID, QR or barcode scan for morning departure, evening return, night roll-call.
- Manual entry by Wardens during network/hardware outages.
- Configurable parent alerts for Out, In and Late returns.

M4.2 Gate Pass, Leave & Kitchen Cut-off

- Dashboard: students as Out, On Leave, Returned, Overdue; immediate parent alert on leave entry (out-time, expected return, authorization note).
- Meal slots: Breakfast, Lunch, Evening Snacks, Dinner; changes apply to future dates only.
- Auto deduction: outing/leave removes upcoming meals during absence.
- Actual return rule: marking Actual Return reactivates future meals. Return before kitchen cut-off → count auto-adjusts. Return after cut-off → logged as Early/Late Return; reactivation needs Warden/Kitchen Incharge extra-plate approval.
- Emergency gate pass for medical/urgent cases.

M4.3 Lunch Delivery & Containers

- Headcount split: Hostel Dining / School Bulk Container / Individual Tiffin.
- Runner mobile view: one-touch delivery confirmation.
- Container carry-forward: pending empty containers tagged with Student Name, Room Number and Location.

M4.4 Notifications & Visitors

- Central notification engine: templates over SMS, WhatsApp, App, Email for Fee Due, Leave Alert, Late Return, PDC Bounce, etc.
- Visitor management: name, mobile, purpose, linked student, entry and exit time.

M5. Checkout, Staff Accounts, Bulk Operations & Search

M5.1 Vacate Handover & Settlement

- Bed moves Blue → Green/Grey only after handover inspection approval by Warden or Owner.
- Deposit liability is adjusted against damage fines and pending dues with Owner/Accountant authorization.

M5.2 Staff Accounts & Auto-Lock

- Categories: Office, Kitchen, Temporary, Housekeeping, Security — linked to payroll, advances and deductions.
- Non-login staff (cooks, cleaners): Wardens mark attendance; absence raises an Owner Absence Alert (no auto-lock) so duty can be delegated.
- Login-enabled staff: N consecutive days of unexcused absence auto-locks login; Owner unlock only.
- Exit auto-block: marking Exited immediately invalidates sessions; history and audit logs preserved.

M5.3 Kitchen / Ration Accounting & Bulk Operations

- Ration consumption and vendor settlements link directly to Accounts and P&L.
- Bulk actions for 100+ records: Room Transfer, Fee Generation, Messaging, Leave Approval, Student Import.

M5.4 Branch Transfer, KPIs & Search

- Branch transfer keeps full history and ledger continuity.
- Dashboard KPIs: Occupied Beds, Vacant Beds, Notice Beds, Mess Count, Fee Collection, Outstanding Dues, Today's Leave, Late Returns.
- Global search: Student Name, Mobile, Parent, Room, Receipt, PDC, Student ID.

M6. Audit Trail, Governance, Incidents & Maintenance

- No hard delete: cancellations/reversals are logged as Void, Cancelled or Reversed with mandatory reason.
- Append-only audit: Actor ID, Timestamp, Action Summary, Old Value, New Value, Reason Note for all overrides, waivers, locks and state transitions.
- Temporary staff handover: Owner delegates duty scope during leave; privileges auto-revert on actual return.
- Incidents & fines: Wardens log incident with photo evidence, narration and fine flag. Lifecycle: Logged → Owner Review → Fine Posted to Ledger → Settled (payment/deposit adjustment) or Waived (Owner only).
- Financial reports & export: ledgers, P&L and Excel/PDF export restricted to Owner or explicitly permitted roles.

Audit retention policy: pending product decision. Retention duration is configurable per tenant or platform policy.

---

Part C — Platform & Technical Design

C1. Database Hardening & Analytics Layer (v1.6 / v1.7-ready)

Tenant-scoped uniqueness

| Table | Constraint |
| customers | UNIQUE (tenant_id, customer_code) |
| users | UNIQUE (tenant_id, username) |
| system_roles | UNIQUE (tenant_id, role_code), index idx_system_roles_tenant; platform roles use tenant_id IS NULL |
| vouchers | UNIQUE (tenant_id, branch_id, voucher_number) |

- Foreign key: beds.current_occupant_id → customers(customer_id) ON DELETE SET NULL.
- Row-Level Security: enabled and FORCEd on all tenant-scoped tables; rls_tenants_self_isolation on tenants; rls_support_access_requests_platform_only keeps Super Admin support requests out of tenant audit views.
- ENUMs: admission_status_enum, customer_type_enum, stock_txn_type_enum, attendance_status_enum, installment_status_enum, notification_delivery_status_enum, privacy_mode_enum, support_access_status_enum.
- Performance indexes: attendance_logs (tenant_id, attendance_date), audit_logs (tenant_id, created_at), notifications (tenant_id, delivery_status), system_roles (tenant_id).
- Materialized views: mv_dashboard_occupancy, mv_meal_counts, mv_outstanding_fees, mv_daily_revenue, each with a unique index (idx_mv_dashboard_occupancy_tenant, idx_mv_meal_counts_tenant_date_slot, idx_mv_outstanding_fees_tenant_customer, idx_mv_daily_revenue_tenant_date) so REFRESH MATERIALIZED VIEW CONCURRENTLY never blocks reads.
- RLS note: PostgreSQL does not apply RLS to materialized views, so every reporting query must enforce tenant_id scoping in the application.

C2. Master State Machines

Central rules: (1) no hard deletion — status moves to Void, Cancelled or Reversed; (2) every transition writes an append-only entry with Actor, Timestamp, Reason, Old State, New State.

| # | Lifecycle | Flow |
| 1 | Bed | Available(Green) → Reserved(Yellow, token/future joining) → Occupied(Red, check-in) → NoticePeriod(Blue) → InspectionPending(Blue) → Available (clean handover) or Maintenance(Grey, damage) → Available (repair done). Reserved → Available on Cancel & Release |
| 2 | Admission | Enquiry → ApplicationCreated → Reserved (token) → AdmissionConfirmed → ActiveResident → OnLeave ⇄ ActiveResident → ExitProcess → CheckedOut → Archived |
| 3 | Leave / Gate pass | Active → Out → EarlyReturn / Returned / Overdue; EarlyReturn, Returned and Overdue (after verified late return) → Active. Approval is a separate layer: Requested → Approved, Rejected or Cancelled; the lifecycle above starts only when the request is Approved (Amendment 1) |
| 4 | Meal eligibility | Eligible → AutoExcluded (leave active) → Missed (cut-off passed) or Reactivated (early return / manual approval) → Consumed; Eligible → Consumed; Consumed/Missed → Closed; Missed → Reactivated when an extra plate is approved for a student who returned after the cut-off (Amendment 4) |
| 5 | Fee installment | Generated → Open → PartiallyPaid → Paid; Open → Overdue → Paid; Open → Adjusted (owner waiver) → Paid; Open → Void (audited cancel) |
| 6 | PDC | Created → PendingDeposit → UnderClearance → Cleared or Bounced → ReplacementCheque → UnderClearance |
| 7 | Deposit | NotCollected → Collected → UnderSettlement → DamageAdjusted / FeeAdjusted → RefundCalculated → Refunded or Closed (fully consumed) |
| 8 | Staff | Created → Active → OnLeave → TemporaryHandover → Active; Active → AutoLocked → Active (Owner unlock only); Active → Exited |
| 9 | Maintenance ticket | Open → Assigned → InProgress → Verification → Closed, or Reopened → InProgress |
| 10 | Incident & fine | IncidentReported → UnderReview → NoFine or FinePosted; FinePosted → Waived or Settled; all → Closed |

C3. Accounting & Voucher Rules

- Golden rule: no voucher = no accounting entry.
- Voucher types: Receipt (RV: fees, deposit, fines, PDC clearance), Payment (PV: vendors, salary, refunds, expenses), Journal (JV: penalty, adjustment, deposit deduction, waiver, transfer), Contra (CV: cash ⇄ bank). Example numbering RV00001.
- Deposit settlement: Security Deposit − Damage − Fine − Outstanding Fee − Other Approved Charges = Refund.
- Receipt statuses: Draft, Posted, Cancelled, Reversed; never deleted, cancellation needs a reason, reversal creates a linked voucher.
- Period closing: Day Close locks cash, receipts, expenses; Month Close locks ledgers, stock, entries; Year Close locks the financial year, audit adjustments and generates opening balances. Reopen: Owner only, reason + audit.
- Opening balance import: cash, bank, student outstanding, deposits, vendor payables/receivables; logs imported by, date, source file, remarks.
- PDC accounting: received = register entry only (no income); cleared = receipt voucher + ledger update; bounced = bounce charge posted and installment returns to overdue; replacement linked to parent cheque.
- Room shift / mess plan change: effective date Immediate, Next Billing Cycle or Custom; increase posts a debit, decrease posts a credit adjustment.
- Backup & restore: backup manual, scheduled or before major import; restore Owner-only with reason, audit and logged restore point.

C4. Entity Relationship Blueprint

| Group | Entities |
| Tenant & property | TENANTS (TenantID, TenantName, BusinessMode, PlanType, Status, CreatedAt); HOSTELS (HostelID PK, TenantID FK, HostelCode, HostelName, Address, IsActive, CreatedAt); BRANCHES (BranchID PK, TenantID FK, HostelID FK, BranchCode, BranchName, Address, City, State, ContactNumber, IsActive, CreatedAt); BUILDINGS (+BranchID FK, GenderLock); FLOORS (+GenderLock); FLATS (optional); ROOMS (FloorID FK, FlatID FK NULLABLE, Capacity, ACStatus); BEDS (BedCode, BedType, BedState Green/Yellow/Red/Blue/Grey) |
| Customer & student | CUSTOMERS (CustomerCode, CustomerType Resident/MessOnly, Gender, Mobile, Status); ADMISSIONS (CustomerID, BedID, AcademicSessionID, JoiningDate, ExitDate, Status); GUARDIANS (Relation, Mobile, IsPrimary); DOCUMENT_VAULT (DocType, FilePath, UploadedBy, UploadedAt) |
| Attendance & mess | ATTENDANCE_LOGS (Type IN/OUT/ROLLCALL, Source Biometric/QR/Manual); LEAVE_REQUESTS (OutTime, ExpectedReturn, ActualReturn, Status); MEAL_ELIGIBILITY (MealDate, MealSlot, Status); CONTAINER_DELIVERIES (RunnerID, Location, Status) |
| Fees & accounting | FEE_INSTALLMENTS; SECURITY_DEPOSITS; PDC_REGISTER (ParentPDCID, ChequeNo, Amount, Status); VOUCHERS (RV/PV/JV/CV); VOUCHER_ENTRIES (LedgerID, Debit, Credit) |
| Governance | INCIDENTS (Narration, FineAmount, Status); AUDIT_LOGS (EntityType, EntityID, OldValue, NewValue, Action, ActorID, Reason, Timestamp); SUPPORT_ACCESS_REQUESTS (platform-isolated) |
| Academic session | ACADEMIC_SESSIONS (AcademicSessionID PK, TenantID FK, SessionCode, SessionName, StartDate, EndDate, Status); referenced by ADMISSIONS.AcademicSessionID |
| Operations & maintenance | VISITORS (VisitorID PK, BranchID FK, CustomerID FK nullable, VisitorName, Mobile, Purpose, EntryTime, ExitTime); MAINTENANCE_TICKETS (TicketID PK, BranchID FK, RoomID FK nullable, BedID FK nullable, Priority, AssignedTo, Status) |
| Accounting structure | ACCOUNT_HEADS (AccountHeadID PK, TenantID FK, HeadName, HeadType); LEDGERS (LedgerID PK, TenantID FK, AccountHeadID FK, LedgerName, CustomerID FK nullable, VendorID FK nullable); referenced by VOUCHER_ENTRIES.LedgerID |
| Workflow & communication | APPROVAL_REQUESTS (ApprovalID PK, TenantID FK, RequestType, EntityType, EntityID, RequestedBy, ApprovedBy, Status, Reason, DecisionTime); TASKS (TaskID PK, TenantID FK, AssignedTo, CustomerID FK nullable, Title, DueDate, Status); NOTIFICATIONS (NotificationID PK, TenantID FK, Channel, TemplateCode, RecipientID, DeliveryStatus, SentAt) |
| SaaS | SUBSCRIPTION_PLANS (PlanID PK, PlanName, Limits); TENANT_SUBSCRIPTIONS (SubscriptionID PK, TenantID FK, PlanID FK, StartDate, ExpiryDate, Status); USAGE_METRICS (MetricID PK, TenantID FK, MetricType, MetricValue, RecordedAt) |

C5. API Contract

- Auth: JWT (access + refresh token). Every request carries tenant context { tenantId, userId, role }.
- Response format: { success, message, data }.
- Mandatory audit triggers: Create, Update, Delete (logical), Approve, Override, Refund, Waiver, Transfer.

| Module | Endpoints |
| Auth | POST /api/auth/login, /logout, /refresh |
| Customer & admission | POST /api/customer, GET /api/customer/{id}, POST /api/customer/convert, POST /api/admission/confirm, POST /api/admission/checkin |
| Property & beds | GET /api/bed/live-map, POST /api/bed/allocate, POST /api/bed/shift |
| Attendance & gate pass | POST /api/attendance, POST /api/leave, POST /api/leave/return, GET /api/leave/overdue |
| Kitchen & delivery | GET /api/kitchen/dashboard, POST /api/kitchen/extra-plate, GET /api/delivery/routes, POST /api/delivery/confirm, POST /api/delivery/container-return |
| Fees, PDC, accounting | POST /api/fees/generate, POST /api/fees/discount-approve, POST /api/pdc/bounce, POST /api/pdc/replacement, POST /api/voucher, GET /api/reports/profit-loss |
| Transfer, maintenance, analytics | POST /api/customers/transfer, POST /api/maintenance-tickets, POST /api/incidents, GET /api/analytics/occupancy, GET /api/analytics/revenue |
| System & audit | GET /api/audit, POST /api/system/backup, POST /api/system/restore |

C6. Physical Schema Standards

- Every table: id BIGINT PK, tenant_id BIGINT NOT NULL; audit columns created_at/by, updated_at/by, is_active DEFAULT TRUE, row_version DEFAULT 1; soft delete deleted_at, deleted_by.
- customers: code, type, full_name, gender, mobile, current_status — UNIQUE(tenant_id, customer_code).
- beds: room_id FK, bed_code, bed_state — UNIQUE(room_id, bed_code).
- vouchers: branch_id, voucher_number, voucher_type — UNIQUE(tenant_id, branch_id, voucher_number).
- voucher_entries: ledger_id, debit_amount, credit_amount (DECIMAL(18,2)) — SUM(debit) = SUM(credit) per voucher.
- pdc_register: parent_pdc_id (nullable), customer_id, cheque_no, amount, status.
- audit_logs: entity_type, entity_id, action_type, old_value JSON, new_value JSON, actor_id, reason, action_time.

Naming standard: plural table names (Customers, Users, Beds, Vouchers, AuditLogs), applied identically in the schema, ERD and API. Enumeration values follow Appendix K.

---

Part D — Product Design & Delivery

D1. Business Mode Visibility Matrix

| Module | Only Hostel | Only Mess/Tiffin | Combined |
| Building / Floor / Flat / Room / Bed management, Bed color map, Roommate rules, Room maintenance | ✅ | ❌ | ✅ |
| Student admission, Meal plan | ✅ | ✅ | ✅ |
| Resident profile, Attendance, Gate pass, Leave | ✅ | ❌ | ✅ |
| External mess customer | ❌ | ✅ | ✅ |
| Kitchen dashboard, Ration stock, Vendor management, Tiffin routing, Container tracking, Delivery runner app | ❌ | ✅ | ✅ |
| Deposit management, Visitor management | ✅ | Optional | ✅ |
| PDC, Accounting, P&L, Staff management | ✅ | ✅ | ✅ |

Customer entity rule: canonical entity Customer (database table CUSTOMERS; UI labels such as Student Admission, Student Profile and Student Attendance are allowed, but backend and database always say Customer); base record = Person / Customer Master with types Resident Student, Mess Customer, Former Resident, Former Customer, Multi-Service Customer.

D2. Role Permission Matrix

Permission levels: View, Create, Edit, Approve, Cancel, Delete (never physical), Export, Override.

| Role | Can | Cannot |
| Super Admin | Tenant management, plans, diagnostics, activate/suspend tenants, governed support access | Modify tenant accounting or student ledger, approve discount or refund |
| Owner | Everything: operations, accounting, P&L, staff, audit, configuration; exclusive discount approval, penalty waiver, capacity override, period reopen, owner-level export, permission override | — |
| Accountant | Fee and receipt entry, deposit settlement, PDC tracking, vendor payment, accounting reports, vouchers | Owner settings, waive fees, delete accounting records, edit audit logs, change permissions |
| Warden | Attendance, leave, gate pass, room allocation/shift, inspection, visitor log | Accounting, P&L, bank, discount approval |
| Assistant Warden | Floor-scoped attendance, leave, inspection, student view | Other floors, accounting, fee actions |
| Kitchen Incharge | Meal counts, production, ration consumption, vendor consumption, extra meal approval | Student fee, P&L, discounts, deposits |
| Runner | Delivery mark, container collection, delivery exceptions | Accounting, kitchen stock, student records |
| Parent Portal | View attendance/fee/meal plan/delivery, download receipts, submit leave request | Edit profile or ledger, delete, approve |
| Student Portal | View own data, attendance, meal plan, notices | Financial changes, leave approval, profile changes |

D3. Screens & Navigation

Design principles: office-first workflow; minimum clicks (one-click attendance, fast gate-pass check, direct bed selection); mobile + desktop responsive; role-based navigation; one color system (Green/Yellow/Red/Blue/Grey) across bed map, gate pass, fees, deliveries; KPI cards link to action lists.

| Screen | Key content |
| Login | Tenant Code, Username, Password → token + tenant check → role dashboard |
| Owner Dashboard | KPIs: Occupied, Vacant, Reserved, Notice beds, Fee Collection, Outstanding Dues, Deposit Liability, Mess Count, Late Returns, PDC Pending; today's meal headcount |
| Admission | Personal info → guardian → document vault → service & meal mapping → bed selector → installments & PDC → save + receipt voucher |
| Live Bed Management | 5-color map; Green opens admission, Yellow confirm/extend/cancel, Red student card, Blue pass handover/report damage, Grey re-open; occupied popup shows photo, name, room/bed, class, fee, gate-pass, meal plan, shift history |
| Attendance | Present/Absent/Out/Overdue summary; photo grid with IN, OUT, RETURN |
| Leave / Gate Pass | Name, room, departure, expected and actual return, approval; Green returned, Yellow out, Red overdue |
| Kitchen | Headcount cards after leave exclusion; routing split; extra-plate approval modal |
| Runner App | Route list with container counts and Delivered button; pending returns by student, location, days overdue |
| Fees | Collected, Pending, Overdue, PDC queue; installment grid with status badges |
| Accounting | Cash, Bank, Receivables, Payables, Deposit Liability; Trial Balance, General Ledger, P&L, Day Book, Cash/Bank Book |
| Inventory | Ration stock vs re-order level; low-stock, vendor-payment and purchase alerts |
| Visitors | Entry modal, one-click checkout, overdue-visitor alert |
| Staff | Directory with login status (Active/Locked/Exited); attendance, advance ledger, floor scope, permission matrix |
| Audit | Filters by module, actor, action, date; trail table with old/new value and reason |
| Parent / Student Portal | Parent: photo, IN/OUT, meal plan, installment, history, receipts, leave request, notices. Student: read-only attendance, menu, room, notices |
| Global Search | Persistent top-bar search across name, mobile, room, receipt, PDC cheque no, student ID |
| Branch Transfer Console (SCR-022) | Verify ledger clearance → choose branch and vacant bed → effective date + reason → audited transfer |
| Maintenance & Incident Center (SCR-023) | Tickets, sub-meter/QR inspections, incident fine lifecycle |
| Analytics Dashboard (SCR-024) | Materialized-view powered analytics, keeps Owner Dashboard light |

Role navigation: Login → Role Resolver → Super Admin (platform), Owner (bed map, admissions, fee/PDC, accounting, audit/settings, SCR-022, SCR-024), Warden (bed view, attendance, gate pass, visitors, SCR-023), Kitchen (headcount, extra plate, stock), Runner (route delivery, container return), Parent portal.

Mobile layouts: Runner 3 tabs (Routes, Pending Returns, Notifications); Parent 4 tabs (Attendance, Fee Receipts, Leave Request, Notice Board); Warden drawer (Live Bed Map, Attendance, Gate Pass, Visitors, Maintenance & Incidents).

D4. Development Plan

Golden rule: Foundation → Core Transactions → Reports & Dashboards. No UI or P&L before tables, RBAC and transaction engines are stable.

| Sprint | Focus | Key deliverables |
| 1 | Foundation: login, multi-tenant, RBAC, audit, sessions, business and privacy modes | Login, role access, tenant isolation, basic audit |
| 2 | Property engine | Live bed map, capacity validation, gender lock, bulk creation |
| 3 | Customer & admission | Admission form, profile, unique student ID, bed allocation |
| 4 | Attendance & leave | Attendance and leave dashboards, overdue alerts |
| 5 | Meal & kitchen | Headcount cards, extra-plate approvals |
| 6 | Runner & delivery | Runner screen, delivery confirmation, container returns |
| 7 | Fees & deposit | Fee dashboard, dues report, deposit ledger |
| 8 | PDC & accounting | Vouchers, PDC queue, CA-ready ledgers |
| 9 | Inventory, vendor, maintenance, incidents | Stock ledger, vendor payables, SCR-023 |
| 10 | Analytics & reporting | SCR-024, P&L, trial balance, dues, occupancy |
| 11 | Notifications & parent portal | Multi-channel notifications, leave requests, receipt download |
| 12 | SaaS expansion & transfers | Plans, tenant billing, SCR-022 |

Dependencies: each sprint follows the previous; Sprint 7 depends on Sprint 3.

Pilot MVP (Maa Chhatralaya): Sprints 1, 2, 3, 4, 5 and 7 — admission, 5-color bed map, attendance & gate pass, leave-based meal planning, fee/installment tracking, deposit liability.

Tech stack: React/Next.js + TypeScript + Tailwind; ASP.NET Core or NestJS backend; PostgreSQL; Redis; Azure Blob or AWS S3; WhatsApp Business API, SMS gateway, SendGrid/SMTP.

Definition of Done: UI responsive (desktop + mobile); REST APIs contract-verified; schema and indexes deployed; RBAC enforced; audit triggers active; UAT passed; zero critical/high bugs.

Maturity roadmap: Phase 1 internal pilot → Phase 2 single-hostel SaaS (Basic) → Phase 3 multi-branch (Pro) → Phase 4 Hostel + Mess/Tiffin (Combined) → Phase 5 enterprise educational housing platform.

Subscription billing: Phase 1 is manual — Super Admin activates the plan, sets expiry and generates the invoice. Phase 2 adds automated billing through an online payment gateway (renewals, GST, failed payments).

---

Part E — Growth & Enterprise Roadmap (original Appendix J)

Purpose: take the product beyond hostel ERP into a full SaaS business platform — more admissions, better retention, business intelligence, stronger compliance, enterprise readiness.

E1. Admission CRM & Growth Engine

- Lifecycle: Lead → Follow-up → Visit Scheduled → Counselling Completed → Token Received → Admission Confirmed → Resident.
- Lead master: lead number, source, student and parent name, mobile, city, school/college, interested course, budget range, preferred joining date. Sources: Walk-In, Referral, Existing Parent, Social Media, Website, Agent, School Reference, Advertisement.
- Follow-up: multiple calls, meetings, visits and notes per lead. Status: New → Contacted → Interested → Visit Scheduled → Converted, or New → Contacted → Not Interested → Lost.
- Funnel metrics: Total Leads, Active Leads, Conversion Rate, Lost Leads, Admissions This Month, Revenue Pipeline.

E2. Communication & Relationship Management

- Unified timeline for every Lead, Student, Parent and Alumni: calls, SMS, WhatsApp, email, office meetings, manual notes. Each record: date, type, initiated by, recipient, summary, follow-up date.
- Parent relationship dashboard: last contact, fee discussions, counselling notes, complaints, leave history, visit history.

E3. Occupancy Optimization

- Waiting list: Enquiry → Waiting List → Vacancy Created → Auto Notification → Admission Offer. Ranking: token paid, application date, preferred room type, preferred floor, gender matching.
- Forecast: vacancies for next 30/60/90 days from vacate notices, session end dates, historic exit patterns, renewal data.

E4. Business Intelligence

| Group | KPIs |
| Financial | Revenue, Collection Rate, Outstanding Dues, Revenue per Student, Revenue per Bed |
| Operational | Occupancy %, Available Beds, Reserved Beds, Average Stay, Retention Rate |
| Admission | Lead Conversion %, Lead Source Performance, Cost per Admission, Monthly Trends |
| Risk | Overdue Fees, Complaint Backlog, Pending Inspections, Document Expiry Count |

E5. Workflow, Tasks & Escalation

- Central approval engine: Discount, Refund, Penalty Waiver, Deposit Adjustment, Capacity Override and Period Reopen all use one workflow — Requested → Under Review → Approved or Rejected; tracks requestor, approver, comments, decision time, reason.
- Task system: examples — call parent, verify documents, repair bed, payment follow-up, inspection visit; assignable to Owner, Accountant, Warden, Assistant Warden, Kitchen Staff; Open → In Progress → Completed, or Open → Cancelled.
- Complaint escalation: created → 12h Warden → 24h Manager → 48h Owner. Maintenance priority: Normal, High, Critical, Emergency.

Roadmap: the current approval flows in M1.2 stay as designed. In Phase 2 they are refactored into this central approval engine.

E6. Compliance, Consent & Risk

- Document expiry engine: Aadhaar, PAN, police verification, rent agreements, licenses. Lifecycle: Uploaded → Valid → Expiring Soon → Expired; renewal notices to student, parent, staff, owner on configured timelines.
- Consent management: parent, medical, emergency treatment, hostel rules, privacy policy; history tracks accepted by, date, version, expiry.
- Student risk register: medical (chronic disease, allergies, medication); behavioural (repeated violations, security incidents); operational (frequent fee delays, repeated leave violations).

E7. Data Migration & Portability

- Migration center: import students, parents, rooms, fees; validate duplicates, missing fields, invalid formats; dry-run mode before execution.
- Export & exit: student records, attendance, accounting, fees, audit logs, document metadata in standard formats.

E8. Marketing, Alumni & Customer Success

- Referral engine: student, parent, school, agent referrals; analytics on admissions, revenue and conversion.
- Alumni: Lead → Resident → Checked Out → Former Resident → Alumni; directory, placement tracking, referral tracking, engagement activities.
- SaaS health: login frequency, module usage, staff activity, feature adoption; tenant health score from engagement, renewals, active users, operational activity.

Privacy rule: CRM data retention follows the Consent Management rules (E6). Alumni features are available only with active consent.

E9. Vendor Portal, Mobile Apps, AI & Continuity

- Vendor portal (maintenance vendor, grocery supplier, service provider): view assigned work, update status, upload bills and completion proof.
- Mobile workforce apps: Warden (attendance, leave, inspection), Kitchen (meal counts, stock adjustments), Security (visitor entry, gate-pass verification), Maintenance (ticket closure, incident upload).
- AI layer (future): occupancy, revenue, churn and fee-default forecasts; recommendations for bed allocation, roommate matching, collection priority.
- Business continuity: staff/parent/vendor emergency contacts; backup status, restore validation, recovery history and drills; dashboard for recovery readiness, backup health, critical incidents, open risks.

E10. Strategic Priority Matrix

| Phase | Priority | Items |
| 1 | Highest | Admission CRM, Communication Timeline, Waiting List, Occupancy Forecast, BI Dashboard, Migration Center |
| 2 | High | Approval Engine, Task Management, Escalation Matrix, Compliance Dashboard, Consent Management, Risk Register |
| 3 | Growth | Referral Engine, Alumni Management, SaaS Health Dashboard, Export Center |
| 4 | Enterprise | Vendor Portal, Mobile Workforce Apps, AI Predictions, Business Continuity Suite |

---

Appendix K — Master Enumerations

This appendix is the single source of truth for status and type values. Rules: values are PascalCase and stored as PostgreSQL ENUMs; UI labels and colors are separate from stored values; the PRD, ERD, API and schema must use exactly these names.

Meal slots (master): Breakfast, Lunch, Evening Snacks, Dinner. Meal plan types group slots: e.g. Full Day Meal includes Breakfast, Lunch, Evening Snacks and Dinner. Full Day Meal is a plan, not a fifth meal slot. (Amendment 5)

Service categories (Amendment 5; NOT IMPLEMENTED). Each is a per-customer category:

| Category | Meaning |
| Full Hostel | Accommodation + student-selected Meal Plan |
| Only Stay | Accommodation without meals |
| Only Food | Meal Plan without accommodation |

Meal prices are kept separate from accommodation prices. These categories are not the tenant business modes of A2: the Only Hostel mode is a tenant setting and is not the Only Stay category.

Owner-controlled Meal Plans (Amendment 6; NOT IMPLEMENTED):
- The Hostel Owner controls which Meal Plans are available.
- The Owner can create custom combinations of Breakfast, Lunch, Evening Snacks and Dinner. Full Day Meal includes all four.
- The Owner determines each Meal Plan's price. A Hostel-level default price applies and a Branch may override it.
- A Meal Plan can be activated or deactivated.
- Historical student pricing is preserved.
- Authorization is permission-first.

Meal Plan scope (Amendment 7; NOT IMPLEMENTED):
- Each Hostel manages its own Meal Plans.
- The Hostel Owner controls the Hostel's available plans, meal combinations, default prices and activation or deactivation.
- A Branch can override its Hostel's Meal Plan prices and control plan availability locally.
- A Branch cannot modify another Hostel's Meal Plans.
- Historical student fees are preserved.
- Authorization is permission-first, with Tenant and Hostel isolation enforced.
- "Hostel" is the level in the approved hierarchy Tenant → Hostel → Branch (DECISIONS_LOG). The hierarchy elsewhere in this document does not yet include it. (Amendment 8: it is now included.)

Branch Meal Plan restrictions (Amendment 9; NOT IMPLEMENTED):
- Only Hostel-level authorized users can create Meal Plans.
- A Branch cannot create Meal Plans or modify meal combinations.
- A Branch can override prices and control availability locally.
- Historical student pricing is preserved.
- Authorization is permission-first, with Tenant and Hostel isolation.

Meal Plan activation rules (Amendment 10; NOT IMPLEMENTED):
- If a Hostel deactivates a Meal Plan, no Branch can reactivate or offer it.
- A Branch can locally deactivate an active Hostel Meal Plan.
- Existing enrolled students retain their agreed meals and fees.
- Deactivated plans cannot be selected for new admissions or subscriptions.
- Historical pricing and agreements are preserved.
- Authorization is permission-first, with Tenant, Hostel and Branch isolation.

Meal Plan versioning (Amendment 11; NOT IMPLEMENTED):
- A change to an active Meal Plan's meal combination creates a new version.
- Existing students retain their originally agreed meals and fees.
- New students receive the new version.
- All historical versions are preserved.
- Existing student agreements are never modified automatically.
- Tenant, Hostel and Branch isolation are enforced.

| Enum | Values | Replaces / notes |
| customer_type_enum | ResidentStudent, MessCustomer, FormerResident, FormerCustomer, MultiServiceCustomer | Resident, MessOnly, External Mess Customer |
| business_mode_enum | OnlyHostel, OnlyMess, Combined |  |
| gender_lock_enum | Boys, Girls |  |
| bed_state_enum | Available, Reserved, Occupied, NoticePeriod, InspectionPending, Maintenance | Colors (Green, Yellow, Red, Blue, Grey) are UI only; ERD BedState color values retired |
| admission_status_enum | Enquiry, ApplicationCreated, Reserved, AdmissionConfirmed, ActiveResident, OnLeave, ExitProcess, CheckedOut, Archived | Confirmed → AdmissionConfirmed |
| leave_status_enum | Active, Out, EarlyReturn, Returned, Overdue | ERD list lacked Out. Null until the request is Approved; approval is tracked by leave_approval_status_enum (Amendment 1) |
| meal_eligibility_status_enum | Eligible, AutoExcluded, Reactivated, Consumed, Missed, Closed | ERD list lacked Reactivated, Closed |
| installment_status_enum | Generated, Open, PartiallyPaid, Paid, Overdue, Adjusted, Void |  |
| pdc_status_enum | Created, PendingDeposit, UnderClearance, Cleared, Bounced, ReplacementCheque | Replaced → ReplacementCheque |
| deposit_status_enum | NotCollected, Collected, UnderSettlement, DamageAdjusted, FeeAdjusted, RefundCalculated, Refunded, Closed |  |
| voucher_type_enum | RV, PV, JV, CV |  |
| voucher_status_enum (receipts) | Draft, Posted, Cancelled, Reversed | Active (M1.3) = Posted |
| staff_status_enum | Created, Active, OnLeave, TemporaryHandover, AutoLocked, Exited |  |
| ticket_status_enum | Open, Assigned, InProgress, Verification, Closed, Reopened |  |
| incident_status_enum | IncidentReported, UnderReview, NoFine, FinePosted, Waived, Settled, Closed | ERD Reported → IncidentReported |
| approval_status_enum | Requested, UnderReview, Approved, Rejected |  |
| privacy_mode_enum | MASKED, FULL, APPROVAL |  |
| lead_status_enum | New, Contacted, Interested, VisitScheduled, Converted, NotInterested, Lost |  |
| task_status_enum | Open, InProgress, Completed, Cancelled |  |
| document_status_enum | Uploaded, Valid, ExpiringSoon, Expired |  |
| container_delivery_status_enum (working proposal) | Pending, Delivered, PartiallyDelivered, Returned, Cancelled | ERD value ContainerReturned becomes Returned |
| notification_delivery_status_enum (working proposal) | Queued, Sent, Delivered, Failed, Read | Named in C1 |
| support_access_status_enum (working proposal) | Requested, Approved, Rejected, Expired, Closed | Named in C1; platform scope only |
| academic_session_status_enum | Planned, Active, Locked, Archived | New with the AcademicSession entity |
| attendance_status_enum | Present, Absent, Late, OnLeave, OutPass, Holiday | Present = in hostel; Absent = attendance missed; Late = after expected time; OnLeave = approved leave; OutPass = approved gate pass; Holiday = institution holiday |
| stock_txn_type_enum | Purchase, Issue, Consumption, Adjustment, Transfer, Return | Covers the hostel, mess and inventory model |

Appendix K, part 2: enumerations added by the Database Design Specification v1.0. These 35 enums are frozen and follow the same rules as the table above.

| Enum | Values |
| tenant_status_enum | Active, Suspended |
| subscription_status_enum | Activated, Expired, Suspended |
| bed_type_enum | Single, BunkUpper, BunkLower |
| attendance_type_enum | In, Out, RollCall |
| attendance_source_enum | Biometric, Rfid, Qr, Barcode, Manual |
| meal_slot_enum | Breakfast, Lunch, EveningSnacks, Dinner |
| lunch_location_enum | HostelDining, SchoolBulkContainer, IndividualTiffin |
| visitor_type_enum | Parent, Relative, Courier, Vendor, Other |
| ticket_priority_enum | Normal, High, Critical, Emergency |
| account_head_type_enum | Asset, Liability, Income, Expense |
| audit_scope_enum | Tenant, Platform, SupportAccess, System |
| audit_retention_category_enum | Operational, Financial, Platform, SupportAccess |
| approval_request_type_enum | Discount, Refund, PenaltyWaiver, DepositAdjustment, CapacityOverride, PeriodReopen |
| notification_channel_enum | Sms, WhatsApp, App, Email |
| usage_metric_type_enum | Login, ModuleUse, StaffActivity, FeatureUse |
| user_type_enum | Platform, Staff, Parent, Student |
| user_login_status_enum | Active, Locked, Exited |
| staff_category_enum | Office, Kitchen, Temporary, Housekeeping, Security |
| vendor_category_enum | Grocery, Maintenance, Service, Other |
| period_lock_type_enum | Day, Month, Year |
| period_lock_status_enum | Locked, Reopened |
| lead_source_enum | WalkIn, Referral, ExistingParent, SocialMedia, Website, Agent, SchoolReference, Advertisement |
| follow_up_type_enum | Call, Meeting, Visit, Sms, WhatsApp, Email, Note |
| document_type_enum | Photo, IdProof, SchoolCollegeId, Medical, Aadhaar, Pan, PoliceVerification, RentAgreement, License, IncidentEvidence, Other |
| consent_type_enum | Parent, Medical, EmergencyTreatment, HostelRules, PrivacyPolicy |
| consent_status_enum | Active, Expired, Revoked |
| session_revoke_reason_enum | Logout, RoleChanged, UserLocked, UserExited, PasswordChanged, TokenReuseDetected, AdminRevoked, Expired |
| discount_reason_enum | Siblings, OneTimePayment, Other |
| fee_effective_mode_enum | Immediate, NextBillingCycle, Custom |
| outbox_status_enum | Pending, Processed, Dead |
| sequence_type_enum | CustomerCode, ReceiptVoucher, PaymentVoucher, JournalVoucher, ContraVoucher, LeadNumber, EmployeeCode, SubscriptionInvoice |
| leave_approval_status_enum | Requested, Approved, Rejected, Cancelled |
| payment_mode_enum | Cash, BankTransfer, Upi, Cheque, Card |
| system_ledger_role_enum | Cash, Bank, AccountsReceivable, FeeIncome, PenaltyIncome, FineIncome, DamageRecoveryIncome, DiscountAllowed, SecurityDepositLiability, TokenAdvanceLiability, StockInHand, RationExpense, VendorPayable |
| education_level_enum | School, College, Coaching, Other |

---

Open Items Found While Reorganizing

These were present in the original text and should be decided before build:

1. ✅ Meal slot naming — RESOLVED. Master slots: Breakfast, Lunch, Evening Snacks, Dinner. "Stay" is a meal plan type that includes all four slots, not a slot (Appendix K). (Amendment 5: the plan is now named Full Day Meal.)
2. ✅ Branch entity — RESOLVED through #8: BRANCHES added to the ERD.
3. ✅ Flat optional vs ERD — RESOLVED. ROOMS.FlatID is NULLABLE. Flat mode OFF: Floor → Room. Flat mode ON: Floor → Flat → Room.
4. ✅ Status vocabularies — RESOLVED. Appendix K (Master Enumerations) defines one value set per enum: ReplacementCheque (not Replaced), Posted (not Active) for receipts, AdmissionConfirmed (not Confirmed). Appendix K is the authoritative source of all enumeration definitions used by the PRD, ERD, APIs, Data Dictionary, Event Catalog and Audit Event Matrix. No enum values remain undefined in Version 1.0.
5. ✅ Table naming — RESOLVED. Plural table names everywhere (Customers, Users, Beds, Vouchers, AuditLogs), as standard in .NET + EF teams.
6. ✅ Approval engine — RESOLVED as roadmap. Current approval flows remain; Phase 2 refactors them into the central approval engine.
7. ✅ CRM / Alumni privacy — RESOLVED. CRM data retention follows the Consent Management rules; alumni features are available only with active consent.
8. ✅ Branch hierarchy — RESOLVED. Hierarchy is locked as Tenant → Branch → Building → Floor → Flat (optional) → Room → Bed; Branch is mandatory. A BRANCHES table is added to the ERD (C4). Reporting scope is Tenant level (all branches) or Branch level (single branch). Branch-level settings are still to be listed when the settings module is designed. (Amendment 8: Hostel now sits between Tenant and Branch; Wing and Floor are optional.)
9. ✅ Customer vs Student naming — RESOLVED. Canonical entity is Customer (table CUSTOMERS). Types: Resident Student, Mess Customer, Former Resident, Former Customer, Multi-Service Customer. UI labels may say Student (Student Admission, Student Profile, Student Attendance); backend and database always say Customer.
10. 🟡 Audit retention — PENDING BUSINESS DECISION. Default retention periods shall be defined before commercial SaaS launch, based on customer contracts, legal advice, storage cost and future compliance needs. Retention must support four audit types: Operational Audit, Financial Audit, Platform Audit and Support Access Audit.
11. ✅ Subscription billing — RESOLVED. Phase 1: manual billing (Super Admin activates plan, sets expiry, generates invoice). Phase 2: automated billing through an online payment gateway (renewals, GST, failed payments). Affects Sprint 12.
12. 🟡 Capacity targets — PENDING BUSINESS VALIDATION. The working proposals in Appendix O (O3) are validated after the Maa Chhatralaya pilot operation, staging load testing and the commercial SaaS readiness review. They cover response time targets, availability targets, concurrency targets, RPO / RTO targets and backup frequency assumptions.
13. 🟡 Accounting recognition policy — CHARTERED ACCOUNTANT DECISION, REQUIRED BEFORE THE ACCOUNTING BUILD. Decide when a fee becomes revenue. Recommended model for a commercial hostel: when an installment is generated it is booked as an account receivable; a payment moves cash or bank against that receivable; revenue is recognised as the accounting policy says. The alternative is the cash basis, where income is booked only when payment is received. The choice decides which ledgers each posting uses and whether generating installments posts a voucher. The API contract does not depend on it, because every endpoint posts through Accounting either way. The contents of subscription invoices (GST, line items, payment tracking) belong to the same discussion with the chartered accountant; until then an invoice carries only a number, a date and an amount.
14. 🟡 Subscription expiry behaviour — BUSINESS DECISION (days open). Concept agreed: when a subscription expires the tenant moves through Grace Period (full access with warnings), then Read Only (reads and sign-out only), then Suspended. Each plan carries grace_days and read_only_days. Both are 0 until the business sets them, which means access is blocked at expiry. The exact number of days is to be decided before the first tenant on a paid plan.
15. 🟡 Inventory costing policy — ACCOUNTING POLICY DECISION. Recommended default: weighted average cost. Each purchase updates the item's average cost; issues and consumptions are valued at that cost, and one cost journal per branch is posted each day. The DDS holds stock_items.average_cost_amount for it. The choice affects the ration cost shown in the profit and loss, not the architecture, and is decided before the inventory cost posting is built.

---

Appendix L — Data Dictionary v1.0

This appendix defines what each entity means. APIs, database, backend, frontend and reports all use these definitions. It records no columns; column-level detail belongs to the Database Design Specification. Per entity it states: purpose, owner module (the module that creates the record), tenant scope, lifecycle, relationships, referenced by and key business rules.

L1. Naming Conventions

| Item | Convention | Example |
| Entity name | Singular, PascalCase | Customer |
| Table name | Plural; PascalCase in documents, snake_case in PostgreSQL | Customers / customers |
| API resource | Plural, kebab-case | /api/customers |
| DTO name | Entity + action + Dto | CustomerCreateDto |
| Enum type | PascalCase in code, _enum suffix in PostgreSQL; values per Appendix K | bed_state_enum |

Note: the F2 endpoint list still has singular paths (/api/customer, /api/voucher); rename them to plural when the API specification is written.

L2. Core Entities

| Entity | Purpose | Owner module | Tenant scope | Lifecycle | Relationships | Referenced by | Key business rules |
| Tenant | One subscribing organisation (hostel, PG, school); root of all data isolation | Platform administration (Super Admin) | Platform | Active → Suspended; never hard-deleted | Has many Hostels, Users, TenantSubscriptions (Amendment 8) | Every tenant-scoped table via tenant_id; RLS | Holds business mode and plan type; mode switch never deletes data; only Super Admin activates or suspends |
| Hostel | Parent organisational unit within a Tenant (Amendment 8) | Property setup | Tenant | Active / inactive | Belongs to Tenant; has many Branches | Branches, Meal Plans | Name and code unique per tenant; has a Main Branch; deactivation deactivates its Branches, blocked while any of them has active Wings or Floors |
| Branch | One physical location of a tenant; unit for transfer, voucher numbering and reporting | Property setup | Hostel | Active / inactive | Belongs to one Hostel (Amendment 8); has many Buildings | Buildings, Vouchers, Staff, branch transfer, reports | Mandatory; voucher numbers unique per tenant and branch; reporting at tenant or branch level |
| Building | Building or wing of a branch | Property setup | Branch | Active / closed | Belongs to Branch; has many Floors | Floors, bed map | Carries gender lock (Boys / Girls) |
| Floor | One floor of a building; scope boundary for floor-limited staff | Property setup | Branch | Active / closed | Belongs to Building; has many Flats or Rooms | Rooms, staff floor scope | Gender lock stays on even when vacant; Assistant Warden sees assigned floors only |
| Flat | Optional unit grouping rooms inside a floor | Property setup | Branch | Active / closed | Belongs to Floor; has many Rooms | Rooms | Exists only when Flat mode is ON; Flat mode OFF means Floor → Room |
| Room | Lettable room with capacity and tags | Property setup | Branch | Active / closed for maintenance | Belongs to Floor, optionally Flat; has many Beds | Beds, maintenance, room shift | Hard capacity validation; Owner override is audited; AC / Non-AC tag |
| Bed | Smallest allocatable unit | Property setup | Branch | bed_state_enum | Belongs to Room; current occupant is a Customer | Admissions, bed map, shifting history | Blue → Available only after approved handover; first save wins on concurrent booking; unique bed code per room |
| Customer | Master person record for everyone the platform serves | Admissions | Tenant | Per customer type and admission status; never hard-deleted | Has many Guardians, Admissions, FeeInstallments, LeaveRequests | Admissions, Fees, Attendance, Leave, Mess, Accounting, Audit, CRM | Types: Resident Student, Mess Customer, Former Resident, Former Customer, Multi-Service Customer; unique code per tenant, never reused; one record when a customer changes type |
| Guardian | Parent, guardian or emergency contact of a Customer | Admissions | Tenant | Active / inactive | Belongs to Customer | Parent portal, notifications, leave authorization | One primary guardian; leave requests need parent authorization |
| Admission | A customer's stay record for one academic session | Admissions | Branch | admission_status_enum | Links Customer, Bed and Academic Session | Fees, Deposits, Attendance, Leave, checkout | Token keeps the bed Yellow; Owner confirms, extends or cancels on token expiry; mid-session admission is pro-rata |
| AcademicSession | One academic year window that separates admissions, fees, attendance and reports across years | Session engine (foundation) | Tenant | academic_session_status_enum: Planned → Active → Locked → Archived | Has many Admissions | Admissions, Fees, Attendance (through Admission), promotion, year-end closing, cross-session reports | Planned = Future Session; Active = Current Session; Locked = Closed Previous Session; Archived = Historical Session. Reports use these meanings. A Locked session cannot be edited casually and reopening is Owner only |

L3. Operational Entities

| Entity | Purpose | Owner module | Tenant scope | Lifecycle | Relationships | Referenced by | Key business rules |
| AttendanceLog | One IN, OUT or roll-call event | Attendance | Branch | Append-only event | Belongs to Customer | Dashboards, parent alerts, reports | Source: biometric, RFID, QR, barcode or manual; manual entry allowed during outages |
| LeaveRequest | Leave or gate pass of a Customer | Gate pass | Branch | leave_status_enum | Belongs to Customer | Meal eligibility, parent alerts, overdue dashboard | Parent is alerted on entry; emergency gate pass allowed; actual return can reactivate meals |
| MealEligibility | Whether a Customer gets one meal slot on one date | Kitchen | Branch | meal_eligibility_status_enum | Belongs to Customer; driven by LeaveRequest | Kitchen headcount, extra-plate approval | Slots per Appendix K; return after cut-off needs extra-plate approval |
| ContainerDelivery | Lunch container delivery and empty-container return | Delivery | Branch | container_delivery_status_enum (working proposal, Appendix K) | Belongs to Customer; done by a Runner | Runner app, pending-return list | One-touch delivery confirmation; pending containers carry forward by student, room and location |
| Visitor | Visit log entry for a visitor | Visitor management | Branch | Entered → Exited | Optionally linked to a Customer | Warden dashboard | Overdue alert past visiting hours; optional in Mess-only mode |
| Incident | Reported student incident with optional fine | Incidents | Branch | incident_status_enum | Belongs to Customer; may post a fine to the ledger | Fines, deposit settlement | Photo evidence and narration; only the Owner waives a fine |
| MaintenanceTicket | Repair or inspection job for a room, bed or asset | Maintenance | Branch | ticket_status_enum | Linked to Room or Bed; assigned to staff or vendor | Bed map (Grey), vendor work | Priority Normal, High, Critical or Emergency; closing needs a passed inspection |

L4. Financial Entities

| Entity | Purpose | Owner module | Tenant scope | Lifecycle | Relationships | Referenced by | Key business rules |
| FeeInstallment | One scheduled fee payment of a Customer | Fees | Branch | installment_status_enum | Belongs to Customer; may link a PDC | Dues reports, parent portal, receipts | Discount needs Owner approval with a predefined reason; waiver is Owner only |
| SecurityDeposit | Refundable deposit held for a Customer | Fees | Branch | deposit_status_enum | Belongs to Customer | Checkout settlement, balance sheet | A liability, never income; refund = deposit − damage − fine − outstanding fee − other approved charges |
| PdcRegister | Post-dated cheque register | PDC | Branch | pdc_status_enum | Belongs to Customer; parent-child chain through the parent cheque | FeeInstallments, accounting | Receiving a cheque posts no income; clearing creates a receipt voucher; bounce keeps the original and posts a penalty |
| Voucher | Header of one financial transaction | Accounting | Branch | voucher_status_enum | Has many VoucherEntries | Ledgers, reports, audit | Types RV, PV, JV, CV; no voucher means no accounting entry; unique number per tenant and branch; never deleted |
| VoucherEntry | One debit or credit line of a Voucher | Accounting | Branch | Immutable once posted | Belongs to Voucher and Ledger | Ledger balances, P&L | Total debit equals total credit per voucher |
| Ledger | Account that collects entries for a customer, vendor or account head | Accounting | Tenant | Active / inactive | Belongs to an AccountHead | VoucherEntries, reports | CA-ready; period locks (day, month, year) block edits |
| AccountHead | Chart-of-accounts classification | Accounting | Tenant | Active / inactive | Has many Ledgers | Ledgers, P&L, balance sheet | Separates income, expense, assets and liabilities (deposit liability) |

L5. Governance Entities

| Entity | Purpose | Owner module | Tenant scope | Lifecycle | Relationships | Referenced by | Key business rules |
| AuditLog | Immutable record of an action or state change | Audit engine | Tenant | Append-only; never updated or deleted | Refers to any entity by type and id | Audit dashboard, compliance | Records actor, timestamp, action, old value, new value and reason; retention is a pending decision (#10) |
| SupportAccessRequest | Super Admin request to inspect tenant data | Platform support | Platform | support_access_status_enum (working proposal, Appendix K) | Belongs to Tenant | Platform audit | Modes MASKED, FULL, APPROVAL; reason mandatory; invisible to tenant users |
| ApprovalRequest | Request needing owner or delegated approval | Approval engine | Tenant | approval_status_enum | Refers to the entity being approved | Discounts, refunds, waivers, overrides, period reopen | Phase 2 central engine; until then each flow keeps its own rules |
| Task | Internal follow-up work item | Task management | Branch | task_status_enum | Assigned to a staff member; may link a Customer | Dashboards | Assignable to Owner, Accountant, Warden, Assistant Warden, Kitchen staff |
| Notification | One message sent through SMS, WhatsApp, app or email | Notification engine | Tenant | notification_delivery_status_enum (working proposal, Appendix K) | Belongs to a template and a recipient | Notification logs | Template-based; triggered by events such as fee due, leave alert, late return, PDC bounce |

L6. SaaS Entities

| Entity | Purpose | Owner module | Tenant scope | Lifecycle | Relationships | Referenced by | Key business rules |
| SubscriptionPlan | Commercial plan definition (Basic, Pro, Enterprise) | Platform administration | Platform | Active / retired | Has many TenantSubscriptions | Plan limits, tenant billing | Defines plan limits and visible modules |
| TenantSubscription | A tenant's active plan and validity | Platform administration | Platform | Activated → expired or suspended | Links Tenant and SubscriptionPlan | Billing, tenant status | Phase 1 manual: Super Admin activates, sets expiry, generates invoice |
| UsageMetric | Usage measurement for a tenant | Platform analytics | Platform | Append-only | Belongs to Tenant | Tenant health score | Tracks login frequency, module usage, staff activity, feature adoption |

L7. Gap Closure (v1.0)

- Closed: the ten entities missing from the ERD (Visitor, MaintenanceTicket, Ledger, AccountHead, ApprovalRequest, Task, Notification, SubscriptionPlan, TenantSubscription, UsageMetric) are now in C4.
- Closed: AcademicSession is defined (L2) and added to the ERD (C4), with academic_session_status_enum in Appendix K.
- Closed as working proposals: status values for ContainerDelivery, SupportAccessRequest and Notification delivery are in Appendix K. They stay proposals until the business confirms them.
- Closed: attendance_status_enum and stock_txn_type_enum are frozen in Appendix K.
- Noted, not blocking v1.0: API paths in F2 are singular and move to plural in the API specification.

---

Appendix M — Event Catalog v1.0

M1. Purpose

The canonical list of every business event the system raises. Notifications, audit entries, analytics and integrations are all driven from this list. Appendix N (Audit Event Matrix) decides the final audit rule per event; the Auditable column here is the working flag.

M2. Conventions

- Naming: PascalCase, past tense, subject first (AdmissionConfirmed, PdcBounced).
- Common payload: every event carries tenant, branch, actor, timestamp and a reference to the affected entity (entity names per Appendix L).
- Auditable = Yes: the event writes an AuditLog entry. The PRD requires this for create, update, logical delete, approve, override, refund, waiver and transfer actions, and for every state transition of a financial or governed record.
- Actor "System": raised by a scheduled job or rule, not by a person.
- Categories: Admissions, Academic Sessions, Property, Attendance, Leave, Meals & Delivery, Inventory & Vendors, Fees & Deposits, Accounting, PDC, Incidents & Maintenance, Staff, Visitors, Tasks, Approvals, Notifications, Subscriptions, Support Access, Audit, System. Inventory & Vendors, Academic Sessions and Incidents & Maintenance are added to the planned list because their entities exist in Appendix L.

Auditable values: Yes = always audited. No = never audited. Conditional = audited when the tenant's audit policy switches it on, because some institutions audit it and others do not. Appendix N holds the final rule per event.

M3. Events by Category

M3.1 Admissions

| Event | Category | Trigger | Actor | Entity | Auditable |
| LeadCreated | Admissions | New enquiry recorded | Office staff | Lead | No |
| LeadFollowUpLogged | Admissions | Call, meeting or visit noted | Office staff | Lead | No |
| LeadConverted | Admissions | Lead becomes an admission | Office staff | Lead | Yes |
| LeadLost | Admissions | Lead marked not interested | Office staff | Lead | No |
| CustomerCreated | Admissions | Customer record created | Office staff | Customer | Yes |
| CustomerTypeChanged | Admissions | Mess customer becomes resident, or the reverse | Owner / Warden | Customer | Yes |
| AdmissionCreated | Admissions | Admission form saved | Office staff | Admission | Yes |
| TokenReceived | Admissions | Token paid, bed turns Yellow | Accountant | Admission | Yes |
| TokenExtended | Admissions | Token due date extended | Owner | Admission | Yes |
| TokenExpired | Admissions | Token due date passed | System | Admission | No |
| AdmissionConfirmed | Admissions | Verification and term approval done | Owner / Warden | Admission | Yes |
| AdmissionCancelled | Admissions | Token cancelled and bed released | Owner | Admission | Yes |
| StudentCheckedIn | Admissions | Actual check-in, bed turns Red | Warden | Admission | Yes |
| VacateNoticeGiven | Admissions | Vacate notice recorded, bed turns Blue | Warden / Parent | Admission | Yes |
| StudentCheckedOut | Admissions | Settlement and handover complete | Owner / Warden | Admission | Yes |
| AdmissionArchived | Admissions | Checked-out record archived | System | Admission | No |
| BranchTransferCompleted | Admissions | Customer moved to another branch | Owner | Customer | Yes |

M3.2 Academic Sessions

| Event | Category | Trigger | Actor | Entity | Auditable |
| AcademicSessionActivated | Academic Sessions | Planned session becomes Current | Owner | AcademicSession | Yes |
| AcademicSessionLocked | Academic Sessions | Session closed for edits | Owner | AcademicSession | Yes |
| AcademicSessionReopened | Academic Sessions | Locked session reopened | Owner | AcademicSession | Yes |
| AcademicSessionArchived | Academic Sessions | Locked session moved to history | Owner | AcademicSession | Yes |
| StudentPromoted | Academic Sessions | Customer carried to the next session | Owner / Warden | Admission | Yes |

M3.3 Property

| Event | Category | Trigger | Actor | Entity | Auditable |
| PropertyStructureGenerated | Property | Bulk generator creates floors, rooms, beds | Owner | Room | Yes |
| BedReserved | Property | Token or future joining holds a bed | System | Bed | Yes |
| BedAllocated | Property | Customer checked in to a bed | Warden | Bed | Yes |
| BedReleased | Property | Reservation cancelled or handover passed | Warden / Owner | Bed | Yes |
| BedBookingConflictRejected | Property | Second operator tries a locked bed | System | Bed | No |
| BedHandoverPassed | Property | Inspection passed, bed turns Green | Warden / Owner | Bed | Yes |
| BedDamageReported | Property | Inspection finds damage, bed turns Grey | Warden | Bed | Yes |
| BedMaintenanceStarted | Property | Bed or room closed for repair | Warden | Bed | Yes |
| BedMaintenanceCompleted | Property | Repair done, bed available again | Warden | Bed | Yes |
| RoomShifted | Property | Customer moved to another room or bed | Warden / Owner | Admission | Yes |
| RoomCapacityOverridden | Property | Allocation beyond capacity allowed | Owner | Room | Yes |

M3.4 Attendance

| Event | Category | Trigger | Actor | Entity | Auditable |
| AttendanceMarked | Attendance | Scan or manual mark recorded | Warden / Device | AttendanceLog | No |
| AttendanceCorrected | Attendance | Existing mark changed | Warden | AttendanceLog | Conditional |
| ManualAttendanceRecorded | Attendance | Entry made during a network or hardware outage | Warden | AttendanceLog | Conditional |
| LateArrivalRecorded | Attendance | Return after expected time | System | AttendanceLog | No |

M3.5 Leave

| Event | Category | Trigger | Actor | Entity | Auditable |
| LeaveRequested | Leave | Parent submits a leave request | Parent | LeaveRequest | No |
| LeaveApproved | Leave | Leave or gate pass approved | Warden | LeaveRequest | Yes |
| LeaveRejected | Leave | Request declined | Warden | LeaveRequest | Yes |
| EmergencyGatePassIssued | Leave | Urgent medical or emergency exit | Warden | LeaveRequest | Yes |
| StudentMarkedOut | Leave | Student leaves the premises | Warden / Security | LeaveRequest | No |
| StudentReturned | Leave | Actual return recorded | Warden / Security | LeaveRequest | No |
| EarlyReturnRecorded | Leave | Return before expected time | Warden | LeaveRequest | No |
| LeaveOverdue | Leave | Expected return time passed | System | LeaveRequest | No |
| LateReturnVerified | Leave | Overdue return checked and closed | Warden | LeaveRequest | Conditional |

M3.6 Meals & Delivery

| Event | Category | Trigger | Actor | Entity | Auditable |
| MealEligibilityGenerated | Meals & Delivery | Daily meal list created | System | MealEligibility | No |
| MealAutoExcluded | Meals & Delivery | Active leave removes upcoming meals | System | MealEligibility | No |
| MealReactivated | Meals & Delivery | Return before kitchen cut-off | System | MealEligibility | No |
| ExtraPlateApproved | Meals & Delivery | Return after cut-off, extra plate approved | Kitchen Incharge / Owner | MealEligibility | Yes |
| MealServed | Meals & Delivery | Meal consumed by the customer | Kitchen Incharge | MealEligibility | No |
| MealMissed | Meals & Delivery | Cut-off passed while excluded | System | MealEligibility | No |
| KitchenCutoffPassed | Meals & Delivery | Cut-off time reached for a slot | System | MealEligibility | No |
| ContainerDelivered | Meals & Delivery | Runner confirms delivery | Runner | ContainerDelivery | No |
| ContainerReturned | Meals & Delivery | Empty container collected | Runner | ContainerDelivery | No |
| DeliveryExceptionRecorded | Meals & Delivery | Delivery problem logged | Runner | ContainerDelivery | Conditional |
| MealPlanChanged | Meals & Delivery | A customer's meal plan is assigned, changed or ended | Office staff / Owner | CustomerMealPlan | Yes |

M3.7 Inventory & Vendors

| Event | Category | Trigger | Actor | Entity | Auditable |
| StockPurchased | Inventory & Vendors | Ration or goods received from a vendor | Kitchen Incharge | Stock transaction | Yes |
| StockIssued | Inventory & Vendors | Stock issued to the kitchen | Kitchen Incharge | Stock transaction | Conditional |
| StockConsumed | Inventory & Vendors | Consumption recorded | Kitchen Incharge | Stock transaction | Conditional |
| StockAdjusted | Inventory & Vendors | Count correction | Kitchen Incharge / Owner | Stock transaction | Yes |
| StockTransferred | Inventory & Vendors | Stock moved between locations or branches | Kitchen Incharge | Stock transaction | Yes |
| StockReturned | Inventory & Vendors | Stock returned to the vendor or store | Kitchen Incharge | Stock transaction | Yes |
| LowStockAlertRaised | Inventory & Vendors | Stock below re-order level | System | Stock item | No |
| VendorPaymentMade | Inventory & Vendors | Vendor settlement posted | Accountant | Voucher | Yes |

M3.8 Fees & Deposits

| Event | Category | Trigger | Actor | Entity | Auditable |
| InstallmentGenerated | Fees & Deposits | Fee schedule created | System / Accountant | FeeInstallment | Yes |
| PaymentReceived | Fees & Deposits | Receipt posted | Accountant | FeeInstallment | Yes |
| InstallmentPartiallyPaid | Fees & Deposits | Part payment applied | Accountant | FeeInstallment | Yes |
| InstallmentOverdue | Fees & Deposits | Due date passed unpaid | System | FeeInstallment | No |
| DiscountRequested | Fees & Deposits | Staff submits a discount with a reason | Staff | FeeInstallment | Yes |
| DiscountApproved | Fees & Deposits | Owner approves a discount | Owner | FeeInstallment | Yes |
| DiscountRejected | Fees & Deposits | Owner declines a discount | Owner | FeeInstallment | Yes |
| PenaltyPosted | Fees & Deposits | Penalty added to the ledger | System / Accountant | FeeInstallment | Yes |
| PenaltyWaived | Fees & Deposits | Owner waives a penalty | Owner | FeeInstallment | Yes |
| SecurityDepositCollected | Fees & Deposits | Deposit received as a liability | Accountant | SecurityDeposit | Yes |
| DepositSettlementStarted | Fees & Deposits | Checkout settlement begins | Accountant | SecurityDeposit | Yes |
| DepositRefunded | Fees & Deposits | Net refund paid | Owner / Accountant | SecurityDeposit | Yes |
| DepositClosed | Fees & Deposits | Deposit fully consumed | System | SecurityDeposit | Yes |

M3.9 Accounting

| Event | Category | Trigger | Actor | Entity | Auditable |
| VoucherPosted | Accounting | Voucher saved with balanced entries | Accountant | Voucher | Yes |
| VoucherCancelled | Accounting | Voucher cancelled with a reason | Accountant / Owner | Voucher | Yes |
| VoucherReversed | Accounting | Reversal voucher linked | Accountant / Owner | Voucher | Yes |
| DayClosed | Accounting | Day lock applied | Owner / Accountant | Period | Yes |
| MonthClosed | Accounting | Month lock applied | Owner | Period | Yes |
| YearClosed | Accounting | Year lock applied, opening balances generated | Owner | Period | Yes |
| PeriodReopened | Accounting | Closed period reopened | Owner | Period | Yes |
| OpeningBalanceImported | Accounting | Opening balances loaded | Accountant | Voucher | Yes |

M3.10 PDC

| Event | Category | Trigger | Actor | Entity | Auditable |
| PdcReceived | PDC | Cheque entered in the register | Accountant | PdcRegister | Yes |
| PdcDeposited | PDC | Cheque sent to the bank | Accountant | PdcRegister | Yes |
| PdcCleared | PDC | Cheque passed, receipt voucher created | Accountant | PdcRegister | Yes |
| PdcBounced | PDC | Cheque returned, penalty posted | Accountant | PdcRegister | Yes |
| ReplacementChequeLinked | PDC | New cheque or cash linked to the parent cheque | Accountant | PdcRegister | Yes |

M3.11 Incidents & Maintenance

| Event | Category | Trigger | Actor | Entity | Auditable |
| IncidentReported | Incidents & Maintenance | Warden logs an incident | Warden | Incident | Yes |
| IncidentDismissed | Incidents & Maintenance | Review finds no fine | Owner / Warden | Incident | Yes |
| FinePosted | Incidents & Maintenance | Fine posted to the customer ledger | Owner | Incident | Yes |
| FineWaived | Incidents & Maintenance | Owner waives the fine | Owner | Incident | Yes |
| FineSettled | Incidents & Maintenance | Fine paid or taken from the deposit | Accountant | Incident | Yes |
| TicketOpened | Incidents & Maintenance | Maintenance ticket raised | Warden / Staff | MaintenanceTicket | No |
| TicketAssigned | Incidents & Maintenance | Staff or vendor tagged | Warden / Owner | MaintenanceTicket | No |
| TicketWorkStarted | Incidents & Maintenance | Work begins | Staff / Vendor | MaintenanceTicket | No |
| TicketClosed | Incidents & Maintenance | Inspection passed | Warden | MaintenanceTicket | Conditional |
| TicketReopened | Incidents & Maintenance | Issue persists | Warden | MaintenanceTicket | Conditional |
| IncidentReviewStarted | Incidents & Maintenance | A reviewer opens a reported incident | Owner / Warden | Incident | Yes |
| IncidentClosed | Incidents & Maintenance | A resolved incident (no fine, waived or settled) is closed | Owner / Warden | Incident | Yes |

M3.12 Staff

| Event | Category | Trigger | Actor | Entity | Auditable |
| StaffCreated | Staff | Staff account created | Owner | Staff | Yes |
| StaffAttendanceMarked | Staff | Warden marks non-login staff | Warden | Staff | No |
| OwnerAbsenceAlertRaised | Staff | Non-login staff absent | System | Staff | No |
| StaffLeaveStarted | Staff | Leave applied or begun | Owner / Staff | Staff | Conditional |
| TemporaryHandoverAssigned | Staff | Duty delegated during leave | Owner | Staff | Yes |
| TemporaryHandoverReverted | Staff | Staff returned, privileges revert | System | Staff | Yes |
| StaffAutoLocked | Staff | N days of unexcused absence | System | Staff | Yes |
| StaffUnlocked | Staff | Owner unlocks the login | Owner | Staff | Yes |
| StaffExited | Staff | Exit marked, sessions invalidated | Owner | Staff | Yes |
| StaffPermissionChanged | Staff | Role or permission edited | Owner | Staff | Yes |

M3.13 Visitors

| Event | Category | Trigger | Actor | Entity | Auditable |
| VisitorEntered | Visitors | Entry logged | Security / Warden | Visitor | No |
| VisitorExited | Visitors | Checkout logged | Security / Warden | Visitor | No |
| VisitorOverstayAlertRaised | Visitors | Visitor past permitted hours | System | Visitor | No |

M3.14 Tasks

| Event | Category | Trigger | Actor | Entity | Auditable |
| TaskCreated | Tasks | Work item created | Any staff | Task | No |
| TaskAssigned | Tasks | Assigned to a staff member | Owner / Warden | Task | No |
| TaskCompleted | Tasks | Marked complete | Assignee | Task | No |
| TaskCancelled | Tasks | Cancelled | Owner / Warden | Task | No |

M3.15 Approvals

Used once the central approval engine exists (Phase 2); until then the specific events above (for example DiscountApproved) apply.

| Event | Category | Trigger | Actor | Entity | Auditable |
| ApprovalRequested | Approvals | Request submitted | Staff | ApprovalRequest | Yes |
| ApprovalUnderReview | Approvals | Approver opens the request | Owner / Delegate | ApprovalRequest | Yes |
| ApprovalGranted | Approvals | Request approved | Owner / Delegate | ApprovalRequest | Yes |
| ApprovalRejected | Approvals | Request rejected | Owner / Delegate | ApprovalRequest | Yes |

M3.16 Notifications

| Event | Category | Trigger | Actor | Entity | Auditable |
| NotificationQueued | Notifications | Message prepared from a template | System | Notification | No |
| NotificationSent | Notifications | Handed to the channel | System | Notification | No |
| NotificationDelivered | Notifications | Channel confirms delivery | System | Notification | No |
| NotificationFailed | Notifications | Delivery failed | System | Notification | No |
| NotificationRead | Notifications | Recipient opened it | System | Notification | No |

M3.17 Subscriptions

| Event | Category | Trigger | Actor | Entity | Auditable |
| TenantCreated | Subscriptions | New tenant registered | Super Admin | Tenant | Yes |
| SubscriptionActivated | Subscriptions | Plan activated for a tenant | Super Admin | TenantSubscription | Yes |
| SubscriptionExpiryChanged | Subscriptions | Expiry date set or extended | Super Admin | TenantSubscription | Yes |
| SubscriptionInvoiceGenerated | Subscriptions | Manual invoice created | Super Admin | TenantSubscription | Yes |
| SubscriptionExpired | Subscriptions | Validity ended | System | TenantSubscription | Yes |
| PlanChanged | Subscriptions | Tenant moved to another plan | Super Admin | TenantSubscription | Yes |
| TenantSuspended | Subscriptions | Tenant suspended | Super Admin | Tenant | Yes |
| TenantReactivated | Subscriptions | Tenant reactivated | Super Admin | Tenant | Yes |
| BusinessModeChanged | Subscriptions | Hostel, Mess or Combined mode switched | Super Admin / Owner | Tenant | Yes |

M3.18 Support Access

| Event | Category | Trigger | Actor | Entity | Auditable |
| SupportAccessRequested | Support Access | Super Admin asks to inspect tenant data | Super Admin | SupportAccessRequest | Yes |
| SupportAccessApproved | Support Access | Owner or authorized user approves | Owner | SupportAccessRequest | Yes |
| SupportAccessRejected | Support Access | Request declined | Owner | SupportAccessRequest | Yes |
| SupportAccessExpired | Support Access | Approval window ended | System | SupportAccessRequest | Yes |
| SupportAccessClosed | Support Access | Inspection finished | Super Admin | SupportAccessRequest | Yes |
| SupportDataAccessed | Support Access | Any successful data read under an active support grant | Super Admin | The resource read | Yes |

Support Access events are written to the Platform Audit Log, never to the tenant audit log.

M3.19 Audit

| Event | Category | Trigger | Actor | Entity | Auditable |
| AuditLogViewed | Audit | Audit dashboard opened | Owner | AuditLog | No |
| AuditLogExported | Audit | Audit data exported | Owner | AuditLog | Yes |

M3.20 System

| Event | Category | Trigger | Actor | Entity | Auditable |
| UserLoggedIn | System | Successful login | User | User | No |
| LoginFailed | System | Failed login attempt | User | User | Yes |
| UserSessionInvalidated | System | Logout, exit block or auto-lock | System | User | Yes |
| BulkImportExecuted | System | Import run after dry-run validation | Owner / Accountant | Import batch | Yes |
| DataExportGenerated | System | Export created | Owner | Export | Yes |
| BackupCompleted | System | Manual, scheduled or pre-import backup | System / Owner | Backup | Yes |
| RestoreExecuted | System | Restore from a backup | Owner | Backup | Yes |
| AnalyticsViewsRefreshed | System | Materialized views refreshed | System | Analytics view | No |
| PasswordResetRequested | System | User asks for a password reset | User | User | Yes |
| PasswordResetCompleted | System | User sets a new password with a reset token | User | User | Yes |
| UserPasswordResetByAdmin | System | Administrator sets a temporary password for a user | Owner | User | Yes |
| ManualUserLocked | System | Administrator locks a login; sessions end at once | Owner | User | Yes |
| ManualUserUnlocked | System | Administrator unlocks a login (an auto-locked staff login raises StaffUnlocked instead) | Owner | User | Yes |

M4. Rules for Extending the Catalog

- A new event is added here first, then referenced by Appendix N, notification templates and APIs.
- An event name is never reused for a different meaning; a retired event stays listed as retired.
- Entities named here must exist in Appendix L; statuses must come from Appendix K.

---

Appendix N — Audit Event Matrix v1.0

N1. Purpose

Appendix M lists the events that exist. This appendix decides, for each event that is audited, why it is audited, whether a reason is mandatory, who must authorize it, and which retention category its log belongs to.

N2. Rules and Columns

- Audit: Yes always audited; Conditional audited when the tenant's audit policy enables it (working default: enabled until a tenant switches it off); events not listed in N3 are not audited (see N4).
- Reason required: the actor must enter a reason; the action is refused without it. The reason is stored in the audit entry.
- Approval required: who must authorize the action before it takes effect. For an event that is itself the approver's decision (for example DiscountApproved), the approver is shown.
- Retention category: Operational, Financial, Platform or Support Access. Audit retention periods per category are still a pending business decision (Open Item #10); this matrix only assigns the category.
- Basis: why the event is audited — Money, State change, Override, Waiver, Approval, Lock, Access, Security, Data change.
- Audit entry content (all events): actor ID, timestamp, action summary, old value, new value, reason note. Entries are append-only and never edited or deleted.

N3. Matrix

N3.1 Admissions and Academic Sessions

| Event | Audit | Reason required | Approval required | Retention | Basis |
| LeadConverted | Yes | No | No | Operational | State change |
| CustomerCreated | Yes | No | No | Operational | Data change |
| CustomerTypeChanged | Yes | No | No | Operational | Data change |
| AdmissionCreated | Yes | No | No | Operational | State change |
| TokenReceived | Yes | No | No | Financial | Money |
| TokenExtended | Yes | Yes | Owner | Operational | Override |
| AdmissionConfirmed | Yes | No | Owner / Warden | Operational | Approval |
| AdmissionCancelled | Yes | Yes | Owner | Operational | State change |
| StudentCheckedIn | Yes | No | No | Operational | State change |
| VacateNoticeGiven | Yes | No | No | Operational | State change |
| StudentCheckedOut | Yes | No | Owner / Warden | Operational | Approval |
| BranchTransferCompleted | Yes | Yes | Owner | Operational | State change |
| AcademicSessionActivated | Yes | No | Owner | Operational | State change |
| AcademicSessionLocked | Yes | No | Owner | Operational | Lock |
| AcademicSessionReopened | Yes | Yes | Owner | Operational | Lock |
| AcademicSessionArchived | Yes | No | Owner | Operational | State change |
| StudentPromoted | Yes | No | Owner / Warden | Operational | State change |

N3.2 Property

| Event | Audit | Reason required | Approval required | Retention | Basis |
| PropertyStructureGenerated | Yes | No | Owner | Operational | Data change |
| BedReserved | Yes | No | No | Operational | State change |
| BedAllocated | Yes | No | No | Operational | State change |
| BedReleased | Yes | No | No | Operational | State change |
| BedHandoverPassed | Yes | No | Warden / Owner | Operational | Approval |
| BedDamageReported | Yes | No | No | Operational | State change |
| BedMaintenanceStarted | Yes | No | No | Operational | State change |
| BedMaintenanceCompleted | Yes | No | No | Operational | State change |
| RoomShifted | Yes | No | Warden / Owner | Operational | State change |
| RoomCapacityOverridden | Yes | Yes | Owner | Operational | Override |

N3.3 Attendance, Leave, Meals and Delivery

| Event | Audit | Reason required | Approval required | Retention | Basis |
| AttendanceCorrected | Conditional | Yes | No | Operational | Data change |
| ManualAttendanceRecorded | Conditional | No | No | Operational | Data change |
| LeaveApproved | Yes | No | Warden | Operational | Approval |
| LeaveRejected | Yes | Yes | Warden | Operational | Approval |
| EmergencyGatePassIssued | Yes | Yes | No | Operational | Override |
| LateReturnVerified | Conditional | No | Warden | Operational | State change |
| ExtraPlateApproved | Yes | Yes | Kitchen Incharge / Owner | Operational | Approval |
| DeliveryExceptionRecorded | Conditional | Yes | No | Operational | Data change |
| MealPlanChanged | Yes | No | No | Operational | State change |

N3.4 Inventory and Vendors

| Event | Audit | Reason required | Approval required | Retention | Basis |
| StockPurchased | Yes | No | No | Financial | Money |
| StockIssued | Conditional | No | No | Operational | Data change |
| StockConsumed | Conditional | No | No | Operational | Data change |
| StockAdjusted | Yes | Yes | No | Operational | Data change |
| StockTransferred | Yes | No | No | Operational | State change |
| StockReturned | Yes | No | No | Operational | State change |
| VendorPaymentMade | Yes | No | No | Financial | Money |

N3.5 Fees, Deposits and PDC

| Event | Audit | Reason required | Approval required | Retention | Basis |
| InstallmentGenerated | Yes | No | No | Financial | Money |
| PaymentReceived | Yes | No | No | Financial | Money |
| InstallmentPartiallyPaid | Yes | No | No | Financial | Money |
| DiscountRequested | Yes | Yes | No | Financial | Approval |
| DiscountApproved | Yes | Yes | Owner | Financial | Approval |
| DiscountRejected | Yes | Yes | Owner | Financial | Approval |
| PenaltyPosted | Yes | No | No | Financial | Money |
| PenaltyWaived | Yes | Yes | Owner | Financial | Waiver |
| SecurityDepositCollected | Yes | No | No | Financial | Money |
| DepositSettlementStarted | Yes | No | Owner / Accountant | Financial | Money |
| DepositRefunded | Yes | No | Owner / Accountant | Financial | Money |
| DepositClosed | Yes | No | No | Financial | State change |
| PdcReceived | Yes | No | No | Financial | Money |
| PdcDeposited | Yes | No | No | Financial | Money |
| PdcCleared | Yes | No | No | Financial | Money |
| PdcBounced | Yes | No | No | Financial | Money |
| ReplacementChequeLinked | Yes | No | Accountant / Owner | Financial | Money |

N3.6 Accounting

| Event | Audit | Reason required | Approval required | Retention | Basis |
| VoucherPosted | Yes | No | No | Financial | Money |
| VoucherCancelled | Yes | Yes | No | Financial | Money |
| VoucherReversed | Yes | Yes | No | Financial | Money |
| DayClosed | Yes | No | No | Financial | Lock |
| MonthClosed | Yes | No | Owner | Financial | Lock |
| YearClosed | Yes | No | Owner | Financial | Lock |
| PeriodReopened | Yes | Yes | Owner | Financial | Lock |
| OpeningBalanceImported | Yes | No | No | Financial | Data change |

N3.7 Incidents, Maintenance and Staff

| Event | Audit | Reason required | Approval required | Retention | Basis |
| IncidentReported | Yes | No | No | Operational | State change |
| IncidentDismissed | Yes | Yes | Owner / Warden | Operational | Approval |
| FinePosted | Yes | No | Owner | Financial | Money |
| FineWaived | Yes | Yes | Owner | Financial | Waiver |
| FineSettled | Yes | No | No | Financial | Money |
| TicketClosed | Conditional | No | No | Operational | State change |
| TicketReopened | Conditional | No | No | Operational | State change |
| StaffCreated | Yes | No | Owner | Operational | Security |
| StaffLeaveStarted | Conditional | No | No | Operational | State change |
| TemporaryHandoverAssigned | Yes | No | Owner | Operational | Security |
| TemporaryHandoverReverted | Yes | No | No | Operational | Security |
| StaffAutoLocked | Yes | No | No | Operational | Security |
| StaffUnlocked | Yes | Yes | Owner | Operational | Security |
| StaffExited | Yes | No | Owner | Operational | Security |
| StaffPermissionChanged | Yes | Yes | Owner | Operational | Security |
| IncidentReviewStarted | Yes | No | No | Operational | State change |
| IncidentClosed | Yes | No | No | Operational | State change |

N3.8 Approvals, Subscriptions and Support Access

| Event | Audit | Reason required | Approval required | Retention | Basis |
| ApprovalRequested | Yes | No | No | Operational | Approval |
| ApprovalUnderReview | Yes | No | No | Operational | Approval |
| ApprovalGranted | Yes | No | Owner / Delegate | Operational | Approval |
| ApprovalRejected | Yes | Yes | Owner / Delegate | Operational | Approval |
| TenantCreated | Yes | No | No | Platform | State change |
| SubscriptionActivated | Yes | No | No | Platform | State change |
| SubscriptionExpiryChanged | Yes | No | No | Platform | Data change |
| SubscriptionInvoiceGenerated | Yes | No | No | Platform | Money |
| SubscriptionExpired | Yes | No | No | Platform | State change |
| PlanChanged | Yes | No | No | Platform | State change |
| TenantSuspended | Yes | Yes | No | Platform | State change |
| TenantReactivated | Yes | Yes | No | Platform | State change |
| BusinessModeChanged | Yes | No | Owner | Platform | Data change |
| SupportAccessRequested | Yes | Yes | No | Support Access | Access |
| SupportAccessApproved | Yes | No | Owner | Support Access | Access |
| SupportAccessRejected | Yes | Yes | Owner | Support Access | Access |
| SupportAccessExpired | Yes | No | No | Support Access | Access |
| SupportAccessClosed | Yes | No | No | Support Access | Access |
| SupportDataAccessed | Yes | No (inherited from the request) | An approved grant is required | Support Access | Access |

Support Access entries are written to the Platform Audit Log only and are never visible to tenant users. Every read made under an active support grant is logged as SupportDataAccessed, with the grant id, the resource and the number of records returned, never the data itself.

N3.9 Audit and System

| Event | Audit | Reason required | Approval required | Retention | Basis |
| AuditLogExported | Yes | No | Owner | Operational | Access |
| LoginFailed | Yes | No | No | Operational | Security |
| UserSessionInvalidated | Yes | No | No | Operational | Security |
| BulkImportExecuted | Yes | No | Owner / Accountant | Operational | Data change |
| DataExportGenerated | Yes | No | Owner | Operational | Access |
| BackupCompleted | Yes | No | No | Operational | Data change |
| RestoreExecuted | Yes | Yes | Owner | Operational | Override |
| PasswordResetRequested | Yes | No | No | Operational | Security |
| PasswordResetCompleted | Yes | No | No | Operational | Security |
| UserPasswordResetByAdmin | Yes | No | Owner | Operational | Security |
| ManualUserLocked | Yes | Yes | Owner | Operational | Security |
| ManualUserUnlocked | Yes | Yes | Owner | Operational | Security |

N4. Events Not Audited

These events are routine, high-volume or purely informational and write no audit entry: LeadCreated, LeadFollowUpLogged, LeadLost, TokenExpired, AdmissionArchived, BedBookingConflictRejected, AttendanceMarked, LateArrivalRecorded, LeaveRequested, StudentMarkedOut, StudentReturned, EarlyReturnRecorded, LeaveOverdue, MealEligibilityGenerated, MealAutoExcluded, MealReactivated, MealServed, MealMissed, KitchenCutoffPassed, ContainerDelivered, ContainerReturned, LowStockAlertRaised, InstallmentOverdue, TicketOpened, TicketAssigned, TicketWorkStarted, StaffAttendanceMarked, OwnerAbsenceAlertRaised, VisitorEntered, VisitorExited, VisitorOverstayAlertRaised, TaskCreated, TaskAssigned, TaskCompleted, TaskCancelled, NotificationQueued, NotificationSent, NotificationDelivered, NotificationFailed, NotificationRead, AuditLogViewed, UserLoggedIn, AnalyticsViewsRefreshed.

N5. Checks Before Build

- Every Yes event in Appendix M appears in N3 with a retention category; every event in N4 is No in Appendix M.
- Each approval and reason rule here matches the override matrix (M1.2) and the Owner-only rules in Appendix C of the original PRD.
- Retention periods per category and the default for Conditional events are confirmed with the business before launch (Open Item #10).

---

Appendix O — Non-Functional Requirements v1.0

O1. Purpose and Approach

This appendix has two parts. O2 Mandatory Requirements are rules that do not change with scale. O3 Capacity Targets are numbers that depend on how many tenants and students the platform serves; they are working proposals, not final decisions, because 100 students and 100 hostels need different sizing.

Each requirement has an ID so tests, tickets and reviews can refer to it. The source column points to the PRD section it comes from.

O2. Mandatory Requirements

O2.1 Security

| ID | Requirement | Source |
| NFR-SEC-01 | Every API is authenticated with JWT (access and refresh token); no anonymous endpoint except login and refresh | C5 |
| NFR-SEC-02 | Role-based access control is enforced on the server for every action; hiding a button in the UI is never the control | M1, D2 |
| NFR-SEC-03 | Every request carries tenant context (tenant, user, role) that the server validates against the token | C5 |
| NFR-SEC-04 | Staff marked Exited, or auto-locked, lose all sessions immediately; only the Owner can unlock | M5.2 |
| NFR-SEC-05 | Sensitive personal data (mobile numbers, document references) is masked by default in support views | A4 |
| NFR-SEC-06 | Documents in the vault are stored outside the database, access-controlled, with versions and expiry dates | M3.1, I3 |
| NFR-SEC-07 | Secrets and keys are kept outside source code and rotated on a defined schedule | Added at v1.0 |

O2.2 Tenant Isolation and Privacy

| ID | Requirement | Source |
| NFR-TEN-01 | All tenant data is isolated by tenant_id; row-level security is enabled and forced on every tenant-scoped table | C1 |
| NFR-TEN-02 | A query that returns another tenant's data is a critical defect | C1 |
| NFR-TEN-03 | Reporting and analytics queries, including materialized views, always filter by tenant, because row-level security does not apply to them | C1 |
| NFR-TEN-04 | Super Admin access to tenant data is limited to the modes MASKED, FULL and APPROVAL, with a recorded reason, and is logged only in the Platform Audit Log | A4 |
| NFR-TEN-05 | Floor-scoped and branch-scoped users see only their assigned scope | M2.1 |

O2.3 Data Integrity and Governance

| ID | Requirement | Source |
| NFR-DAT-01 | No hard delete anywhere; records move to Void, Cancelled or Reversed with a reason | M6, C2 |
| NFR-DAT-02 | Every voucher balances: total debit equals total credit | C6 |
| NFR-DAT-03 | Closed periods (day, month, year) cannot be edited; reopening is Owner only with a reason | M1.3, C3 |
| NFR-DAT-04 | Tenant-scoped unique constraints (customer code, username, role code, voucher number) are enforced by the database, not only by the application | C1 |
| NFR-DAT-05 | Concurrent changes never silently overwrite each other: first save wins for beds, and records carry a row version for optimistic concurrency | M2.3, C6 |
| NFR-DAT-06 | Status and type values follow Appendix K only | Appendix K |
| NFR-DAT-07 | Mode switches and branch transfers keep all history and ledgers | A2, M5.4 |

O2.4 Audit

| ID | Requirement | Source |
| NFR-AUD-01 | Audit logs are append-only; no update or delete is possible, including for administrators | M6 |
| NFR-AUD-02 | Every event marked Yes in Appendix N writes an audit entry in the same transaction as the change, so a change without its audit entry cannot be saved | Appendix N |
| NFR-AUD-03 | An audit entry holds actor, timestamp, action summary, old value, new value and reason | M6 |
| NFR-AUD-04 | Support-access entries are stored apart from tenant audit logs and are invisible to tenant users | A4 |
| NFR-AUD-05 | Audit retention follows the category assigned in Appendix N; the periods are a pending business decision | Open Item #10 |

O2.5 Backup, Recovery and Continuity

| ID | Requirement | Source |
| NFR-BCK-01 | Backups are supported as manual, scheduled, and before every major import | D9 |
| NFR-BCK-02 | A documented restore process exists; restore is Owner only, with a reason, an audit entry and a logged restore point | D9 |
| NFR-BCK-03 | Every backup is validated by a test restore; recovery validation and drills are recorded | E9 |
| NFR-BCK-04 | Backup health, restore history and open risks are visible on the business continuity dashboard | E9 |
| NFR-BCK-05 | Attendance can be recorded manually when the network or hardware fails, and syncs afterwards | M4.1 |

O2.6 Compliance and Data Portability

| ID | Requirement | Source |
| NFR-CMP-01 | A tenant can export its student records, attendance, accounting, fees, audit logs and document metadata in standard formats | E7 |
| NFR-CMP-02 | Consent records keep accepted-by, date, version and expiry | E6 |
| NFR-CMP-03 | Bulk imports offer a dry-run that validates duplicates, missing fields and formats before anything is saved | E7 |
| NFR-CMP-04 | Financial exports and P&L are restricted to the Owner or explicitly permitted roles | M1.3 |

O2.7 Usability and Operations

| ID | Requirement | Source |
| NFR-USE-01 | Every screen works on desktop and mobile; Warden, Runner and Parent screens are designed mobile-first | D3 |
| NFR-USE-02 | Core daily actions (attendance, gate pass, bed selection) need the fewest clicks possible | D3 |
| NFR-USE-03 | Notifications go through one engine with templates and recorded delivery status | M4.4 |
| NFR-USE-04 | Interface text supports the languages the institution needs (at least English and Hindi or Marathi, to be confirmed) | Added at v1.0 |
| NFR-USE-05 | A module counts as complete only when it meets the Definition of Done in D4 | D4 |

O3. Capacity Targets (Working Proposals)

None of these is a final decision (Open Item #12). Each is confirmed or changed before the commercial launch, and the pilot at Maa Chhatralaya (about 100 to 108 students, one branch) provides the first real measurements.

| Area | Metric | Working proposal | Basis |
| Performance | API response time | 95% of requests under 2 seconds | Proposed |
| Availability | Service availability | 99.5% per month | Proposed |
| Scalability | Single hostel | Supported | Required by Phase 2 |
| Scalability | Multi-branch tenant | Supported | Required by Phase 3 |
| Scalability | Multi-tenant SaaS | Supported | Required by the SaaS plans |
| Concurrency | Users at the same time per tenant | 100 | Proposed |
| Dashboard | Owner dashboard load | Under 3 seconds, served from materialized views | Drafter's addition |
| Recovery | Maximum data loss (RPO) | 24 hours | Drafter's addition, to confirm |
| Recovery | Time to restore service (RTO) | 8 hours | Drafter's addition, to confirm |
| Backup | Scheduled backup frequency | Daily, plus before every major import | Drafter's addition; the import rule comes from D9 |
| Data | Backup retention period | To be decided | Depends on cost and legal advice |
| Data | Audit retention period | To be decided | Open Item #10 |

O4. How Each Requirement Is Verified

| Area | Verification |
| Security and tenant isolation | Automated cross-tenant access tests on every release; role-by-role permission tests |
| Data integrity | Database constraint tests; voucher balance tests; closed-period edit tests |
| Audit | Tests that a Yes event always leaves an entry and that no update or delete on audit data succeeds |
| Backup and recovery | Scheduled test restores with a recorded result; at least one recovery drill before launch |
| Performance and concurrency | Load test at the proposed targets before the pilot goes live and again before commercial launch |
| Usability | User acceptance testing by Owner, Warden, Kitchen and Parent users on desktop and mobile |

O5. Decisions Still Needed

- Confirm or change each working proposal in O3 after the pilot measurements.
- Decide backup retention and audit retention periods.
- Confirm the interface languages (NFR-USE-04).
- Decide how plan limits (Basic, Pro, Enterprise) map to capacity, for example users or students per tenant.

---

Document Status & Next Documents

PRD status: FROZEN, Version 1.0. Five decisions remain open (#10 audit retention periods, #12 capacity targets, #13 the accounting recognition policy, which needs the chartered accountant, #14 the number of days of the subscription grace and read-only periods, and #15 the inventory costing policy); #13 must be decided before the accounting build, and none of them blocks the specification.

Feature discovery is complete; the specification set is:

| Document | Status | Purpose |
| PRD v1.0 | ✅ Frozen | Master Product Specification |
| Appendix K | ✅ Complete | Master Enumerations |
| Appendix L | ✅ Complete | Data Dictionary |
| Appendix M | ✅ Complete | Event Catalog |
| Appendix N | ✅ Complete | Audit Event Matrix |
| Appendix O | ✅ Complete | Non-Functional Requirements |

Documentation Baseline Status

Master Product Specification v1.0 is complete and frozen.

Remaining business decisions:

- 🟡 Open Item #10 — Audit retention periods.
- 🟡 Open Item #12 — Capacity target validation, after the pilot and load testing.

🟡 Open Item #13: accounting recognition policy (a chartered accountant's decision, required before the accounting build). Items #10, #12, #14 and #15 do not block implementation; #14 is decided before the first tenant on a paid plan, and #15 before the inventory cost posting is built.

Final Status Record

| Item | Status |
| Master Product Specification | Version 1.0, FROZEN |
| Documentation baseline | Complete |
| Blocking issues | None |
| Pending business decisions | #10 Audit retention; #12 Capacity validation; #13 Accounting recognition policy (chartered accountant); #14 Subscription grace and read-only days; #15 Inventory costing policy |
| Next documents | Database Design Specification v1.0 (frozen, separate document), then Application Architecture Specification |

Amendment 1 (December 2026)

Closed while writing the API Specification. It changes the PRD appendices and the DDS only where a gap was found; nothing else in the frozen baseline changes.

| Item | Change |
| Password reset | New DDS table password_reset_tokens (DDS 7.1.20) |
| Leave status | Two layers: leave_approval_status_enum (Requested, Approved, Rejected, Cancelled) and leave_status_enum (Active, Out, EarlyReturn, Returned, Overdue), which is empty until the request is Approved |
| Payment mode | New payment_mode_enum (Cash, BankTransfer, Upi, Cheque, Card); new column vouchers.payment_mode |
| Late return | New branch_settings.evening_return_cutoff_time |
| System ledgers | New system_ledger_role_enum, new column ledgers.system_role, and the built-in system ledgers (DDS 7.1.21) |
| Events | Appendix M and N gain PasswordResetRequested, PasswordResetCompleted, UserPasswordResetByAdmin, ManualUserLocked, ManualUserUnlocked |
| Accounting recognition | Escalated as Open Item #13 |
| Enum count | Appendix K part 2 now lists 34 enums |

Amendment 2 (December 2026)

Closed while writing the API Specification, Sections 13 and 14. It changes the PRD appendices and the DDS only where a gap was found.

| Item | Change |
| Support data reads | New event SupportDataAccessed in Appendix M and N (audit Yes, retention Support Access, reason inherited from the request, an approved grant required) |
| Support request timing | New DDS columns support_access_requests.requested_minutes and approval_deadline_at; expires_at is the grant's end time |
| Subscription expiry | New DDS columns subscription_plans.grace_days and read_only_days (default 0, which blocks at expiry); the days themselves are Open Item #14 |
| Subscription invoices | Left as number, date and amount; the contents (GST, lines) belong to Open Item #13 |

Amendment 3 (December 2026)

Closed while writing the API Specification, Section 5 (visitors and incidents).

| Item | Change |
| Incident lifecycle events | IncidentReviewStarted and IncidentClosed added to Appendix M and N (audit Yes, retention Operational), so every incident transition has an event |
| Assets and default fine rules | Not an architecture blocker. Recorded in the DDS as a future design consideration (assets, asset_tags, default_fine_rules); until then the Warden types the suggested fine |

Amendment 4 (December 2026)

Closed while writing the API Specification, Section 6 (meals, delivery and inventory).

| Item | Change |
| Meal plan changes | New event MealPlanChanged in Appendix M and N (audit Yes, retention Operational) |
| Meal state machine | New transition Missed to Reactivated when an extra plate is approved after the cut-off (PRD C2 row 4) |
| Education details | New customers columns education_institution_name, education_level (education_level_enum: School, College, Coaching, Other) and class_or_batch; no new table |
| Container counts | New container_deliveries columns delivered_quantity and returned_quantity; container_count is the expected quantity |
| System ledgers | system_ledger_role_enum gains StockInHand, RationExpense and VendorPayable; the Appendix K part 2 enum count is now 35 |
| Inventory costing | stock_items.average_cost_amount added; the method is Open Item #15 (recommended: weighted average) |

Amendment 5 (December 2026)

Business decision approved by Raj, Product Owner (2026-12-17). Documentation only: the new functionality is NOT IMPLEMENTED.

| Item | Change |
| Plan name | The all-four-slot plan formerly called "Stay Plan" is named Full Day Meal (Breakfast, Lunch, Evening Snacks, Dinner). It is a plan, not a fifth slot; meal_slot_enum is unchanged |
| Service categories | Full Hostel (accommodation + student-selected Meal Plan), Only Stay (accommodation without meals) and Only Food (Meal Plan without accommodation), defined in Appendix K |
| Pricing | Meal prices are separate from accommodation prices |
| Business modes | Unchanged. The Only Hostel tenant mode is not the Only Stay category |

Amendment 6 (December 2026)

Business decision approved by Raj, Product Owner (2026-12-17). Documentation only: the functionality is NOT IMPLEMENTED. Amendment 5 is unchanged.

| Item | Change |
| Plan control | The Hostel Owner controls the available Meal Plans and may create custom combinations of the four meal slots (Appendix K) |
| Pricing | The Owner determines each plan's price: Hostel-level default with Branch-level override |
| Lifecycle | Plans may be activated or deactivated |
| History | Historical student pricing is preserved |
| Authorization | Permission-first |

Amendment 7 (December 2026)

Business decision approved by Raj, Product Owner (2026-12-17). Documentation only: the functionality is NOT IMPLEMENTED. Amendments 5 and 6 are unchanged.

| Item | Change |
| Plan scope | Each Hostel manages its own Meal Plans (Appendix K) |
| Owner control | Available plans, meal combinations, default prices, activation and deactivation |
| Branch control | Price override and local plan availability, within its own Hostel only |
| History | Historical student fees are preserved |
| Isolation | Permission-first authorization with Tenant and Hostel isolation |

Amendment 8 (December 2026)

Documentation alignment with the hierarchy already approved in DECISIONS_LOG and described in backend/ARCHITECTURE.md. No new business rule. Amendments 5, 6 and 7 stand.

| Item | Change |
| Hierarchy | Tenant → Hostel → Branch → Building/Wing (optional) → Floor (optional) → Flat/Unit (optional) → Room → Bed; updated in M2 scope, the ERD, the entity catalogue and resolved item 8 |
| Hostel entity | Added to the ERD and entity catalogue |
| Implementation | Hostel, Branch ownership and optional Wing and Floor exist in the backend (applied to Development). Meal Plans, their Hostel ownership and Branch overrides are NOT IMPLEMENTED |
| Not aligned here | Building, Flat and gender-lock structures, and the DDS floor and room keys that require a parent, still differ from the implemented optional Wing/Floor model |

Amendment 9 (December 2026)

Business decision approved by Raj, Product Owner (2026-12-17). Documentation only: the functionality is NOT IMPLEMENTED. Amendments 5 to 8 stand.

| Item | Change |
| Plan creation | Only Hostel-level authorized users; a Branch cannot create Meal Plans (Appendix K) |
| Meal combinations | A Branch cannot modify them |
| Branch control | Local price override and local availability |
| History | Historical student pricing is preserved |
| Authorization | Permission-first, with Tenant and Hostel isolation |

Amendment 10 (December 2026)

Business decision approved by Raj, Product Owner (2026-12-17). Documentation only: the functionality is NOT IMPLEMENTED. Amendments 5 to 9 stand.

| Item | Change |
| Hostel deactivation | No Branch can reactivate or offer a plan the Hostel has deactivated (Appendix K) |
| Branch deactivation | A Branch can locally deactivate an active Hostel plan |
| Enrolled students | They retain their agreed meals and fees |
| New selection | Deactivated plans cannot be selected for new admissions or subscriptions |
| History | Historical pricing and agreements are preserved |
| Authorization | Permission-first, with Tenant, Hostel and Branch isolation |

Amendment 11 (December 2026)

Business decision approved by Raj, Product Owner (2026-12-17). Documentation only: the functionality is NOT IMPLEMENTED. Amendments 5 to 10 stand.

| Item | Change |
| Combination change | Creates a new version of an active plan (Appendix K) |
| Existing students | Retain their originally agreed meals and fees; agreements are never modified automatically |
| New students | Receive the new version |
| History | All versions are preserved |
| Isolation | Tenant, Hostel and Branch |

Amendment 12 (December 2026)

Business decision approved by Raj, Product Owner (2026-12-19). Documentation only: the functionality is NOT IMPLEMENTED. Amendments 5 to 11 stand.

| Item | Change |
| Registration and Admission | Separate steps. Registration creates the person record and never occupies a bed or counts for hostel attendance; Admission places the person in an available bed for a stay |
| Re-admission | Keeps the same person, Customer Code and history. Each re-admission is a new agreement with the current plan and current pricing; earlier agreements and prices are never modified |
| Bed rule | One active student per bed; only available beds are offered and the server re-checks at admission |
| Duplicate mobile or email | Warn; never block automatically |
| Legacy data | Not assumed valid; never repaired automatically |

Amendment 13 (December 2026)

Business decision approved by Raj, Product Owner (2026-12-19). Documentation only: the functionality is NOT IMPLEMENTED. Amendment 5 (service categories) stands.

| Item | Change |
| Only Food | Served without a Hostel Admission and without a bed |
| Sale model | Subscription |
| Payments | Advance and partial payments are allowed |
| Security Deposit | Optional and, when taken, refundable |
| Still undecided | Meal prices, billing period, business modes that offer it, leave or missed-meal effect on fees |

Amendment 14 (December 2026)

Business decisions approved by Raj, Product Owner (2026-12-19). Documentation only; NOT IMPLEMENTED unless stated. Amendments 5 to 13 stand.

| Item | Change |
| Roles | SUPER_ADMIN is for the platform team only; the customer's Business Owner is ADMIN (confirms the 2026-12-18 Platform and Business Administrator decision) |
| Support access | Platform-team access to customer data requires authorization, a reason and an audit record |
| Existing access | Not removed abruptly; role gates stay until a permission-first replacement is verified and approved |
| Student permissions | Permission-first: `student.view` (implemented, list only), `student.detail`, `student.contact.view`, `student.create`; contact data is protected. Admission permission, role grants and contact editing await design approval |
| Staff scope | Enforcement waits until the legacy scope mapping is verified |
| Themes | Light, Dark and System; default System |

Amendment 15 (December 2026) - PROPOSED, NOT APPROVED

Proposal recorded by Raj's team (2026-12-19). Not a decision; design approval is pending. NOT IMPLEMENTED.

| Item | Proposal |
| Central attendance engine | Configurable methods: QR, Barcode, RFID, Face, Fingerprint and manual, plus Entry/Exit tracking (refines the sources already listed for attendance) |
| Meal Service Tracking | Independent tracking for Breakfast, Lunch, Snacks and Dinner with eligibility, duplicate-service prevention, manual confirmation, a dashboard, audit and a future hardware integration point |
| Separation | Meal receipt, actual consumption and hostel attendance remain separate records; none updates another automatically |
