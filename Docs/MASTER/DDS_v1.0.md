Database Design Specification (DDS) v1.0

Maa Chhatralaya Management Software (SaaS-ready). This document turns the frozen PRD v1.0 into PostgreSQL table definitions: columns, keys, constraints, indexes, row-level security scope, business rules and retention. Every entity in Appendix L has exactly one table here. Status: frozen, Version 1.0, with Amendments 1 to 4 (see 7.4).

| Item | Value |
| Source documents | PRD v1.0 with Appendix K (Enumerations), L (Data Dictionary), M (Event Catalog), N (Audit Event Matrix), O (Non-Functional Requirements) |
| Database | PostgreSQL |
| Pending business decisions | #10 audit retention periods, #12 capacity targets. Retention periods below are marked pending until #10 is closed |
| Next document | Application Architecture Specification |

Contents

1. Core Rules
2. Core Tables: tenants, branches, buildings, floors, flats, rooms, beds, customers, guardians, admissions, academic_sessions
3. Operational Tables: attendance_logs, leave_requests, meal_eligibility, container_deliveries, visitors, incidents, maintenance_tickets
4. Financial Tables: fee_installments, security_deposits, pdc_register, vouchers, voucher_entries, ledgers, account_heads
5. Governance Tables: audit_logs, support_access_requests, approval_requests, tasks, notifications
6. SaaS Tables: subscription_plans, tenant_subscriptions, usage_metrics
7. Supporting Tables, Frozen Enums and Locked Decisions: users, system_roles, staff, vendors, period_locks, leads, document_vault, stock_items, stock_transactions, meal_plans, consents, user_sessions, bed_shift_history, discount_requests, branch_settings, outbox_messages, number_sequences, idempotency_keys, tenant_settings, password_reset_tokens, system ledgers, the enum list, the architecture decisions, differences from the PRD, future design considerations

---

1. Core Rules

1.1 Naming Rules

| Object | Rule | Example |
| Table | Plural, snake_case in PostgreSQL; PascalCase in documents (Appendix L1) | Customers / customers |
| Uncountable or register names | Keep the Appendix L name in snake_case | meal_eligibility, pdc_register |
| Column | snake_case | customer_code |
| Primary key | id | id |
| Foreign key column | Singular referenced table + _id | customer_id |
| Boolean | is_ prefix | is_active |
| Timestamp | _at suffix, timestamptz, stored in UTC | created_at |
| Business date | _date suffix, date | due_date |
| Money | _amount suffix, numeric(18,2) | fee_amount |
| Enum type | <name>_enum, values exactly as Appendix K | bed_state_enum |
| Primary key constraint | pk_<table> | pk_beds |
| Foreign key constraint | fk_<table>_<referenced> | fk_beds_rooms |
| Unique constraint or index | uq_<table>_<columns> | uq_beds_room_bed_code |
| Index | ix_<table>_<columns> | ix_beds_branch_state |
| Check constraint | ck_<table>_<rule> | ck_rooms_capacity_positive |

1.2 Table Classes

Each table below states its class. The class decides which standard columns it carries.

| Class | Meaning | Standard columns |
| Standard | Normal business record, updated in place with a row version | All columns in 1.3 |
| Append-only | Rows are only inserted, never updated or deleted | id, tenant_id, created_at, created_by |
| Platform | Belongs to the platform, not to one tenant | id, audit columns, row_version; no tenant_id unless stated |

1.3 Standard Columns

Every Standard table has these columns, so they are not repeated in the table specifications.

| Column | Type | Null | Rule |
| id | bigint identity | No | Primary key |
| tenant_id | bigint | No | References tenants(id); drives row-level security |
| created_at | timestamptz | No | Default now() |
| created_by | bigint | Yes | References users(id); null only for system-created rows |
| updated_at | timestamptz | Yes | Set on every update |
| updated_by | bigint | Yes | References users(id) |
| is_active | boolean | No | Default true |
| row_version | bigint | No | Default 1; see 1.8 |
| deleted_at | timestamptz | Yes | Soft delete marker; see 1.7 |
| deleted_by | bigint | Yes | References users(id) |

Branch-scoped tables also carry branch_id bigint not null, referencing branches(id). It is repeated on child tables so staff scoped to a branch or floor can be filtered without joins; a trigger checks it equals the parent's branch_id.

1.4 Primary Keys

- Every table has id bigint generated always as identity as its primary key.
- Business codes (customer code, voucher number) are separate columns with unique constraints, never the primary key.
- Every tenant-scoped table also has UNIQUE (tenant_id, id) so child tables can reference parent and tenant together (see 1.5).

1.5 Foreign Keys

- Every relationship is a declared foreign key; none is left to the application alone.
- Default action is ON DELETE RESTRICT, because records are never hard-deleted. The one exception is beds.current_occupant_id, which is ON DELETE SET NULL (PRD C1).
- Between two tenant-scoped tables the foreign key is composite, (tenant_id, parent_id) referencing (tenant_id, id), so a row can never point at another tenant's row.
- Every foreign key column is indexed.

1.6 Tenant Columns and Row-Level Security

- All tenant-scoped tables have tenant_id bigint not null.
- Row-level security is enabled and forced on every tenant-scoped table (ENABLE and FORCE ROW LEVEL SECURITY). The standard policy is tenant_id = current_setting('app.tenant_id')::bigint, set once per request from the validated token.
- tenants uses policy rls_tenants_self_isolation on id. support_access_requests uses rls_support_access_requests_platform_only.
- Branch and floor scoping is applied by the application on top of tenant isolation.
- Materialized views and reports do not inherit row-level security; every query on them filters by tenant_id (NFR-TEN-03).

1.7 Soft Delete Rules

- No row is ever physically deleted by the application. The application database role has no DELETE privilege on business tables.
- Financial and governed records (vouchers, receipts, installments, deposits, PDCs, fines) change status to Cancelled, Reversed, Void or Waived with a reason. They do not use deleted_at.
- Other records may set deleted_at and deleted_by to hide a record created by mistake; normal queries filter deleted_at IS NULL.
- Code columns that must never be reused (customer_code) have full unique constraints, not partial ones, so a soft-deleted code stays reserved.

1.8 Concurrency Columns

- row_version starts at 1 and is incremented by a trigger on every update.
- Updates carry the version they read; zero rows updated means a conflict and the user is told to reload.
- Bed booking uses the same rule, which gives first-save-wins: the second operator's update finds the version changed.

1.9 Audit Rules

- A change to a table with audited events (Appendix N) writes its audit_logs row in the same transaction.
- audit_logs and other append-only tables have UPDATE and DELETE revoked and a trigger that rejects both.

1.10 Data Types

| Use | Type |
| Identifiers | bigint |
| Status and type values | PostgreSQL enum from Appendix K |
| Short text | varchar(n) with the stated length |
| Long text | text |
| Money | numeric(18,2), never floating point |
| Dates and times | date, timestamptz (UTC) |
| Structured payloads | jsonb |

1.11 How to Read a Table Specification

Each table lists: class, purpose, table-specific columns, primary key, foreign keys, unique constraints, indexes, row-level security scope, business rules and retention. Retention names the category from Appendix N (Operational, Financial, Platform, Support Access); the period is pending decision #10.

---

2. Core Tables

2.1 tenants

Class: Platform. Purpose: one subscribing organisation; the root of all data isolation. Entity: Tenant.

| Column | Type | Null | Notes |
| id | bigint identity | No | This id is the tenant id used as tenant_id everywhere |
| tenant_code | varchar(30) | No | Short code used on the login screen |
| tenant_name | varchar(200) | No |  |
| business_mode | business_mode_enum | No | OnlyHostel, OnlyMess or Combined |
| tenant_status | tenant_status_enum | No | Active or Suspended (enum to add, see 7.2) |
| default_privacy_mode | privacy_mode_enum | No | Default MASKED |
| created_at, created_by, updated_at, updated_by, row_version | standard |  |  |

- Primary key: id.
- Foreign keys: none.
- Unique: tenant_code.
- Indexes: unique index above only.
- RLS scope: policy rls_tenants_self_isolation on id; tenant users see only their own row.
- Business rules: changing business_mode never deletes data; only Super Admin changes tenant_status; a tenant is suspended, never deleted.
- Retention: Platform; kept for the life of the contract. Archival after contract end is pending #10.

2.1a hostels (Amendment 8)

Class: Standard. Purpose: parent organisational unit within a tenant; owns branches. Entity: Hostel. Hierarchy: Tenant → Hostel → Branch. Implemented in the backend as table "Hostels"; this entry follows the naming of this document.

| Column | Type | Null | Notes |
| hostel_code | varchar(45) | No |  |
| hostel_name | varchar(200) | No | Unique per tenant after trimming, collapsing whitespace and ignoring case; inactive hostels count |
| address | varchar(500) | No |  |
| time_zone | varchar(64) | No | IANA name; default Asia/Kolkata; used to derive business dates (Amendment 12). Implemented as "Hostels"."TimeZone" |
| is_active | boolean | No | Default true |

- Primary key: id.
- Foreign keys: tenant_id → tenants(id).
- Unique: (tenant_id, hostel_code), normalised hostel name per tenant, (tenant_id, id).
- RLS scope: tenant.
- Business rules: each hostel has one Main Branch; deactivating a hostel deactivates its branches, and is blocked while any of them has active wings or floors.
- Retention: Operational; historical data is preserved.

2.2 branches

Class: Standard. Purpose: one physical location of a tenant; the unit for transfer, voucher numbering and reporting. Entity: Branch.

| Column | Type | Null | Notes |
| hostel_id | bigint | No | Owning hostel (Amendment 8). The implemented column is still nullable until every environment maps its existing branches |
| branch_code | varchar(30) | No |  |
| branch_name | varchar(200) | No |  |
| address | varchar(500) | Yes |  |
| city | varchar(100) | Yes |  |
| state | varchar(100) | Yes |  |
| contact_number | varchar(20) | Yes |  |
| is_flat_mode_enabled | boolean | No | Default false; true for Maa Chhatralaya (PRD M2.1). Structural branch-level setting; the other settings are in branch_settings (7.1.15) |

- Primary key: id.
- Foreign keys: tenant_id → tenants(id); (tenant_id, hostel_id) → hostels(tenant_id, id) (Amendment 8).
- Unique: (tenant_id, branch_code), (tenant_id, id).
- Indexes: (tenant_id), (tenant_id, hostel_id).
- RLS scope: tenant.
- Business rules: every tenant has at least one branch; branch is mandatory in the hierarchy; voucher numbers are unique per tenant and branch.
- Retention: Operational; kept for the life of the tenant.

2.3 buildings

Class: Standard, branch-scoped. Purpose: a building or wing. Entity: Building.

| Column | Type | Null | Notes |
| building_code | varchar(30) | No |  |
| building_name | varchar(200) | No |  |
| gender_lock | gender_lock_enum | Yes | Boys or Girls; null means no lock at this level |

- Primary key: id.
- Foreign keys: branch_id → branches.
- Unique: (branch_id, building_code), (tenant_id, id).
- Indexes: (branch_id).
- RLS scope: tenant; branch filtered by the application.
- Business rules: a lock set here cannot be contradicted by a floor or room below it; the lock stays in force whether beds are occupied or vacant.
- Retention: Operational; life of the tenant.

2.4 floors

Class: Standard, branch-scoped. Purpose: one floor; scope boundary for floor-limited staff. Entity: Floor.

| Column | Type | Null | Notes |
| floor_number | smallint | No | Ground floor is 0 |
| floor_name | varchar(100) | Yes |  |
| gender_lock | gender_lock_enum | Yes | Must not contradict the building lock |

- Primary key: id.
- Foreign keys: building_id → buildings, branch_id → branches.
- Unique: (building_id, floor_number), (tenant_id, id).
- Indexes: (building_id), (branch_id).
- RLS scope: tenant; branch and floor scope applied by the application (Assistant Warden sees assigned floors only).
- Business rules: same gender-lock rule as buildings.
- Retention: Operational; life of the tenant.

2.5 flats

Class: Standard, branch-scoped. Purpose: optional unit grouping rooms on a floor. Entity: Flat.

| Column | Type | Null | Notes |
| flat_number | varchar(30) | No |  |

- Primary key: id.
- Foreign keys: floor_id → floors, branch_id → branches.
- Unique: (floor_id, flat_number), (tenant_id, id).
- Indexes: (floor_id).
- RLS scope: tenant.
- Business rules: rows exist only when the branch has is_flat_mode_enabled = true; with flat mode off, rooms hang directly under floors.
- Retention: Operational; life of the tenant.

2.6 rooms

Class: Standard, branch-scoped. Purpose: a lettable room with capacity and tags. Entity: Room.

| Column | Type | Null | Notes |
| floor_id | bigint | No |  |
| flat_id | bigint | Yes | Null when flat mode is off (resolves Open Item #3) |
| room_number | varchar(30) | No |  |
| capacity | smallint | No | Number of beds allowed |
| is_ac | boolean | No | AC or Non-AC tag |
| gender_lock | gender_lock_enum | Yes |  |
| rent_amount | numeric(18,2) | Yes | Room or seater-wise rent where used |

- Primary key: id.
- Foreign keys: floor_id → floors, flat_id → flats, branch_id → branches.
- Unique: (branch_id, room_number), (tenant_id, id).
- Checks: capacity > 0; if flat_id is set, that flat belongs to the same floor.
- Indexes: (floor_id), (flat_id).
- RLS scope: tenant.
- Business rules: the number of non-deleted beds in a room never exceeds capacity unless an Owner override is audited (event RoomCapacityOverridden).
- Retention: Operational; life of the tenant.

2.7 beds

Class: Standard, branch-scoped. Purpose: the smallest allocatable unit and the source of the live bed map. Entity: Bed.

| Column | Type | Null | Notes |
| room_id | bigint | No |  |
| bed_code | varchar(30) | No |  |
| bed_type | bed_type_enum | No | Single, BunkUpper or BunkLower (enum to add, see 7.2) |
| bed_state | bed_state_enum | No | Default Available; colors are a UI matter |
| current_occupant_id | bigint | Yes | The customer in the bed |

- Primary key: id.
- Foreign keys: room_id → rooms; branch_id → branches; current_occupant_id → customers(id) ON DELETE SET NULL.
- Unique: (room_id, bed_code), (tenant_id, id); partial unique on current_occupant_id where not null, so one customer holds one bed.
- Indexes: (branch_id, bed_state) for the live map; (room_id).
- RLS scope: tenant.
- Business rules: state changes follow the bed lifecycle (PRD C2 row 1); Blue to Available only after an approved handover; concurrent booking is first-save-wins through row_version.
- Retention: Operational; life of the tenant.

2.8 customers

Class: Standard. Purpose: master person record for everyone the platform serves. Entity: Customer.

| Column | Type | Null | Notes |
| customer_code | varchar(50) | No | Never reused |
| customer_type | customer_type_enum | No | ResidentStudent, MessCustomer, FormerResident, FormerCustomer, MultiServiceCustomer |
| home_branch_id | bigint | No | Branch that currently serves the customer; changes on branch transfer |
| full_name | varchar(200) | No |  |
| gender | varchar(15) | No |  |
| date_of_birth | date | Yes |  |
| mobile | varchar(20) | Yes | Masked in support views |
| email | varchar(200) | Yes |  |
| blood_group | varchar(5) | Yes |  |
| health_notes | text | Yes | Sensitive; masked in support views |
| education_institution_name | varchar(200) | Yes | School or college name; used on the admission form and for lunch delivery routes (Amendment 4) |
| education_level | education_level_enum | Yes | School, College, Coaching, Other (Amendment 4) |
| class_or_batch | varchar(50) | Yes | Class, course or batch; shown on the student card and the bed popup (Amendment 4) |

- Primary key: id.
- Foreign keys: home_branch_id → branches.
- Unique: (tenant_id, customer_code) (full, not partial), (tenant_id, id).
- Indexes: (tenant_id, mobile), (tenant_id, lower(full_name)) for global search; (home_branch_id).
- RLS scope: tenant.
- Business rules: one row for the whole life of a person; a change of type updates the type, never creates a second row; the status shown on screens is derived from type and latest admission (no stored status column, see 7.4).
- Retention: Operational; kept at least as long as any ledger entry refers to the customer.

2.9 guardians

Class: Standard. Purpose: parent, guardian or emergency contact of a customer. Entity: Guardian.

| Column | Type | Null | Notes |
| customer_id | bigint | No |  |
| full_name | varchar(200) | No |  |
| relation | varchar(50) | No | Father, Mother, Guardian and so on |
| mobile | varchar(20) | No | Used for alerts and the parent portal |
| alternate_mobile | varchar(20) | Yes |  |
| is_primary | boolean | No |  |
| is_emergency_contact | boolean | No |  |

- Primary key: id.
- Foreign keys: customer_id → customers.
- Unique: (tenant_id, id); partial unique on (customer_id) where is_primary and deleted_at is null.
- Indexes: (customer_id), (tenant_id, mobile) for parent portal login and search.
- RLS scope: tenant.
- Business rules: exactly one primary guardian per resident customer; leave requests need the primary guardian's authorization.
- Retention: Operational; follows the customer.

2.10 admissions

Class: Standard, branch-scoped. Purpose: a customer's stay record for one academic session. Entity: Admission.

| Column | Type | Null | Notes |
| customer_id | bigint | No |  |
| academic_session_id | bigint | No |  |
| bed_id | bigint | Yes | Null until a bed is chosen |
| admission_status | admission_status_enum | No |  |
| token_due_date | date | Yes | Follow-up date for a token booking |
| joining_date | date | No | Planned or actual joining date |
| check_in_date | date | Yes | Actual check-in |
| vacate_notice_date | date | Yes |  |
| exit_date | date | Yes | Actual exit |

- Primary key: id.
- Foreign keys: customer_id → customers, academic_session_id → academic_sessions, bed_id → beds, branch_id → branches.
- Unique: (tenant_id, id); partial unique on (bed_id) where status is Reserved, AdmissionConfirmed, ActiveResident, OnLeave or ExitProcess, so a bed has one live admission; partial unique on (customer_id, academic_session_id) for the same live statuses.
- Checks: exit_date >= joining_date when both are set.
- Indexes: (customer_id), (academic_session_id), (branch_id, admission_status).
- RLS scope: tenant.
- Business rules: a token keeps the bed Reserved until check-in; the Owner confirms, extends or cancels on token expiry; mid-session admission is pro-rata.
- Retention: Operational; archived with its academic session.

2.11 academic_sessions

Class: Standard. Purpose: one academic year window that separates admissions, fees, attendance and reports. Entity: AcademicSession.

| Column | Type | Null | Notes |
| session_code | varchar(30) | No | For example 2026-27 |
| session_name | varchar(100) | No |  |
| start_date | date | No |  |
| end_date | date | No |  |
| session_status | academic_session_status_enum | No | Planned, Active, Locked or Archived |

- Primary key: id.
- Foreign keys: none beyond tenant_id.
- Unique: (tenant_id, session_code), (tenant_id, id); partial unique on (tenant_id) where session_status = 'Active', so there is one Current Session.
- Checks: end_date > start_date.
- Indexes: (tenant_id, session_status).
- RLS scope: tenant.
- Business rules: Planned is the Future Session, Active the Current Session, Locked the Closed Previous Session, Archived the Historical Session; a Locked session cannot be edited and reopening is Owner only with a reason.
- Retention: Operational; kept permanently for cross-session reports.

---

3. Operational Tables

3.1 attendance_logs

Class: Append-only, branch-scoped. Purpose: one IN, OUT or roll-call event. Entity: AttendanceLog.

| Column | Type | Null | Notes |
| customer_id | bigint | No |  |
| attendance_date | date | No | Business date of the event |
| event_time | timestamptz | No |  |
| attendance_type | attendance_type_enum | No | In, Out or RollCall (enum to add, see 7.2) |
| attendance_source | attendance_source_enum | No | Biometric, Rfid, Qr, Barcode or Manual (enum to add) |
| attendance_status | attendance_status_enum | No | Present, Absent, Late, OnLeave, OutPass, Holiday |
| corrects_log_id | bigint | Yes | Set on a correction row; points to the row it replaces |
| remarks | varchar(300) | Yes |  |

- Primary key: id.
- Foreign keys: customer_id → customers, branch_id → branches, corrects_log_id → attendance_logs.
- Unique: (tenant_id, id).
- Indexes: (tenant_id, attendance_date) (PRD C1); (customer_id, attendance_date); (branch_id, attendance_date, attendance_status) for dashboards.
- RLS scope: tenant.
- Business rules: rows are never changed; a correction is a new row that points to the old one; manual entries are allowed during outages (attendance_source = Manual).
- Retention: Operational. Because this table grows daily, partition by month on event_time (decision pending #12).

3.2 leave_requests

Class: Standard, branch-scoped. Purpose: leave or gate pass of a customer. Entity: LeaveRequest.

| Column | Type | Null | Notes |
| customer_id | bigint | No |  |
| leave_status | leave_status_enum | Yes | Active, Out, EarlyReturn, Returned, Overdue; empty until the request is Approved |
| is_emergency | boolean | No | Emergency gate pass |
| out_time | timestamptz | Yes | Set when the student actually leaves |
| expected_return_time | timestamptz | No |  |
| actual_return_time | timestamptz | Yes |  |
| requested_by_guardian_id | bigint | Yes | Set when the parent submitted the request |
| approved_by | bigint | Yes | User who approved |
| approved_at | timestamptz | Yes |  |
| reason | varchar(500) | Yes | Mandatory when is_emergency |
| authorization_note | varchar(500) | Yes |  |
| approval_status | leave_approval_status_enum | No | Requested, Approved, Rejected, Cancelled (Amendment 1). A parent's request starts as Requested; a staff entry is Approved at once |

- Primary key: id.
- Foreign keys: customer_id → customers, requested_by_guardian_id → guardians, approved_by → users, branch_id → branches.
- Unique: (tenant_id, id).
- Checks: expected_return_time > out_time when both are set; leave_status is set exactly when approval_status is Approved.
- Indexes: (customer_id); (tenant_id, leave_status, expected_return_time) for the overdue dashboard.
- RLS scope: tenant.
- Business rules: the parent is alerted on entry; an actual return reactivates future meals, with the kitchen cut-off rule applied; overdue is set by a scheduled job, not by users.
- Retention: Operational.

3.3 meal_eligibility

Class: Standard, branch-scoped. Purpose: whether a customer gets one meal slot on one date. Entity: MealEligibility.

| Column | Type | Null | Notes |
| customer_id | bigint | No |  |
| meal_date | date | No |  |
| meal_slot | meal_slot_enum | No | Breakfast, Lunch, EveningSnacks, Dinner (enum to add, see 7.2) |
| meal_status | meal_eligibility_status_enum | No | Eligible, AutoExcluded, Reactivated, Consumed, Missed, Closed |
| lunch_location | lunch_location_enum | Yes | HostelDining, SchoolBulkContainer, IndividualTiffin; only for Lunch (enum to add) |
| leave_request_id | bigint | Yes | The leave that excluded the meal |
| extra_plate_approved_by | bigint | Yes |  |
| extra_plate_approved_at | timestamptz | Yes |  |

- Primary key: id.
- Foreign keys: customer_id → customers, leave_request_id → leave_requests, extra_plate_approved_by → users, branch_id → branches.
- Unique: (customer_id, meal_date, meal_slot), (tenant_id, id).
- Indexes: (tenant_id, branch_id, meal_date, meal_slot, meal_status) for kitchen headcount and mv_meal_counts.
- RLS scope: tenant.
- Business rules: changes apply to future dates only; a return after the kitchen cut-off needs an extra-plate approval before status returns to Reactivated.
- Retention: Operational. Partition by month on meal_date (decision pending #12).

3.4 container_deliveries

Class: Standard, branch-scoped. Purpose: lunch container delivery and empty-container return. Entity: ContainerDelivery.

| Column | Type | Null | Notes |
| customer_id | bigint | Yes | Null for a bulk school container |
| delivery_date | date | No |  |
| location_name | varchar(200) | No | For example the school name |
| container_count | smallint | No |  |
| runner_user_id | bigint | No | The Runner |
| delivery_status | container_delivery_status_enum | No | Pending, Delivered, PartiallyDelivered, Returned, Cancelled |
| delivered_at | timestamptz | Yes |  |
| returned_at | timestamptz | Yes | Empty container collected |
| exception_note | varchar(500) | Yes |  |
| delivered_quantity | smallint | No | Containers actually delivered; default 0 (Amendment 4) |
| returned_quantity | smallint | No | Empty containers brought back so far; default 0. The status becomes Returned when it equals delivered_quantity (Amendment 4) |

- Primary key: id.
- Foreign keys: customer_id → customers, runner_user_id → users, branch_id → branches.
- Unique: (tenant_id, id).
- Checks: container_count > 0; delivered_quantity <= container_count; returned_quantity <= delivered_quantity.
- Indexes: (tenant_id, delivery_date, delivery_status); partial index on (branch_id, delivery_date) where returned_at is null, for the pending-return list.
- RLS scope: tenant.
- Business rules: one-touch delivery confirmation; pending containers carry forward by customer, room and location until returned_at is set.
- Retention: Operational.

3.5 visitors

Class: Standard, branch-scoped. Purpose: visit log entry. Entity: Visitor.

| Column | Type | Null | Notes |
| customer_id | bigint | Yes | Linked student, if any |
| visitor_name | varchar(200) | No |  |
| visitor_type | visitor_type_enum | No | Parent, Relative, Courier, Vendor, Other (enum to add) |
| mobile | varchar(20) | Yes |  |
| purpose | varchar(200) | No |  |
| entry_time | timestamptz | No |  |
| exit_time | timestamptz | Yes |  |

- Primary key: id.
- Foreign keys: customer_id → customers, branch_id → branches.
- Unique: (tenant_id, id).
- Checks: exit_time >= entry_time when set.
- Indexes: (branch_id, entry_time); partial index on (branch_id) where exit_time is null for active visitors.
- RLS scope: tenant.
- Business rules: the overdue alert fires when a visitor is still inside after permitted hours; optional module in Mess-only mode.
- Retention: Operational.

3.6 incidents

Class: Standard, branch-scoped. Purpose: reported student incident with an optional fine. Entity: Incident.

| Column | Type | Null | Notes |
| customer_id | bigint | No |  |
| incident_time | timestamptz | No |  |
| narration | text | No |  |
| evidence | jsonb | Yes | List of photo file references from the document store |
| has_fine | boolean | No | Fine flag set by the Warden |
| fine_amount | numeric(18,2) | No | Default 0 |
| incident_status | incident_status_enum | No |  |
| reported_by | bigint | No | Warden |
| reviewed_by | bigint | Yes |  |
| reviewed_at | timestamptz | Yes |  |
| fine_voucher_id | bigint | Yes | Journal voucher that posted the fine |
| resolution_reason | text | Yes | Mandatory for NoFine and Waived |

- Primary key: id.
- Foreign keys: customer_id → customers, reported_by and reviewed_by → users, fine_voucher_id → vouchers, branch_id → branches.
- Unique: (tenant_id, id).
- Checks: fine_amount >= 0; fine_amount = 0 unless has_fine.
- Indexes: (customer_id); (tenant_id, incident_status).
- RLS scope: tenant.
- Business rules: lifecycle per PRD C2 row 10; only the Owner posts or waives a fine; a posted fine always has a voucher.
- Retention: Operational; the fine voucher keeps its Financial retention.

3.7 maintenance_tickets

Class: Standard, branch-scoped. Purpose: repair or inspection job for a room, bed or asset. Entity: MaintenanceTicket.

| Column | Type | Null | Notes |
| room_id | bigint | Yes |  |
| bed_id | bigint | Yes |  |
| title | varchar(200) | No |  |
| description | text | Yes |  |
| priority | ticket_priority_enum | No | Normal, High, Critical, Emergency (enum to add) |
| ticket_status | ticket_status_enum | No |  |
| assigned_to_user_id | bigint | Yes | Staff member |
| assigned_vendor_id | bigint | Yes | Vendor (table pending, see 7.1) |
| sub_meter_reading | numeric(12,2) | Yes | Optional reading |
| closed_at | timestamptz | Yes |  |

- Primary key: id.
- Foreign keys: room_id → rooms, bed_id → beds, assigned_to_user_id → users, branch_id → branches.
- Unique: (tenant_id, id).
- Checks: at least one of room_id, bed_id is set.
- Indexes: (branch_id, ticket_status, priority); (room_id); (bed_id).
- RLS scope: tenant.
- Business rules: a ticket on a bed moves the bed to Maintenance (Grey) when work starts; closing needs a passed inspection.
- Retention: Operational.

---

4. Financial Tables

Rule for this whole section: every money movement has a voucher (No Voucher = No Accounting Entry). Installment, deposit and PDC rows hold the business state; the vouchers and voucher entries hold the accounting truth. Both are written in one transaction.

4.1 fee_installments

Class: Standard, branch-scoped. Purpose: one scheduled fee payment of a customer. Entity: FeeInstallment.

| Column | Type | Null | Notes |
| customer_id | bigint | No |  |
| admission_id | bigint | No |  |
| academic_session_id | bigint | No |  |
| installment_number | smallint | No | 1, 2, 3 for the annual package |
| due_date | date | No |  |
| installment_amount | numeric(18,2) | No | Scheduled amount |
| discount_amount | numeric(18,2) | No | Default 0; only after Owner approval |
| penalty_amount | numeric(18,2) | No | Default 0 |
| paid_amount | numeric(18,2) | No | Default 0 |
| installment_status | installment_status_enum | No |  |
| pdc_id | bigint | Yes | Cheque covering this installment |
| discount_reason | varchar(100) | Yes | Predefined reason: Siblings, OneTimePayment, Other |

- Primary key: id.
- Foreign keys: customer_id → customers, admission_id → admissions, academic_session_id → academic_sessions, pdc_id → pdc_register, branch_id → branches.
- Unique: (admission_id, installment_number), (tenant_id, id).
- Checks: all amounts >= 0; paid_amount <= installment_amount - discount_amount + penalty_amount.
- Indexes: (customer_id); (tenant_id, installment_status, due_date) for dues and mv_outstanding_fees; (academic_session_id).
- RLS scope: tenant.
- Business rules: a discount needs an approved request and a reason; a waiver is Owner only; a bounced PDC returns the installment to Overdue.
- Retention: Financial.

4.2 security_deposits

Class: Standard, branch-scoped. Purpose: refundable deposit held for a customer. Entity: SecurityDeposit.

| Column | Type | Null | Notes |
| customer_id | bigint | No |  |
| admission_id | bigint | No |  |
| deposit_amount | numeric(18,2) | No | Amount collected |
| damage_deduction | numeric(18,2) | No | Default 0 |
| fine_deduction | numeric(18,2) | No | Default 0 |
| fee_deduction | numeric(18,2) | No | Default 0 |
| other_deduction | numeric(18,2) | No | Default 0; approved charges only |
| refund_amount | numeric(18,2) | Yes | Set when settlement is calculated |
| deposit_status | deposit_status_enum | No |  |
| collected_voucher_id | bigint | Yes | Receipt voucher |
| refund_voucher_id | bigint | Yes | Payment voucher |
| settled_at | timestamptz | Yes |  |

- Primary key: id.
- Foreign keys: customer_id, admission_id, collected_voucher_id and refund_voucher_id → their tables; branch_id → branches.
- Unique: (admission_id), (tenant_id, id).
- Checks: all amounts >= 0; when refund_amount is set, refund_amount = deposit_amount - damage_deduction - fine_deduction - fee_deduction - other_deduction and is not negative.
- Indexes: (customer_id); (tenant_id, deposit_status).
- RLS scope: tenant.
- Business rules: the deposit is a liability on the balance sheet, never income; settlement follows the deduction order in PRD C3.
- Retention: Financial.

4.3 pdc_register

Class: Standard, branch-scoped. Purpose: post-dated cheque register with a parent-child chain. Entity: PdcRegister.

| Column | Type | Null | Notes |
| customer_id | bigint | No |  |
| parent_pdc_id | bigint | Yes | Set on a replacement cheque |
| cheque_number | varchar(50) | No |  |
| bank_name | varchar(100) | No |  |
| cheque_date | date | No |  |
| cheque_amount | numeric(18,2) | No |  |
| pdc_status | pdc_status_enum | No |  |
| deposited_on | date | Yes |  |
| cleared_on | date | Yes |  |
| bounce_reason | varchar(300) | Yes |  |
| bounce_penalty_amount | numeric(18,2) | No | Default 0 |
| receipt_voucher_id | bigint | Yes | Created on clearance |

- Primary key: id.
- Foreign keys: customer_id → customers, parent_pdc_id → pdc_register, receipt_voucher_id → vouchers, branch_id → branches.
- Unique: (tenant_id, bank_name, cheque_number), (tenant_id, id).
- Checks: cheque_amount > 0; a row cannot be its own parent.
- Indexes: (customer_id); (tenant_id, pdc_status, cheque_date) for the clearance queue; (parent_pdc_id).
- RLS scope: tenant.
- Business rules: receiving a cheque posts no income; clearing creates a receipt voucher; a bounce keeps the original row, posts a penalty and links a replacement through parent_pdc_id.
- Retention: Financial.

4.4 vouchers

Class: Standard, branch-scoped. Purpose: header of one financial transaction. Entity: Voucher.

| Column | Type | Null | Notes |
| voucher_number | varchar(64) | No | For example RV00001 |
| voucher_type | voucher_type_enum | No | RV, PV, JV, CV |
| voucher_date | date | No |  |
| voucher_status | voucher_status_enum | No | Draft, Posted, Cancelled, Reversed |
| customer_id | bigint | Yes | For customer-related vouchers |
| reference_no | varchar(100) | Yes | Cheque, UPI or bank reference |
| narration | text | Yes |  |
| total_amount | numeric(18,2) | No | Equals total debit |
| reversal_of_voucher_id | bigint | Yes | Set on a reversal voucher |
| status_reason | text | Yes | Mandatory for Cancelled and Reversed |
| payment_mode | payment_mode_enum | Yes | Cash, BankTransfer, Upi, Cheque, Card (Amendment 1). Set on receipt and payment vouchers; empty on journal vouchers. Decides whether the Cash or the Bank ledger is used |

- Primary key: id.
- Foreign keys: customer_id → customers, reversal_of_voucher_id → vouchers, branch_id → branches.
- Unique: (tenant_id, branch_id, voucher_number) (PRD C1), (tenant_id, id).
- Checks: total_amount >= 0; Cancelled or Reversed rows have a status_reason.
- Indexes: (tenant_id, voucher_date); (customer_id); (reversal_of_voucher_id).
- RLS scope: tenant.
- Business rules: a Posted voucher is never edited; a correction is a Cancelled or Reversed status with a linked reversal voucher; a voucher dated in a closed day, month or year is refused (period lock table pending, see 7.1).
- Retention: Financial.

4.5 voucher_entries

Class: Append-only, branch-scoped. Purpose: one debit or credit line of a voucher. Entity: VoucherEntry.

| Column | Type | Null | Notes |
| voucher_id | bigint | No |  |
| ledger_id | bigint | No |  |
| debit_amount | numeric(18,2) | No | Default 0 |
| credit_amount | numeric(18,2) | No | Default 0 |
| line_narration | varchar(300) | Yes |  |

- Primary key: id.
- Foreign keys: voucher_id → vouchers, ledger_id → ledgers, branch_id → branches.
- Unique: (tenant_id, id).
- Checks: both amounts >= 0 and exactly one of them is greater than 0.
- Deferred constraint trigger: at commit, SUM(debit_amount) = SUM(credit_amount) for each voucher (NFR-DAT-02).
- Indexes: (voucher_id); (ledger_id); (tenant_id, branch_id, ledger_id) for ledger reports.
- RLS scope: tenant.
- Business rules: entries are immutable once their voucher is Posted; a reversal creates new entries.
- Retention: Financial.

4.6 ledgers

Class: Standard. Purpose: an account that collects entries for an account head, customer or vendor. Entity: Ledger.

| Column | Type | Null | Notes |
| account_head_id | bigint | No |  |
| ledger_code | varchar(50) | No |  |
| ledger_name | varchar(200) | No |  |
| customer_id | bigint | Yes | Set for a customer ledger |
| vendor_id | bigint | Yes | Set for a vendor ledger (table pending, see 7.1) |
| opening_balance | numeric(18,2) | No | Default 0; debit positive, credit negative |
| system_role | system_ledger_role_enum | Yes | Set only on the built-in system ledgers (Amendment 1, see 7.1.21) |

- Primary key: id.
- Foreign keys: account_head_id → account_heads, customer_id → customers.
- Unique: (tenant_id, ledger_code), (tenant_id, id); partial unique on (tenant_id, system_role) where system_role is not null.
- Checks: not both customer_id and vendor_id set.
- Indexes: (account_head_id); (customer_id).
- RLS scope: tenant.
- Business rules: the opening balance changes only through the audited opening-balance import; a ledger with entries is deactivated, never deleted.
- Retention: Financial.

4.7 account_heads

Class: Standard. Purpose: chart-of-accounts classification. Entity: AccountHead.

| Column | Type | Null | Notes |
| head_code | varchar(30) | No |  |
| head_name | varchar(200) | No |  |
| head_type | account_head_type_enum | No | Asset, Liability, Income, Expense (enum to add, see 7.2) |
| parent_account_head_id | bigint | Yes | Builds the chart tree |
| is_system_head | boolean | No | System heads cannot be deactivated |

- Primary key: id.
- Foreign keys: parent_account_head_id → account_heads.
- Unique: (tenant_id, head_code), (tenant_id, id).
- Indexes: (parent_account_head_id).
- RLS scope: tenant.
- Business rules: the Security Deposit head is a system head of type Liability, so deposits never reach income or P&L.
- Retention: Financial.

---

5. Governance Tables

5.1 audit_logs

Class: Append-only. Purpose: immutable record of an action or state change. Entity: AuditLog.

| Column | Type | Null | Notes |
| audit_scope | audit_scope_enum | No | Tenant, Platform, SupportAccess or System (frozen, see 7.2) |
| branch_id | bigint | Yes |  |
| event_name | varchar(100) | No | Event name from Appendix M |
| entity_type | varchar(50) | No | Entity name from Appendix L |
| entity_id | bigint | No |  |
| action_type | varchar(30) | No | Create, Update, Delete (logical), Approve, Override, Refund, Waiver, Transfer |
| old_value | jsonb | Yes |  |
| new_value | jsonb | Yes |  |
| actor_id | bigint | No | User who acted |
| reason | text | Yes | Mandatory where Appendix N says so |
| retention_category | audit_retention_category_enum | No | Operational, Financial, Platform or SupportAccess (enum to add) |

created_at is the action time; it replaces the separate action_time column of the earlier PRD schema (see 7.4).

- Primary key: id.
- Foreign keys: actor_id → users, branch_id → branches.
- Unique: none beyond id.
- Indexes: (tenant_id, created_at) (PRD C1); (tenant_id, entity_type, entity_id); (tenant_id, actor_id, created_at); (tenant_id, event_name).
- RLS scope: tenant users see only rows with audit_scope = 'Tenant'; Platform, SupportAccess and System rows are visible to platform roles only.
- Business rules: UPDATE and DELETE are revoked and rejected by trigger; written in the same transaction as the change; one row per event marked Yes in Appendix N, and per Conditional event when the tenant policy is on.
- Retention: category stored on each row; periods pending #10. Partition by month on created_at (decision pending #12).

5.2 support_access_requests

Class: Platform. Purpose: Super Admin request to inspect tenant data. Entity: SupportAccessRequest.

| Column | Type | Null | Notes |
| tenant_id | bigint | No | The tenant being inspected |
| privacy_mode | privacy_mode_enum | No | FULL or APPROVAL |
| requested_by | bigint | No | Platform user |
| approved_by | bigint | Yes |  |
| reason | text | No | Mandatory |
| request_status | support_access_status_enum | No | Requested, Approved, Rejected, Expired, Closed |
| approved_at | timestamptz | Yes |  |
| expires_at | timestamptz | Yes |  |
| closed_at | timestamptz | Yes |  |
| requested_minutes | smallint | No | Requested length of the grant in minutes; default 240, at most 480 (Amendment 2) |
| approval_deadline_at | timestamptz | Yes | Time by which the Owner must answer an APPROVAL request (working proposal: 24 hours after the request); empty for FULL (Amendment 2). expires_at is the grant's own end time, set when the grant starts |

- Primary key: id.
- Foreign keys: tenant_id → tenants, requested_by and approved_by → users.
- Unique: none beyond id.
- Checks: privacy_mode <> 'MASKED', because MASKED access needs no request; requested_minutes is between 15 and 480; an Approved row has expires_at; a Requested APPROVAL row has approval_deadline_at.
- Indexes: (tenant_id, request_status); (requested_by).
- RLS scope: policy rls_support_access_requests_platform_only; tenant users cannot read or write this table.
- Business rules: every FULL or APPROVAL access creates a row before data is opened; rows are never deleted; a Requested row past approval_deadline_at becomes Expired through a job, as does an Approved row past expires_at; every read under an Approved grant is logged as the event SupportDataAccessed; events are logged with audit_scope = 'SupportAccess'.
- Retention: Support Access; periods pending #10.

5.3 approval_requests

Class: Standard. Purpose: request that needs owner or delegated approval. Entity: ApprovalRequest. Created when the central approval engine is built (Phase 2); until then each flow keeps its own rules.

| Column | Type | Null | Notes |
| request_type | approval_request_type_enum | No | Discount, Refund, PenaltyWaiver, DepositAdjustment, CapacityOverride, PeriodReopen (enum to add) |
| entity_type | varchar(50) | No |  |
| entity_id | bigint | No |  |
| requested_by | bigint | No |  |
| approver_id | bigint | Yes |  |
| approval_status | approval_status_enum | No | Requested, UnderReview, Approved, Rejected |
| request_reason | text | Yes |  |
| decision_comment | text | Yes | Mandatory on Rejected |
| decided_at | timestamptz | Yes |  |

- Primary key: id.
- Foreign keys: requested_by and approver_id → users.
- Unique: (tenant_id, id).
- Indexes: (tenant_id, approval_status); (entity_type, entity_id).
- RLS scope: tenant.
- Business rules: the approver cannot be the requester; Owner-only request types can be approved only by the Owner.
- Retention: Operational.

5.4 tasks

Class: Standard, branch-scoped (branch optional). Purpose: internal follow-up work item. Entity: Task.

| Column | Type | Null | Notes |
| title | varchar(200) | No |  |
| description | text | Yes |  |
| assigned_to_user_id | bigint | No |  |
| customer_id | bigint | Yes |  |
| due_date | date | Yes |  |
| task_status | task_status_enum | No |  |
| completed_at | timestamptz | Yes |  |

- Primary key: id.
- Foreign keys: assigned_to_user_id → users, customer_id → customers, branch_id → branches.
- Unique: (tenant_id, id).
- Indexes: (assigned_to_user_id, task_status); (tenant_id, due_date).
- RLS scope: tenant.
- Business rules: assignable to Owner, Accountant, Warden, Assistant Warden and Kitchen staff only.
- Retention: Operational.

5.5 notifications

Class: Standard. Purpose: one message sent through SMS, WhatsApp, app or email. Entity: Notification.

| Column | Type | Null | Notes |
| branch_id | bigint | Yes |  |
| channel | notification_channel_enum | No | Sms, WhatsApp, App, Email (enum to add) |
| template_code | varchar(100) | No |  |
| event_name | varchar(100) | No | Event from Appendix M that triggered it |
| recipient_guardian_id | bigint | Yes |  |
| recipient_user_id | bigint | Yes |  |
| recipient_address | varchar(200) | No | Phone number or email used |
| payload | jsonb | Yes | Template values |
| delivery_status | notification_delivery_status_enum | No | Queued, Sent, Delivered, Failed, Read |
| sent_at | timestamptz | Yes |  |
| delivered_at | timestamptz | Yes |  |
| read_at | timestamptz | Yes |  |
| failure_reason | varchar(300) | Yes |  |

- Primary key: id.
- Foreign keys: recipient_guardian_id → guardians, recipient_user_id → users.
- Unique: (tenant_id, id).
- Checks: at least one of recipient_guardian_id, recipient_user_id is set.
- Indexes: (tenant_id, delivery_status) (PRD C1); (recipient_guardian_id); (tenant_id, event_name, created_at).
- RLS scope: tenant.
- Business rules: created from a template in the same transaction as the event; status moves forward only; failed messages keep their reason.
- Retention: Operational; purge period pending #10 and the privacy policy.

---

6. SaaS Tables

6.1 subscription_plans

Class: Platform (no tenant_id). Purpose: commercial plan definition. Entity: SubscriptionPlan.

| Column | Type | Null | Notes |
| plan_code | varchar(30) | No | Basic, Pro, Enterprise |
| plan_name | varchar(100) | No |  |
| plan_limits | jsonb | No | Limits such as branches, users, customers; the keys are set once plan limits are decided (Appendix O, O5) |
| included_modules | jsonb | No | Modules visible on the plan |
| grace_days | smallint | No | Days of full access with warnings after a subscription expires; default 0 (Amendment 2, Open Item #14) |
| read_only_days | smallint | No | Days of read-only access after the grace days; default 0. With both at 0 access is blocked at expiry; the tenant is suspended when both periods end |

- Primary key: id.
- Foreign keys: none.
- Unique: plan_code.
- Indexes: unique index only.
- RLS scope: readable by all authenticated users, writable by platform roles only.
- Business rules: a retired plan stays in the table because tenants may still be on it.
- Retention: Platform; permanent.

6.2 tenant_subscriptions

Class: Platform (has tenant_id). Purpose: a tenant's plan and validity. Entity: TenantSubscription.

| Column | Type | Null | Notes |
| tenant_id | bigint | No |  |
| plan_id | bigint | No |  |
| start_date | date | No |  |
| expiry_date | date | No |  |
| subscription_status | subscription_status_enum | No | Activated, Expired, Suspended (enum to add) |
| invoice_number | varchar(50) | Yes | Phase 1 manual billing |
| invoice_date | date | Yes |  |
| invoice_amount | numeric(18,2) | Yes |  |

- Primary key: id.
- Foreign keys: tenant_id → tenants, plan_id → subscription_plans.
- Unique: partial unique on (tenant_id) where subscription_status = 'Activated', so a tenant has one live subscription.
- Checks: expiry_date > start_date.
- Indexes: (tenant_id); (subscription_status, expiry_date) for expiry jobs.
- RLS scope: platform roles read and write; a tenant's own users may read their own row.
- Business rules: Phase 1 is manual: Super Admin activates the plan, sets the expiry and generates the invoice; Phase 2 adds automated billing columns without changing these.
- Retention: Platform; invoices follow Financial retention (pending #10).

6.3 usage_metrics

Class: Append-only, Platform (has tenant_id). Purpose: usage measurement used for the tenant health score. Entity: UsageMetric.

| Column | Type | Null | Notes |
| tenant_id | bigint | No |  |
| metric_type | usage_metric_type_enum | No | Login, ModuleUse, StaffActivity, FeatureUse (enum to add) |
| module_code | varchar(50) | Yes |  |
| metric_value | numeric(18,2) | No |  |
| recorded_at | timestamptz | No |  |

- Primary key: id.
- Foreign keys: tenant_id → tenants.
- Unique: none beyond id.
- Indexes: (tenant_id, recorded_at); (tenant_id, metric_type, recorded_at).
- RLS scope: platform roles only.
- Business rules: rows are never changed; the health score is computed from this table by a scheduled job.
- Retention: Platform; roll up old rows into monthly summaries (period pending #10 and #12).

---

7. Supporting Tables, Frozen Enums and Locked Decisions

This section completes the specification. 7.1 defines the tables that Sections 2 to 6 refer to but that were not in the Appendix L entity list. 7.2 freezes the enumerations. 7.3 records the locked architecture decisions. 7.4 lists differences from the earlier PRD text and 7.5 the future design considerations. Nothing in this section blocks version 1.0.

7.1 Supporting Tables

7.1.1 users

Class: Standard, with tenant_id nullable. Purpose: every login account: platform administrators, tenant staff, parents and students. Entity: User (supports every created_by, actor_id and approved_by).

| Column | Type | Null | Notes |
| tenant_id | bigint | Yes | Null only for platform users |
| username | varchar(100) | No |  |
| password_hash | varchar(255) | No | One-way hash; the password is never stored |
| user_type | user_type_enum | No | Platform, Staff, Parent, Student |
| role_id | bigint | No |  |
| display_name | varchar(200) | No |  |
| mobile | varchar(20) | Yes |  |
| email | varchar(200) | Yes |  |
| guardian_id | bigint | Yes | Set for Parent users |
| customer_id | bigint | Yes | Set for Student users |
| login_status | user_login_status_enum | No | Active, Locked, Exited |
| failed_login_count | smallint | No | Default 0 |
| last_login_at | timestamptz | Yes |  |
| locked_at | timestamptz | Yes |  |
| locked_reason | varchar(300) | Yes |  |
| must_change_password | boolean | No | Default true for new accounts |

- Primary key: id.
- Foreign keys: tenant_id → tenants, role_id → system_roles, guardian_id → guardians, customer_id → customers.
- Unique: unique index on (coalesce(tenant_id, 0), lower(username)) (PRD C1: unique per tenant; platform users share the tenant value 0); (tenant_id, id).
- Checks: Platform users have tenant_id null and all others have it set; Parent users have guardian_id; Student users have customer_id.
- Indexes: (role_id); (guardian_id); (customer_id); (tenant_id, login_status).
- RLS scope: tenant; rows with null tenant_id are visible to platform roles only.
- Business rules: a user is never deleted; setting login_status to Exited or Locked invalidates all sessions at once; only the Owner unlocks; login uses tenant code plus username.
- Retention: Operational for tenant users, Platform for platform users; kept because audit rows refer to them.

7.1.2 system_roles

Class: Standard, with tenant_id nullable. Purpose: roles and their permission matrix. Entity: SystemRole.

| Column | Type | Null | Notes |
| tenant_id | bigint | Yes | Null for platform roles such as Super Admin |
| role_code | varchar(50) | No | Owner, Accountant, Warden, AssistantWarden, KitchenIncharge, Runner, ParentPortal, StudentPortal and custom codes |
| role_name | varchar(100) | No |  |
| is_built_in | boolean | No | Built-in roles cannot be removed |
| permissions | jsonb | No | Module → allowed levels from View, Create, Edit, Approve, Cancel, Export, Override (PRD Appendix C1) |

- Primary key: id.
- Foreign keys: tenant_id → tenants.
- Unique: unique index on (coalesce(tenant_id, 0), role_code) (PRD C1, with idx_system_roles_tenant).
- Indexes: (tenant_id).
- RLS scope: a tenant sees its own roles and the built-in platform role templates it uses; only platform roles may change platform roles.
- Business rules: only the Owner creates custom roles; the Owner's permissions cannot be reduced; Super Admin roles never carry accounting, ledger, discount or refund permissions (PRD C2).
- Retention: Operational; permanent, because audit entries refer to the roles in force.

7.1.3 staff

Class: Standard, branch-scoped. Purpose: every employee, with or without a login. Entity: Staff.

| Column | Type | Null | Notes |
| user_id | bigint | Yes | Null for non-login staff such as cooks and cleaners |
| employee_code | varchar(30) | No |  |
| full_name | varchar(200) | No |  |
| mobile | varchar(20) | Yes |  |
| staff_category | staff_category_enum | No | Office, Kitchen, Temporary, Housekeeping, Security |
| designation | varchar(100) | Yes |  |
| joining_date | date | No |  |
| exit_date | date | Yes |  |
| staff_status | staff_status_enum | No |  |
| auto_lock_after_days | smallint | Yes | The N of the unexcused-absence rule; login-enabled staff only |

- Primary key: id.
- Foreign keys: user_id → users, branch_id → branches.
- Unique: (tenant_id, employee_code), (tenant_id, id); partial unique on (user_id) where not null.
- Checks: exit_date >= joining_date; auto_lock_after_days only when user_id is set.
- Indexes: (branch_id, staff_status); (user_id).
- RLS scope: tenant.
- Business rules: marking Exited sets exit_date, locks the linked user at once and keeps all history; non-login absence raises an Owner alert and never locks anything.
- Retention: Operational.

Three small tables belong to staff. All carry the standard columns and tenant RLS.

| Table | Columns | Keys and rules |
| staff_floor_scopes | staff_id, floor_id | Unique (staff_id, floor_id); limits floor-scoped staff such as the Assistant Warden |
| staff_attendance | staff_id, attendance_date, attendance_status (attendance_status_enum), marked_by | Unique (staff_id, attendance_date); for non-login staff marked by the Warden; index (tenant_id, attendance_date) |
| staff_handovers | from_staff_id, to_staff_id, duty_scope (jsonb), start_date, end_date, reverted_at, assigned_by | Check from_staff_id <> to_staff_id; created by the Owner only; privileges revert automatically when reverted_at is set on actual return |

7.1.4 vendors

Class: Standard. Purpose: vendor master for kitchen, ration and maintenance. Entity: Vendor.

| Column | Type | Null | Notes |
| vendor_code | varchar(30) | No |  |
| vendor_name | varchar(200) | No |  |
| vendor_category | vendor_category_enum | No | Grocery, Maintenance, Service, Other |
| contact_person | varchar(200) | Yes |  |
| mobile | varchar(20) | Yes |  |
| email | varchar(200) | Yes |  |
| gst_number | varchar(20) | Yes |  |
| address | varchar(500) | Yes |  |

- Primary key: id.
- Foreign keys: none beyond tenant_id.
- Unique: (tenant_id, vendor_code), (tenant_id, id).
- Indexes: (tenant_id, vendor_category).
- RLS scope: tenant.
- Business rules: the vendor's ledger link is ledgers.vendor_id; the opening balance lives on that ledger; a vendor with transactions is deactivated, never deleted.
- Retention: Financial.

7.1.5 period_locks

Class: Standard, branch-scoped. Purpose: day, month and year close and reopen state. Entity: PeriodLock.

| Column | Type | Null | Notes |
| lock_type | period_lock_type_enum | No | Day, Month, Year |
| period_start_date | date | No |  |
| period_end_date | date | No |  |
| lock_status | period_lock_status_enum | No | Locked, Reopened |
| locked_by | bigint | No |  |
| locked_at | timestamptz | No |  |
| reopened_by | bigint | Yes | Owner only |
| reopened_at | timestamptz | Yes |  |
| reopen_reason | text | Yes | Mandatory when reopened |

- Primary key: id.
- Foreign keys: branch_id → branches, locked_by and reopened_by → users.
- Unique: (branch_id, lock_type, period_start_date), (tenant_id, id).
- Checks: period_end_date >= period_start_date; a Reopened row has reopened_by, reopened_at and reopen_reason.
- Indexes: (branch_id, period_start_date, period_end_date).
- RLS scope: tenant.
- Business rules: a trigger on vouchers, voucher_entries and stock transactions refuses a row whose date falls inside a Locked period; only the Owner reopens, with a reason; each lock or reopen writes an audit row.
- Retention: Financial.

7.1.6 leads

Class: Standard, branch-scoped. Purpose: admission enquiry before it becomes a customer (CRM, PRD E1). Entity: Lead.

| Column | Type | Null | Notes |
| lead_number | varchar(30) | No |  |
| lead_source | lead_source_enum | No | WalkIn, Referral, ExistingParent, SocialMedia, Website, Agent, SchoolReference, Advertisement |
| student_name | varchar(200) | No |  |
| parent_name | varchar(200) | Yes |  |
| mobile | varchar(20) | No |  |
| city | varchar(100) | Yes |  |
| school_or_college | varchar(200) | Yes |  |
| interested_course | varchar(200) | Yes |  |
| budget_min_amount | numeric(18,2) | Yes | Budget range |
| budget_max_amount | numeric(18,2) | Yes |  |
| preferred_joining_date | date | Yes |  |
| lead_status | lead_status_enum | No |  |
| assigned_to_user_id | bigint | Yes |  |
| referred_by_customer_id | bigint | Yes | For referral analytics |
| converted_customer_id | bigint | Yes | Set when the lead becomes a customer |
| lost_reason | varchar(300) | Yes | Mandatory for Lost and NotInterested |

- Primary key: id.
- Foreign keys: assigned_to_user_id → users, referred_by_customer_id and converted_customer_id → customers, branch_id → branches.
- Unique: (tenant_id, lead_number), (tenant_id, id); partial unique on (converted_customer_id) where not null.
- Checks: budget_max_amount >= budget_min_amount when both are set.
- Indexes: (tenant_id, lead_status); (tenant_id, mobile) for duplicate checks; (assigned_to_user_id, lead_status).
- RLS scope: tenant.
- Business rules: a converted lead keeps its row for funnel reports; the same mobile number raises a duplicate warning, not an error.
- Retention: Operational; follows the consent given for CRM data.

lead_follow_ups (standard columns, tenant RLS) holds the calls, meetings, visits and notes of a lead.

| Column | Type | Null | Notes |
| lead_id | bigint | No | References leads |
| follow_up_type | follow_up_type_enum | No | Call, Meeting, Visit, Sms, WhatsApp, Email, Note |
| follow_up_time | timestamptz | No |  |
| summary | text | No |  |
| next_follow_up_date | date | Yes |  |

Indexes: (lead_id, follow_up_time); (tenant_id, next_follow_up_date) for the follow-up list.

7.1.7 document_vault

Class: Standard. Purpose: metadata of every uploaded document, with versions and expiry. Entity: DocumentVault. The file itself is in object storage; the database holds only its path and checksum.

| Column | Type | Null | Notes |
| customer_id | bigint | Yes | Owner when a customer document |
| staff_id | bigint | Yes | Owner when a staff document |
| vendor_id | bigint | Yes | Owner when a vendor document |
| incident_id | bigint | Yes | Owner when incident evidence |
| document_type | document_type_enum | No | Photo, IdProof, SchoolCollegeId, Medical, Aadhaar, Pan, PoliceVerification, RentAgreement, License, IncidentEvidence, Other |
| file_path | varchar(500) | No | Object storage key |
| file_name | varchar(255) | No |  |
| content_type | varchar(100) | No |  |
| file_size_bytes | bigint | No |  |
| checksum | varchar(64) | No | SHA-256 of the file |
| version_number | integer | No | Starts at 1 |
| previous_version_id | bigint | Yes | Points to the version this replaces |
| expiry_date | date | Yes |  |
| document_status | document_status_enum | No | Uploaded, Valid, ExpiringSoon, Expired |

- Primary key: id.
- Foreign keys: customer_id → customers, staff_id → staff, vendor_id → vendors, incident_id → incidents, previous_version_id → document_vault.
- Unique: (tenant_id, id); partial unique on (previous_version_id) where not null, so versions form one chain.
- Checks: exactly one of customer_id, staff_id, vendor_id, incident_id is set; file_size_bytes > 0.
- Indexes: (customer_id, document_type); (staff_id, document_type); (tenant_id, document_status, expiry_date) for the expiry engine.
- RLS scope: tenant; support users see file names but not file contents in MASKED mode.
- Business rules: a new upload is a new row, never an overwrite; the uploader and upload time are created_by and created_at; the expiry job moves status to ExpiringSoon and Expired and raises renewal notifications.
- Retention: Operational; the stored file follows the same period as its row.

7.1.8 stock_items

Class: Standard, branch-scoped. Purpose: ration and grocery item master with the current quantity. Entity: StockItem.

| Column | Type | Null | Notes |
| item_code | varchar(30) | No |  |
| item_name | varchar(200) | No | Rice, Flour, Oil, Milk, Gas and so on |
| unit | varchar(20) | No | kg, litre, piece, cylinder |
| current_quantity | numeric(12,3) | No | Default 0; changed only by stock transactions |
| reorder_level | numeric(12,3) | No | Default 0 |
| average_cost_amount | numeric(18,2) | No | Weighted average cost per unit; default 0. Changed only by purchases and returns, never edited (Amendment 4, Open Item #15) |

- Primary key: id.
- Foreign keys: branch_id → branches.
- Unique: (branch_id, item_code), (tenant_id, id).
- Checks: current_quantity >= 0; reorder_level >= 0.
- Indexes: (branch_id, item_name); partial index on (branch_id) where current_quantity <= reorder_level for low-stock alerts.
- RLS scope: tenant.
- Business rules: the quantity is updated in the same transaction as the stock transaction that changes it; a transaction that would make it negative is refused.
- Retention: Operational.

7.1.9 stock_transactions

Class: Append-only, branch-scoped. Purpose: every movement of stock. Entity: StockTransaction.

| Column | Type | Null | Notes |
| stock_item_id | bigint | No |  |
| txn_type | stock_txn_type_enum | No | Purchase, Issue, Consumption, Adjustment, Transfer, Return |
| txn_date | date | No |  |
| quantity | numeric(12,3) | No | Always positive |
| quantity_effect | numeric(12,3) | No | Signed change applied to current_quantity |
| unit_cost_amount | numeric(18,2) | Yes | For Purchase |
| vendor_id | bigint | Yes | For Purchase and Return |
| voucher_id | bigint | Yes | Purchase or payment voucher |
| transfer_branch_id | bigint | Yes | Other branch, for Transfer |
| related_txn_id | bigint | Yes | Original purchase, for Return |
| reason | text | Yes | Mandatory for Adjustment |

Effect of each type on quantity_effect:

| Type | Effect | Meaning |
| Purchase | plus | Goods received from a vendor |
| Issue | minus | Stock issued from the store to the kitchen |
| Consumption | minus | Stock used directly without a prior issue |
| Adjustment | plus or minus | Count correction, reason mandatory |
| Transfer | minus | Moved to another branch, which records a matching Purchase-like entry |
| Return | minus | Goods returned to the vendor |

- Primary key: id.
- Foreign keys: stock_item_id → stock_items, vendor_id → vendors, voucher_id → vouchers, transfer_branch_id → branches, related_txn_id → stock_transactions, branch_id → branches.
- Unique: (tenant_id, id).
- Checks: quantity > 0; abs(quantity_effect) = quantity; Adjustment has a reason.
- Indexes: (stock_item_id, txn_date); (tenant_id, branch_id, txn_date); (vendor_id).
- RLS scope: tenant.
- Business rules: never changed or deleted; a mistake is corrected by an Adjustment; refused inside a Locked period (7.1.5).
- Retention: Financial for Purchase and Return, Operational for the rest.

7.1.10 meal_plans

Class: Standard. Purpose: named meal plans such as Full Day Meal, with the slots each includes. Entity: MealPlan.

| Column | Type | Null | Notes |
| hostel_id | bigint | No | Owning hostel (Amendments 7 and 8). NOT IMPLEMENTED |
| plan_code | varchar(30) | No |  |
| plan_name | varchar(100) | No |  |
| monthly_price_amount | numeric(18,2) | Yes | For mess and tiffin customers |

- Primary key: id.
- Unique: (tenant_id, plan_code), (tenant_id, id).
- RLS scope: tenant.
- Business rules: a plan includes one or more of the four meal slots; Full Day Meal includes all four and is a plan, not a fifth slot; plan changes apply to future dates only. Meal prices are separate from accommodation prices. The service categories of PRD Amendment 5 (Full Hostel, Only Stay, Only Food) are NOT IMPLEMENTED and have no table or column in this version. (Amendment 5)
- Amendment 6 (NOT IMPLEMENTED): the Hostel Owner controls the available plans and their slot combinations and prices; a price has a Hostel-level default and may be overridden by a Branch; a plan can be activated or deactivated; historical student pricing is preserved; authorization is permission-first. This table's single monthly_price_amount does not yet model Hostel defaults, Branch overrides or price history; that design is open.
- Amendment 7 (NOT IMPLEMENTED): Meal Plans belong to a Hostel; the Hostel Owner controls plans, combinations, default prices and activation; a Branch may override prices and control availability locally, never for another Hostel; historical student fees are preserved; authorization is permission-first with Tenant and Hostel isolation. This version does not model it: it has no hostels table, meal_plans is tenant-scoped with plan_code unique per tenant, and there is no Branch override or availability table.
- Amendment 8: adds the hostels table (2.1a) and meal_plans.hostel_id → hostels, superseding the "no hostels table" and "tenant-scoped" remarks above; tenant_id remains the RLS scope. Still open: whether plan_code is unique per hostel or per tenant, the Branch price override and availability tables, and how Hostel isolation is enforced below tenant RLS. Meal Plans are NOT IMPLEMENTED.
- Amendment 9 (NOT IMPLEMENTED): only Hostel-level authorized users create Meal Plans; a Branch cannot create plans or modify meal_plan_slots, and can only override prices and control availability locally; historical student pricing is preserved; authorization is permission-first with Tenant and Hostel isolation.
- Amendment 10 (NOT IMPLEMENTED): a plan the Hostel has deactivated cannot be reactivated or offered by any Branch; a Branch can deactivate an active Hostel plan locally; a deactivated plan cannot be selected for a new admission or subscription, while enrolled students retain their agreed meals and fees; authorization is permission-first with Tenant, Hostel and Branch isolation. This version has no Branch availability table and customer_meal_plans holds no agreed price, so neither rule is modelled yet.
- Amendment 11 (NOT IMPLEMENTED): a change to an active plan's meal combination creates a new version; existing students retain their originally agreed meals and fees and their agreements are never modified automatically; new students receive the new version; all versions are preserved; Tenant, Hostel and Branch isolation apply. "Plan changes apply to future dates only" above does not permit a combination change to alter an existing agreement. This version has no plan version table: meal_plan_slots and customer_meal_plans reference the plan itself.
- Retention: Operational.

Two tables complete the meal plan model. Both carry the standard columns and tenant RLS.

| Table | Columns | Keys and rules |
| meal_plan_slots | meal_plan_id, meal_slot (meal_slot_enum) | Unique (meal_plan_id, meal_slot) |
| customer_meal_plans | customer_id, meal_plan_id, lunch_location (lunch_location_enum, nullable), effective_from, effective_to (nullable) | Exclusion constraint so one customer's plan periods never overlap (uses btree_gist); the daily meal_eligibility rows are generated from this table; index (customer_id, effective_from) |

7.1.11 consents

Class: Standard. Purpose: record of each consent given, with version and expiry. Entity: Consent.

| Column | Type | Null | Notes |
| customer_id | bigint | No | Whose consent |
| consent_type | consent_type_enum | No | Parent, Medical, EmergencyTreatment, HostelRules, PrivacyPolicy |
| consent_version | varchar(20) | No | Version of the text accepted |
| accepted_by_guardian_id | bigint | Yes | Guardian who accepted |
| recorded_by_user_id | bigint | Yes | Staff member who recorded it on paper |
| accepted_at | timestamptz | No |  |
| expiry_date | date | Yes |  |
| consent_status | consent_status_enum | No | Active, Expired, Revoked |
| revoked_at | timestamptz | Yes |  |
| revoke_reason | varchar(300) | Yes |  |

- Primary key: id.
- Foreign keys: customer_id → customers, accepted_by_guardian_id → guardians, recorded_by_user_id → users.
- Unique: (customer_id, consent_type, consent_version), (tenant_id, id).
- Checks: at least one of accepted_by_guardian_id, recorded_by_user_id is set; a Revoked row has revoked_at.
- Indexes: (customer_id, consent_type); (tenant_id, consent_status, expiry_date).
- RLS scope: tenant.
- Business rules: accepted consent is never edited, only revoked or superseded by a new version; CRM retention and alumni features use only customers with an Active consent of the right type.
- Retention: Operational; kept as proof for as long as the customer's records are kept.

7.1.12 user_sessions

Class: Standard, with tenant_id nullable. Purpose: every login session, so sessions can be refreshed, tracked and revoked. Entity: UserSession. Access tokens are short-lived JWTs that carry the session key; the refresh token is stored only as a hash.

| Column | Type | Null | Notes |
| user_id | bigint | No |  |
| session_key | uuid | No | Carried in the access token as the session id |
| token_family_id | uuid | No | Groups a refresh token with the tokens that replaced it |
| refresh_token_hash | varchar(128) | No | Hash of the current refresh token; the token itself is never stored |
| replaced_by_session_id | bigint | Yes | Next session in the rotation chain |
| expires_at | timestamptz | No |  |
| last_used_at | timestamptz | Yes |  |
| revoked_at | timestamptz | Yes |  |
| revoke_reason | session_revoke_reason_enum | Yes | Logout, RoleChanged, UserLocked, UserExited, PasswordChanged, TokenReuseDetected, AdminRevoked, Expired |
| ip_address | inet | Yes |  |
| user_agent | varchar(300) | Yes |  |

- Primary key: id.
- Foreign keys: user_id → users, replaced_by_session_id → user_sessions.
- Unique: session_key; refresh_token_hash.
- Checks: a row with revoked_at has a revoke_reason.
- Indexes: partial index on (user_id) where revoked_at is null for active sessions; (token_family_id); (expires_at) for cleanup.
- RLS scope: tenant; rows with null tenant_id (platform users) are visible to platform roles only.
- Business rules:
  - Refresh tokens rotate: each refresh creates a new row and revokes the old one.
  - If a revoked refresh token is presented again, the whole token_family_id is revoked (reason TokenReuseDetected).
  - Changing a user's role, locking, exiting or resetting the password revokes all that user's sessions in the same transaction.
  - On every request the server confirms the session in the token is not revoked; a cache may hold the result for seconds only.
  - Session lifetimes come from the platform security settings defined in the Application Architecture Specification.
- Retention: Operational; expired and revoked rows are purged after a short period (length pending #10). The revocation itself is already in the audit log (UserSessionInvalidated).

7.1.13 bed_shift_history

Class: Append-only, branch-scoped. Purpose: every bed or room move of a resident, with effective date and fee effect. Entity: BedShiftHistory (PRD M2.4).

| Column | Type | Null | Notes |
| admission_id | bigint | No |  |
| customer_id | bigint | No |  |
| from_bed_id | bigint | Yes | Null for the first allocation |
| to_bed_id | bigint | No |  |
| effective_date | date | No |  |
| fee_effective_mode | fee_effective_mode_enum | No | Immediate, NextBillingCycle, Custom |
| fee_adjustment_amount | numeric(18,2) | No | Default 0; positive is a debit, negative a credit |
| adjustment_voucher_id | bigint | Yes | Journal voucher for the fee adjustment |
| shift_reason | varchar(300) | Yes | Mandatory when from_bed_id is set |
| approved_by | bigint | Yes | Warden, Owner, or Assistant Warden within floor scope |
| handover_approved_by | bigint | Yes | Inspection approval for the vacated bed |
| handover_approved_at | timestamptz | Yes |  |

- Primary key: id.
- Foreign keys: admission_id → admissions, customer_id → customers, from_bed_id and to_bed_id → beds, adjustment_voucher_id → vouchers, approved_by and handover_approved_by → users, branch_id → branches.
- Unique: (tenant_id, id).
- Checks: from_bed_id <> to_bed_id.
- Indexes: (admission_id, effective_date); (customer_id); (from_bed_id); (to_bed_id, effective_date) for past occupancy of a bed.
- RLS scope: tenant.
- Business rules: a row is written in the same transaction that updates admissions.bed_id and the two bed states; the vacated bed turns Blue until the inspection passes; past occupancy of any bed is answered from this table plus admissions; a wrong shift is corrected by another shift, never by editing a row.
- Retention: Operational; the adjustment voucher keeps its Financial retention.

7.1.14 discount_requests

Class: Standard, branch-scoped. Purpose: staff request and Owner decision for a fee discount in Phase 1, before the central approval engine exists. Entity: DiscountRequest.

| Column | Type | Null | Notes |
| customer_id | bigint | No |  |
| admission_id | bigint | No |  |
| fee_installment_id | bigint | Yes | Null when the discount covers the whole fee |
| requested_amount | numeric(18,2) | No |  |
| discount_reason | discount_reason_enum | No | Siblings, OneTimePayment, Other |
| reason_note | varchar(300) | Yes | Mandatory when the reason is Other |
| request_status | approval_status_enum | No | Requested, UnderReview, Approved, Rejected |
| approver_id | bigint | Yes | Owner |
| approved_amount | numeric(18,2) | Yes |  |
| decision_comment | text | Yes | Mandatory on Rejected |
| decided_at | timestamptz | Yes |  |
| applied_voucher_id | bigint | Yes | Journal voucher that posted the discount |

- Primary key: id.
- Foreign keys: customer_id, admission_id, fee_installment_id, applied_voucher_id → their tables; approver_id → users; branch_id → branches.
- Unique: (tenant_id, id); partial unique on (fee_installment_id) where status is Requested or UnderReview, so an installment has one open request.
- Checks: requested_amount > 0; approved_amount <= requested_amount; the approver differs from created_by.
- Indexes: (tenant_id, request_status); (customer_id); (admission_id).
- RLS scope: tenant.
- Business rules: only the Owner approves; approval sets fee_installments.discount_amount and posts the journal voucher in one transaction; events DiscountRequested, DiscountApproved and DiscountRejected are audited with a reason. In Phase 2 these rows move into approval_requests with type Discount.
- Retention: Financial.

A small companion table, penalty_waivers (standard columns, branch-scoped, tenant RLS), records Owner waivers of penalties:

| Column | Type | Null | Notes |
| fee_installment_id | bigint | No |  |
| waived_amount | numeric(18,2) | No | Greater than 0 and not more than the installment's penalty_amount |
| waiver_note | text | No | Mandatory |
| waived_by | bigint | No | Owner only |
| reversal_voucher_id | bigint | No | Reversal voucher posted with the waiver |

Index (fee_installment_id). A waiver is never edited; an error is corrected by a new voucher.

7.1.15 branch_settings

Class: Standard, branch-scoped, one row per branch. Purpose: operational settings that can differ between branches of one tenant, so the branches table stays small. Entity: BranchSetting. The structural flat-mode switch stays on branches because it shapes the property hierarchy.

| Column | Type | Null | Notes |
| time_zone | varchar(50) | No | Superseded by Amendment 12: the time zone is held on hostels (2.1a), not on branch_settings. Not implemented here |
| enabled_attendance_sources | attendance_source_enum[] | No | Which scan methods the branch uses |
| is_night_roll_call_enabled | boolean | No |  |
| late_return_grace_minutes | smallint | No | Default 0 |
| alert_parent_on_out | boolean | No |  |
| alert_parent_on_in | boolean | No |  |
| alert_parent_on_late | boolean | No |  |
| breakfast_cutoff_time | time | Yes | Kitchen cut-off per slot |
| lunch_cutoff_time | time | Yes |  |
| evening_snacks_cutoff_time | time | Yes |  |
| dinner_cutoff_time | time | Yes |  |
| school_start_time | time | Yes | Used for lunch routing |
| school_end_time | time | Yes |  |
| visiting_hours_start | time | Yes |  |
| visiting_hours_end | time | Yes | Visitors inside after this time raise an overstay alert |
| token_hold_days | smallint | Yes | Default days a token keeps a bed |
| staff_auto_lock_days | smallint | Yes | Default N for the unexcused-absence rule |
| extra_settings | jsonb | Yes | Room for future settings without a schema change |
| evening_return_cutoff_time | time | Yes | Time of day by which residents must be back (Amendment 1). An In event later than this plus the grace minutes is recorded as Late |

- Primary key: id.
- Foreign keys: branch_id → branches.
- Unique: (branch_id), (tenant_id, id).
- Checks: cut-off and visiting-hour times are set in pairs where a pair applies; the day counts are positive.
- Indexes: the unique index only.
- RLS scope: tenant.
- Business rules: a row is created together with its branch; only the Owner changes it, and every change is audited; changes to kitchen cut-offs apply to future dates only.
- Retention: Operational; life of the tenant.

7.1.16 outbox_messages

Class: Technical, with tenant_id nullable. Purpose: events waiting for after-commit handlers such as notifications and analytics (AAS 5.2). Entity: OutboxMessage. Technical tables are not business records: a maintenance role purges processed rows after the retention period, which is the only exception to the no-delete rule.

| Column | Type | Null | Notes |
| tenant_id | bigint | Yes | Null for platform events |
| branch_id | bigint | Yes |  |
| event_id | uuid | No | Event envelope id; handlers use it to ignore repeats |
| event_name | varchar(100) | No | Name from Appendix M |
| event_version | smallint | No | Default 1 |
| entity_type | varchar(50) | Yes |  |
| entity_id | bigint | Yes |  |
| actor_id | bigint | Yes |  |
| occurred_at | timestamptz | No |  |
| payload | jsonb | No |  |
| outbox_status | outbox_status_enum | No | Pending, Processed, Dead |
| attempt_count | smallint | No | Default 0 |
| next_attempt_at | timestamptz | No | Default now() |
| processed_at | timestamptz | Yes |  |
| last_error | text | Yes |  |

Standard columns id, created_at, row_version also apply.

- Primary key: id.
- Foreign keys: tenant_id → tenants, branch_id → branches, actor_id → users.
- Unique: event_id.
- Checks: attempt_count >= 0; a Processed row has processed_at.
- Indexes: partial index on (next_attempt_at) where outbox_status = 'Pending' for the dispatcher; (tenant_id, occurred_at); partial index on (outbox_status) where Dead for alerts.
- RLS scope: tenant for normal roles. The worker role may read Pending rows of all tenants to dispatch them, then sets the tenant context before running each handler.
- Business rules: a row is written in the same transaction as the change that raised the event; the dispatcher takes rows with row locks that skip rows held by another worker; delivery is at least once; after the maximum number of attempts the row becomes Dead and raises an alert.
- Retention: Operational. Processed rows are kept only for a short period (length pending #12); Dead rows are kept until someone resolves them.

7.1.17 number_sequences

Class: Technical, with tenant_id nullable. Purpose: the next number for codes that must never repeat: customer codes, voucher numbers, lead numbers, employee codes, subscription invoices (AAS 4.5). Entity: NumberSequence.

| Column | Type | Null | Notes |
| tenant_id | bigint | Yes | Null for platform sequences such as subscription invoices |
| branch_id | bigint | Yes | Set where numbering is per branch, such as vouchers |
| sequence_type | sequence_type_enum | No | CustomerCode, ReceiptVoucher, PaymentVoucher, JournalVoucher, ContraVoucher, LeadNumber, EmployeeCode, SubscriptionInvoice |
| period_key | varchar(20) | Yes | Reserved for sequences that restart each period; null today |
| last_value | bigint | No | Default 0 |

Standard columns id, created_at, updated_at, row_version also apply.

- Primary key: id.
- Foreign keys: tenant_id → tenants, branch_id → branches.
- Unique: unique index on (coalesce(tenant_id, 0), coalesce(branch_id, 0), sequence_type, coalesce(period_key, '')).
- Checks: last_value >= 0.
- Indexes: the unique index only.
- RLS scope: tenant; rows with null tenant_id are platform only.
- Business rules: the row is locked with SELECT ... FOR UPDATE, incremented and used inside the transaction of the business record; if that transaction rolls back, the increment rolls back with it, so numbers have no gaps and are never reused; the row is never deleted or reset.
- Retention: permanent.

7.1.18 idempotency_keys

Class: Technical. Purpose: makes a repeated payment, voucher or similar request return the first result instead of acting twice (AAS 4.5). Entity: IdempotencyKey.

| Column | Type | Null | Notes |
| user_id | bigint | No |  |
| idempotency_key | varchar(100) | No | Sent by the client with the request |
| endpoint | varchar(200) | No |  |
| request_hash | varchar(64) | No | Hash of the request body |
| response_status | smallint | Yes | Null while the first request is still running |
| response_body | jsonb | Yes |  |
| expires_at | timestamptz | No | Working proposal: 48 hours after creation |

Standard columns id, tenant_id, created_at also apply.

- Primary key: id.
- Foreign keys: tenant_id → tenants, user_id → users.
- Unique: (tenant_id, user_id, idempotency_key).
- Indexes: (expires_at) for the purge job.
- RLS scope: tenant.
- Business rules: the first request inserts the row before doing the work; a repeat with the same key and the same hash gets the stored response; the same key with a different hash is refused as a conflict; expired rows are purged.
- Retention: Operational; short (working proposal 48 hours).

7.1.19 tenant_settings

Class: Standard, one row per tenant. Purpose: tenant-wide settings that are not branch-specific. Entity: TenantSetting.

| Column | Type | Null | Notes |
| audit_policy | jsonb | No | For each Conditional event of Appendix N, whether it is audited; default all on |
| default_language | varchar(10) | No | Default en |
| currency_code | char(3) | No | Default INR |
| extra_settings | jsonb | Yes | Room for future settings without a schema change |

- Primary key: id.
- Foreign keys: tenant_id → tenants.
- Unique: (tenant_id).
- Checks: audit_policy may list only events that are Conditional in Appendix N; events marked Yes cannot be switched off.
- Indexes: the unique index only.
- RLS scope: tenant.
- Business rules: created together with the tenant; only the Owner changes the audit policy, and each change is audited; branch-specific settings stay in branch_settings.
- Retention: Operational; life of the tenant.

7.1.20 password_reset_tokens

Class: Technical, with tenant_id nullable. Purpose: single-use tokens and one-time codes for resetting a forgotten password (AAS 3.2). Entity: PasswordResetToken. Added by Amendment 1. Expired rows are purged by the maintenance role.

| Column | Type | Null | Notes |
| user_id | bigint | No |  |
| token_hash | varchar(128) | No | Hash of the link token or one-time code; the value itself is never stored |
| delivery_channel | notification_channel_enum | No | Sms or Email |
| is_one_time_code | boolean | No | True for a short numeric code, false for a link token |
| expires_at | timestamptz | No | Working proposal: 30 minutes for a link, 10 minutes for a code |
| used_at | timestamptz | Yes |  |
| attempt_count | smallint | No | Default 0; wrong code entries |
| requested_ip | inet | Yes |  |

Standard columns id, tenant_id, created_at also apply.

- Primary key: id.
- Foreign keys: user_id → users.
- Unique: token_hash.
- Checks: attempt_count >= 0; a used row has used_at.
- Indexes: partial index on (user_id) where used_at is null; (expires_at) for the purge job.
- RLS scope: tenant; rows with null tenant_id (platform users) are visible to platform roles only.
- Business rules: single use; a new request invalidates the user's earlier unused tokens; a code allows at most 5 wrong attempts (working proposal); a successful reset sets used_at, saves the new password hash and revokes all of the user's sessions in the same transaction; the request answer never reveals whether the user exists.
- Retention: Operational; purged shortly after expiry (length pending #10).

7.1.21 Built-in System Ledgers

Every tenant is provisioned with these ledgers, under system account heads. Each carries a system_role (system_ledger_role_enum), and Accounting finds the ledger for a posting by that role, so no posting depends on a ledger name. Added by Amendment 1.

| System role | Account head type | Normal balance | Used for |
| Cash | Asset | Debit | Cash receipts and payments |
| Bank | Asset | Debit | Default bank ledger for bank transfer, UPI, cheque and card payments |
| AccountsReceivable | Asset | Debit | Fees due from customers (installments, penalties) |
| FeeIncome | Income | Credit | Fee revenue |
| PenaltyIncome | Income | Credit | Late-payment and cheque-bounce penalties |
| FineIncome | Income | Credit | Incident fines recovered |
| DamageRecoveryIncome | Income | Credit | Damage recovered from deposits |
| DiscountAllowed | Expense | Debit | Approved discounts |
| SecurityDepositLiability | Liability | Credit | Refundable security deposits |
| TokenAdvanceLiability | Liability | Credit | Token amounts held before admission is confirmed |
| StockInHand | Asset | Debit | Value of ration and grocery stock held (Amendment 4) |
| RationExpense | Expense | Debit | Cost of stock issued and consumed (Amendment 4) |
| VendorPayable | Liability | Credit | Control ledger for amounts owed to vendors; each vendor's own ledger sits under the same account head (Amendment 4) |

- Exactly one ledger per role per tenant (the partial unique index of 4.6). A system ledger cannot be deactivated, deleted or moved to another account head type.
- Payment mode decides the ledger: Cash uses Cash; BankTransfer, Upi, Cheque and Card use Bank, or another bank ledger when a request names one.
- A tenant may add more bank and expense ledgers; only these roles are built in.
- The balance sheet presents the two Liability ledgers as liabilities, never as income (PRD M3.2).
- Whether installments post to AccountsReceivable when generated, or income only when paid, is Open Item #13 (a chartered accountant's decision). These ledgers support both choices.

7.2 Frozen Enumerations

The enums marked "enum to add" in Sections 2 to 6 and those used by 7.1 are frozen here. They are added to PRD Appendix K (part 2) and are part of version 1.0. Values are PascalCase and are not changed without a new version.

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

Meaning of audit_scope_enum: the scope says where the audit row belongs, not who acted.

| Value | Belongs to | Visible to |
| Tenant | Actions on a tenant's own data, including actions by the System actor inside that tenant (for example StaffAutoLocked) | The tenant's Owner and permitted roles, and platform roles |
| Platform | Platform administration: tenants, plans, subscriptions | Platform roles only |
| SupportAccess | Support access requests and what happens during granted access | Platform roles only |
| System | Platform-level automated jobs not tied to one tenant | Platform roles only |

7.3 Locked Architecture Decisions

| # | Decision | Status |
| 1 | Composite tenant foreign keys. Relationships between tenant tables use (tenant_id, parent_id) referencing (tenant_id, id), so a row can never point to another tenant's row | Locked |
| 2 | Flat mode is a branch-level setting (branches.is_flat_mode_enabled), because two branches of one tenant can have different layouts | Locked |
| 3 | One audit table with audit_scope (Tenant, Platform, SupportAccess, System) instead of separate tenant, platform and support tables | Locked |
| 4 | Monthly partitioning: design for it, implement later. The tables are built partition-ready now; partitioning is switched on only when pilot data and real growth justify it | Locked as design; switch-on pending #12 |

Partition-ready rules for audit_logs, attendance_logs and meal_eligibility (and later notifications and stock_transactions):

- The partition column (created_at, event_time or meal_date) is NOT NULL and always present in date filters.
- Every index on these tables starts with tenant_id and includes the partition column where it helps.
- No other table has a foreign key into these tables. The one self-reference, attendance_logs.corrects_log_id, is checked by the application and a trigger instead of a database foreign key when partitioning is switched on.
- When partitioning is switched on, the primary key becomes (id, partition column) through a planned migration, and monthly partitions are created ahead of time by a scheduled job.
- The switch-on trigger is a measured threshold from the pilot and load test (Open Item #12), for example the row count or query time of one table.

7.4 Differences from Earlier PRD Text

| Earlier text | This specification | Reason |
| PRD G1 TIMESTAMP | timestamptz in UTC | Avoids time zone errors across branches |
| PRD G2 customer.current_status | Column removed; status is derived | Appendix K has no customer status enum, and type plus latest admission already carries it |
| PRD G2 audit_log.action_time and C1 index on created_at | One column, created_at | Avoids two timestamps that could disagree |
| PRD G2 JSON | jsonb | Indexable and validated |
| PRD G2 singular table names | Plural names | Open Item #5 |
| Appendix N Platform Audit Log | One table, audit_scope of Platform, SupportAccess or System | Decision 3 in 7.3 |
| Appendix K lists enums by value only | 35 enums added in 7.2, mirrored in Appendix K part 2 | Needed by the tables |
| Table list at first freeze of v1.0 | Four tables added to v1.0 on approval of the Application Architecture Specification: outbox_messages, number_sequences, idempotency_keys, tenant_settings (7.1.16 to 7.1.19) | Needed by the outbox, safe numbering, repeat-safe requests and the tenant audit policy |
| v1.0 plus the four architecture tables | Amendment 1 (December 2026): table password_reset_tokens (7.1.20); built-in system ledgers and ledgers.system_role (7.1.21, 4.6); leave_requests.approval_status and a leave_status that is empty until Approved (3.2); vouchers.payment_mode (4.4); branch_settings.evening_return_cutoff_time (7.1.15); three new enums | Gaps found while writing the API Specification; nothing else in the frozen baseline changes |
| Amendment 1 baseline | Amendment 2 (December 2026): support_access_requests gains requested_minutes and approval_deadline_at (5.2); subscription_plans gains grace_days and read_only_days (6.1) | Gaps found while writing API Sections 13 and 14 (G-10 needed no table change; the event is in Appendix M and N) |
| Amendment 2 baseline | Amendment 4 (December 2026): customers gain education_institution_name, education_level and class_or_batch (2.8); container_deliveries gains delivered_quantity and returned_quantity (3.4); stock_items gains average_cost_amount (7.1.8); the system ledgers gain StockInHand, RationExpense and VendorPayable (7.1.21); education_level_enum added | Gaps found while writing API Section 6; the meal-state change and the new event are in the PRD appendices |
| Amendment 4 baseline | Amendment 5 (December 2026): the "Stay Plan" is named Full Day Meal (7.1.10); wording only, with no table, column or enum change. Service categories are defined in the PRD and are NOT IMPLEMENTED | Business decision approved by Raj |
| Amendment 5 baseline | Amendment 6 (December 2026): Owner-controlled Meal Plans with Hostel default and Branch override pricing (7.1.10); NOT IMPLEMENTED, with no table, column or enum change yet | Business decision approved by Raj |
| Amendment 6 baseline | Amendment 7 (December 2026): Meal Plans are scoped to a Hostel, with Branch price override and local availability (7.1.10); NOT IMPLEMENTED, with no table, column or enum change yet | Business decision approved by Raj |
| Amendment 7 baseline | Amendment 8 (December 2026): hostels table added (2.1a); branches.hostel_id (2.2); meal_plans.hostel_id (7.1.10, NOT IMPLEMENTED) | Alignment with the approved Tenant → Hostel → Branch hierarchy; no new business rule |
| Amendment 8 baseline | Amendment 9 (December 2026): Branch restrictions on Meal Plans (7.1.10): no plan creation or combination changes; price override and availability only. NOT IMPLEMENTED, with no table, column or enum change | Business decision approved by Raj |
| Amendment 9 baseline | Amendment 10 (December 2026): Meal Plan activation rules for Hostel and Branch, and retention for enrolled students (7.1.10). NOT IMPLEMENTED, with no table, column or enum change yet | Business decision approved by Raj |
| Amendment 10 baseline | Amendment 11 (December 2026): Meal Plan versioning for combination changes (7.1.10). NOT IMPLEMENTED, with no table, column or enum change yet | Business decision approved by Raj |
| Amendment 11 baseline | Amendment 12 (December 2026): the time zone is a Hostel property, hostels.time_zone varchar(64), default Asia/Kolkata (2.1a); branch_settings.time_zone is superseded (7.1.15). Implemented | Business decision approved by Raj |

7.5 Future Design Considerations

Nothing here blocks the pilot MVP or version 1.0. These tables belong to later sprints and are specified when those sprints are planned.

| Table | Needed for | Sprint |
| customer_branch_transfers | Branch transfer history | 12 |
| notification_templates | Template store for the notification engine | 11 |
| staff_payroll, staff_advances | Payroll, salary advances and deductions (PRD M5.2) | After the pilot |
| import_batches, backup_runs | Migration center and backup history | After the pilot |
| communication_logs, referral and alumni tables | CRM timeline, referral analytics, alumni (PRD E2, E8) | After the pilot |
| assets, asset_tags, default_fine_rules | Room, bed, furniture and container assets with tags, and default fine rules used to suggest a fine for damage (PRD M2.4); until then the Warden types the suggested amount | After the pilot |
