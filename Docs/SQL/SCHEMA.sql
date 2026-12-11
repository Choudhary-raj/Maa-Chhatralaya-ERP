-- ============================================================================
-- Maa Chhatralaya Management Software (SaaS-Ready)
-- Complete Master Database Schema v1.6 / v1.7-Ready (PostgreSQL 16+)
-- Includes Full v1.5 Baseline + v1.6 Privacy Engine & Support Access Audit
-- v6 Updates:
--   1. ENUM types for admission_status_enum, customer_type_enum, and
--      stock_txn_type_enum
--   2. High-volume performance indexes on attendance_logs, audit_logs,
--      and notifications
-- v7 Updates (Analytics Layer - Materialized Views):
--   - mv_dashboard_occupancy: Live/aggregate bed occupancy summary per tenant
--   - mv_meal_counts: Meal eligibility & extra plate counts per date/slot
--   - mv_outstanding_fees: Fee installment dues & collection summary
--   - mv_daily_revenue: Daily fee collection & voucher debit/credit summary
--   Note: Refresh periodically via REFRESH MATERIALIZED VIEW CONCURRENTLY ...
--         when analytics/reporting workload scales.
-- ============================================================================

CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
CREATE EXTENSION IF NOT EXISTS "pgcrypto";

-- ----------------------------------------------------------------------------
-- 1. ENUM TYPES
-- ----------------------------------------------------------------------------
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'business_mode_enum') THEN
        CREATE TYPE business_mode_enum AS ENUM ('ONLY_HOSTEL', 'ONLY_MESS', 'COMBINED');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'privacy_mode_enum') THEN
        CREATE TYPE privacy_mode_enum AS ENUM ('FULL', 'MASKED', 'APPROVAL');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'support_access_status_enum') THEN
        CREATE TYPE support_access_status_enum AS ENUM (
            'PENDING', 'APPROVED', 'REJECTED', 'ACTIVE', 'EXPIRED', 'REVOKED'
        );
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'bed_status_enum') THEN
        CREATE TYPE bed_status_enum AS ENUM ('GREEN', 'YELLOW', 'RED', 'BLUE', 'GREY');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'gender_lock_enum') THEN
        CREATE TYPE gender_lock_enum AS ENUM ('BOYS', 'GIRLS', 'UNLOCKED');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'admission_status_enum') THEN
        CREATE TYPE admission_status_enum AS ENUM (
            'ENQUIRY', 'APPLICATION_CREATED', 'RESERVED', 'VERIFICATION_PENDING',
            'ADMISSION_CONFIRMED', 'WAITING_FOR_CHECK_IN', 'ACTIVE_RESIDENT',
            'ON_LEAVE', 'EXIT_PROCESS', 'CHECKED_OUT', 'ARCHIVED', 'CANCELLED'
        );
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'customer_type_enum') THEN
        CREATE TYPE customer_type_enum AS ENUM (
            'HOSTEL_RESIDENT', 'MESS_ONLY_MEMBER', 'BOTH_RESIDENT_AND_MESS'
        );
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'stock_txn_type_enum') THEN
        CREATE TYPE stock_txn_type_enum AS ENUM (
            'PURCHASE_IN', 'CONSUMPTION_OUT', 'ADJUSTMENT_IN', 'ADJUSTMENT_OUT',
            'RETURN_TO_VENDOR', 'TRANSFER'
        );
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'pdc_status_enum') THEN
        CREATE TYPE pdc_status_enum AS ENUM (
            'CREATED', 'PENDING_DEPOSIT', 'UNDER_CLEARANCE', 'CLEARED',
            'BOUNCED', 'REPLACED', 'CANCELLED'
        );
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'deposit_status_enum') THEN
        CREATE TYPE deposit_status_enum AS ENUM (
            'NOT_COLLECTED', 'COLLECTED', 'UNDER_SETTLEMENT', 'DAMAGE_ADJUSTED',
            'FEE_ADJUSTED', 'REFUND_CALCULATED', 'REFUNDED', 'CLOSED'
        );
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'leave_status_enum') THEN
        CREATE TYPE leave_status_enum AS ENUM (
            'APPLIED', 'APPROVED', 'REJECTED', 'OUT', 'RETURNED_EARLY',
            'EXPECTED_RETURN_PASSED', 'OVERDUE', 'ACTUAL_RETURN',
            'AUTO_EXCLUDED', 'MISSED'
        );
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'attendance_status_enum') THEN
        CREATE TYPE attendance_status_enum AS ENUM (
            'PRESENT', 'ABSENT', 'LEAVE', 'OUT_PASS'
        );
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'installment_status_enum') THEN
        CREATE TYPE installment_status_enum AS ENUM (
            'PENDING', 'PARTIAL', 'PAID', 'OVERDUE', 'WAIVED', 'CANCELLED'
        );
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'notification_delivery_status_enum') THEN
        CREATE TYPE notification_delivery_status_enum AS ENUM (
            'PENDING', 'QUEUED', 'SENT', 'DELIVERED', 'FAILED', 'RETRYING'
        );
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'voucher_type_enum') THEN
        CREATE TYPE voucher_type_enum AS ENUM (
            'RECEIPT_RV', 'PAYMENT_PV', 'JOURNAL_JV', 'CONTRA_CV'
        );
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'meal_slot_enum') THEN
        CREATE TYPE meal_slot_enum AS ENUM (
            'BREAKFAST', 'LUNCH', 'SNACKS', 'DINNER'
        );
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'delivery_mode_enum') THEN
        CREATE TYPE delivery_mode_enum AS ENUM (
            'HOSTEL_DINING', 'BULK_CONTAINER', 'INDIVIDUAL_TIFFIN'
        );
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'notification_channel_enum') THEN
        CREATE TYPE notification_channel_enum AS ENUM (
            'SMS', 'WHATSAPP', 'EMAIL', 'IN_APP'
        );
    END IF;
END
$$;

-- ----------------------------------------------------------------------------
-- 2. MULTI-TENANCY & GOVERNANCE / PRIVACY ENGINE (v1.6)
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS tenants (
    tenant_id                   BIGSERIAL PRIMARY KEY,
    tenant_code                 VARCHAR(32) NOT NULL UNIQUE,
    organization_name           VARCHAR(255) NOT NULL,
    business_mode               business_mode_enum NOT NULL DEFAULT 'COMBINED',
    flat_mode_enabled           BOOLEAN NOT NULL DEFAULT TRUE,
    is_active                   BOOLEAN NOT NULL DEFAULT TRUE,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS tenant_privacy_settings (
    privacy_setting_id          BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL UNIQUE,
    default_privacy_mode        privacy_mode_enum NOT NULL DEFAULT 'MASKED',
    require_owner_approval      BOOLEAN NOT NULL DEFAULT FALSE,
    mask_pii_fields             BOOLEAN NOT NULL DEFAULT TRUE,
    mask_financial_summary      BOOLEAN NOT NULL DEFAULT FALSE,
    updated_by_user_id          BIGINT,
    updated_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_tenant_privacy_tenant FOREIGN KEY (tenant_id)
        REFERENCES tenants (tenant_id) ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS support_access_requests (
    request_id                  BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    privacy_mode                privacy_mode_enum NOT NULL,
    status                      support_access_status_enum NOT NULL DEFAULT 'PENDING',
    requested_by                BIGINT NOT NULL,
    approved_by                 BIGINT,
    reason                      TEXT NOT NULL CHECK (char_length(trim(reason)) >= 5),
    requested_at                TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    approved_at                 TIMESTAMPTZ,
    expires_at                  TIMESTAMPTZ,
    audit_scope                 VARCHAR(32) NOT NULL DEFAULT 'PLATFORM_SUPER_ADMIN'
                                CHECK (audit_scope = 'PLATFORM_SUPER_ADMIN'),
    CONSTRAINT fk_support_req_tenant FOREIGN KEY (tenant_id)
        REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT chk_support_req_approval_consistency CHECK (
        (privacy_mode <> 'APPROVAL')
        OR (status <> 'APPROVED')
        OR (approved_by IS NOT NULL AND approved_at IS NOT NULL)
    )
);

CREATE INDEX IF NOT EXISTS idx_support_access_requests_tenant_status
    ON support_access_requests (tenant_id, status, requested_at DESC);

-- ----------------------------------------------------------------------------
-- 3. BRANCHES, ROLES, USERS & SESSION / API SECURITY
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS branches (
    branch_id                   BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    branch_code                 VARCHAR(32) NOT NULL,
    branch_name                 VARCHAR(128) NOT NULL,
    address                     TEXT,
    city                        VARCHAR(64),
    state                       VARCHAR(64),
    pincode                     VARCHAR(16),
    is_active                   BOOLEAN NOT NULL DEFAULT TRUE,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_branch_tenant FOREIGN KEY (tenant_id)
        REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT uq_tenant_branch_code UNIQUE (tenant_id, branch_code)
);

CREATE TABLE IF NOT EXISTS system_roles (
    role_id                     BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT,
    role_code                   VARCHAR(64) NOT NULL,
    role_name                   VARCHAR(64) NOT NULL,
    permissions                 JSONB NOT NULL DEFAULT '{}'::jsonb,
    is_system_role              BOOLEAN NOT NULL DEFAULT FALSE,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT uq_tenant_role_code UNIQUE (tenant_id, role_code)
);

CREATE INDEX IF NOT EXISTS idx_system_roles_tenant
    ON system_roles (tenant_id);

CREATE TABLE IF NOT EXISTS users (
    user_id                     BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    username                    VARCHAR(64) NOT NULL,
    full_name                   VARCHAR(128) NOT NULL,
    email                       VARCHAR(128),
    phone                       VARCHAR(32),
    password_hash               TEXT NOT NULL,
    role_id                     BIGINT NOT NULL,
    assigned_branch_id          BIGINT,
    floor_scope_assigned        INT[],
    is_active                   BOOLEAN NOT NULL DEFAULT TRUE,
    auto_locked                 BOOLEAN NOT NULL DEFAULT FALSE,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_user_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_user_role FOREIGN KEY (role_id) REFERENCES system_roles (role_id) ON DELETE RESTRICT,
    CONSTRAINT fk_user_branch FOREIGN KEY (assigned_branch_id) REFERENCES branches (branch_id) ON DELETE RESTRICT,
    CONSTRAINT uq_tenant_username UNIQUE (tenant_id, username)
);

CREATE TABLE IF NOT EXISTS user_sessions (
    session_id                  UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    tenant_id                   BIGINT NOT NULL,
    user_id                     BIGINT NOT NULL,
    refresh_token_hash          TEXT NOT NULL,
    device_info                 TEXT,
    ip_address                  INET,
    is_revoked                  BOOLEAN NOT NULL DEFAULT FALSE,
    expires_at                  TIMESTAMPTZ NOT NULL,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    last_seen_at                TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_session_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_session_user FOREIGN KEY (user_id) REFERENCES users (user_id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS login_audit (
    login_audit_id              BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT,
    user_id                     BIGINT,
    username_attempted          VARCHAR(64) NOT NULL,
    login_success               BOOLEAN NOT NULL,
    failure_reason              VARCHAR(128),
    ip_address                  INET,
    user_agent                  TEXT,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS api_request_log (
    request_log_id              BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT,
    user_id                     BIGINT,
    session_id                  UUID,
    http_method                 VARCHAR(16) NOT NULL,
    endpoint_path               TEXT NOT NULL,
    status_code                 INT NOT NULL,
    duration_ms                 INT NOT NULL DEFAULT 0,
    ip_address                  INET,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- ----------------------------------------------------------------------------
-- 4. 5-LEVEL PROPERTY HIERARCHY & LIVE BED MAP
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS buildings (
    building_id                 BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    branch_id                   BIGINT NOT NULL,
    building_name               VARCHAR(128) NOT NULL,
    gender_lock                 gender_lock_enum NOT NULL DEFAULT 'UNLOCKED',
    CONSTRAINT fk_bldg_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_bldg_branch FOREIGN KEY (branch_id) REFERENCES branches (branch_id) ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS floors (
    floor_id                    BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    building_id                 BIGINT NOT NULL,
    floor_number                INT NOT NULL,
    floor_name                  VARCHAR(64),
    gender_lock                 gender_lock_enum NOT NULL DEFAULT 'UNLOCKED',
    CONSTRAINT fk_floor_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_floor_bldg FOREIGN KEY (building_id) REFERENCES buildings (building_id) ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS flats (
    flat_id                     BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    floor_id                    BIGINT NOT NULL,
    flat_number                 VARCHAR(32) NOT NULL,
    CONSTRAINT fk_flat_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_flat_floor FOREIGN KEY (floor_id) REFERENCES floors (floor_id) ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS rooms (
    room_id                     BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    floor_id                    BIGINT NOT NULL,
    flat_id                     BIGINT,
    room_number                 VARCHAR(32) NOT NULL,
    capacity                    INT NOT NULL DEFAULT 2,
    is_ac                       BOOLEAN NOT NULL DEFAULT FALSE,
    gender_lock                 gender_lock_enum NOT NULL DEFAULT 'UNLOCKED',
    CONSTRAINT fk_room_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_room_floor FOREIGN KEY (floor_id) REFERENCES floors (floor_id) ON DELETE RESTRICT,
    CONSTRAINT fk_room_flat FOREIGN KEY (flat_id) REFERENCES flats (flat_id) ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS beds (
    bed_id                      BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    room_id                     BIGINT NOT NULL,
    bed_code                    VARCHAR(32) NOT NULL,
    bed_status                  bed_status_enum NOT NULL DEFAULT 'GREEN',
    current_occupant_id         BIGINT,
    is_bunk_bed                 BOOLEAN NOT NULL DEFAULT FALSE,
    bunk_position               VARCHAR(16),
    handover_verified           BOOLEAN NOT NULL DEFAULT TRUE,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_bed_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_bed_room FOREIGN KEY (room_id) REFERENCES rooms (room_id) ON DELETE RESTRICT
);

-- ----------------------------------------------------------------------------
-- 5. CUSTOMERS, GUARDIANS, DOCUMENTS & ADMISSIONS
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS customers (
    customer_id                 BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    branch_id                   BIGINT,
    customer_code               VARCHAR(32) NOT NULL,
    full_name                   VARCHAR(128) NOT NULL,
    phone                       VARCHAR(32) NOT NULL,
    email                       VARCHAR(128),
    gender                      VARCHAR(16) NOT NULL,
    blood_group                 VARCHAR(8),
    medical_notes               TEXT,
    customer_type               customer_type_enum NOT NULL DEFAULT 'HOSTEL_RESIDENT',
    is_active                   BOOLEAN NOT NULL DEFAULT TRUE,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_cust_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_cust_branch FOREIGN KEY (branch_id) REFERENCES branches (branch_id) ON DELETE RESTRICT,
    CONSTRAINT uq_tenant_customer_code UNIQUE (tenant_id, customer_code)
);

ALTER TABLE beds
    DROP CONSTRAINT IF EXISTS fk_bed_current_occupant,
    ADD CONSTRAINT fk_bed_current_occupant FOREIGN KEY (current_occupant_id)
        REFERENCES customers (customer_id) ON DELETE SET NULL;

CREATE TABLE IF NOT EXISTS customer_guardians (
    guardian_id                 BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    customer_id                 BIGINT NOT NULL,
    guardian_name               VARCHAR(128) NOT NULL,
    relation                    VARCHAR(64) NOT NULL,
    phone                       VARCHAR(32) NOT NULL,
    is_primary                  BOOLEAN NOT NULL DEFAULT FALSE,
    authorized_visitor          BOOLEAN NOT NULL DEFAULT TRUE,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_guard_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_guard_cust FOREIGN KEY (customer_id) REFERENCES customers (customer_id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS customer_documents (
    document_id                 BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    customer_id                 BIGINT NOT NULL,
    doc_type                    VARCHAR(64) NOT NULL,
    doc_reference_masked        VARCHAR(64),
    blob_url                    TEXT NOT NULL,
    expiry_date                 DATE,
    verified_by_user_id         BIGINT,
    uploaded_at                 TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_doc_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_doc_cust FOREIGN KEY (customer_id) REFERENCES customers (customer_id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS admissions (
    admission_id                BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    customer_id                 BIGINT NOT NULL,
    bed_id                      BIGINT,
    academic_year               VARCHAR(32) NOT NULL,
    admission_status            admission_status_enum NOT NULL DEFAULT 'ENQUIRY',
    token_amount_paid           NUMERIC(12, 2) DEFAULT 0.00,
    token_expiry_date           DATE,
    check_in_date               DATE,
    expected_vacate_date        DATE,
    actual_checkout_date        DATE,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_adm_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_adm_cust FOREIGN KEY (customer_id) REFERENCES customers (customer_id) ON DELETE RESTRICT,
    CONSTRAINT fk_adm_bed FOREIGN KEY (bed_id) REFERENCES beds (bed_id) ON DELETE RESTRICT
);

-- ----------------------------------------------------------------------------
-- 6. ATTENDANCE, LEAVE PASSES & VISITORS
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS attendance_logs (
    attendance_id               BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    customer_id                 BIGINT NOT NULL,
    attendance_date             DATE NOT NULL,
    status                      attendance_status_enum NOT NULL DEFAULT 'PRESENT',
    marked_by_user_id           BIGINT NOT NULL,
    marked_at                   TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_att_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_att_cust FOREIGN KEY (customer_id) REFERENCES customers (customer_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_attendance_logs_tenant_date
    ON attendance_logs (tenant_id, attendance_date);

CREATE TABLE IF NOT EXISTS leave_passes (
    leave_id                    BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    customer_id                 BIGINT NOT NULL,
    leave_status                leave_status_enum NOT NULL DEFAULT 'APPLIED',
    out_time                    TIMESTAMPTZ NOT NULL,
    expected_return             TIMESTAMPTZ NOT NULL,
    actual_return               TIMESTAMPTZ,
    is_early_return             BOOLEAN DEFAULT FALSE,
    is_overdue                  BOOLEAN DEFAULT FALSE,
    approved_by_user_id         BIGINT,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_leave_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_leave_cust FOREIGN KEY (customer_id) REFERENCES customers (customer_id) ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS visitor_logs (
    visitor_id                  BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    customer_id                 BIGINT NOT NULL,
    visitor_name                VARCHAR(128) NOT NULL,
    relation                    VARCHAR(64),
    mobile                      VARCHAR(32),
    purpose                     TEXT,
    check_in_at                 TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    check_out_at                TIMESTAMPTZ,
    logged_by_user_id           BIGINT NOT NULL,
    CONSTRAINT fk_vis_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_vis_cust FOREIGN KEY (customer_id) REFERENCES customers (customer_id) ON DELETE RESTRICT
);

-- ----------------------------------------------------------------------------
-- 7. MEAL PLANS, ELIGIBILITY & CONTAINER DELIVERIES
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS meal_plans (
    meal_plan_id                BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    plan_name                   VARCHAR(128) NOT NULL,
    includes_breakfast          BOOLEAN NOT NULL DEFAULT TRUE,
    includes_lunch              BOOLEAN NOT NULL DEFAULT TRUE,
    includes_snacks             BOOLEAN NOT NULL DEFAULT TRUE,
    includes_dinner             BOOLEAN NOT NULL DEFAULT TRUE,
    monthly_rate                NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    is_active                   BOOLEAN NOT NULL DEFAULT TRUE,
    CONSTRAINT fk_mp_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS meal_eligibility (
    eligibility_id              BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    customer_id                 BIGINT NOT NULL,
    meal_plan_id                BIGINT NOT NULL,
    meal_date                   DATE NOT NULL,
    meal_slot                   meal_slot_enum NOT NULL,
    is_eligible                 BOOLEAN NOT NULL DEFAULT TRUE,
    deduction_reason            VARCHAR(128),
    delivery_mode               delivery_mode_enum NOT NULL DEFAULT 'HOSTEL_DINING',
    extra_plates                INT NOT NULL DEFAULT 0,
    CONSTRAINT fk_me_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_me_cust FOREIGN KEY (customer_id) REFERENCES customers (customer_id) ON DELETE RESTRICT,
    CONSTRAINT fk_me_plan FOREIGN KEY (meal_plan_id) REFERENCES meal_plans (meal_plan_id) ON DELETE RESTRICT,
    CONSTRAINT uq_meal_eligibility_slot UNIQUE (tenant_id, customer_id, meal_date, meal_slot)
);

CREATE TABLE IF NOT EXISTS container_deliveries (
    delivery_id                 BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    meal_date                   DATE NOT NULL,
    meal_slot                   meal_slot_enum NOT NULL DEFAULT 'LUNCH',
    route_name                  VARCHAR(128) NOT NULL,
    runner_user_id              BIGINT,
    container_count             INT NOT NULL DEFAULT 0,
    delivered_count             INT NOT NULL DEFAULT 0,
    returned_count              INT NOT NULL DEFAULT 0,
    dispatched_at               TIMESTAMPTZ,
    delivered_at                TIMESTAMPTZ,
    returned_at                 TIMESTAMPTZ,
    CONSTRAINT fk_cd_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_cd_runner FOREIGN KEY (runner_user_id) REFERENCES users (user_id) ON DELETE RESTRICT
);

-- ----------------------------------------------------------------------------
-- 8. FEES, PDC CHEQUE LIFECYCLE & SECURITY DEPOSITS
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS fee_installments (
    installment_id              BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    admission_id                BIGINT NOT NULL,
    customer_id                 BIGINT NOT NULL,
    installment_no              INT NOT NULL,
    due_date                    DATE NOT NULL,
    amount                      NUMERIC(12, 2) NOT NULL,
    paid_amount                 NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    waived_amount               NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    status                      installment_status_enum NOT NULL DEFAULT 'PENDING',
    waiver_reason               TEXT,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_fi_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_fi_adm FOREIGN KEY (admission_id) REFERENCES admissions (admission_id) ON DELETE RESTRICT,
    CONSTRAINT fk_fi_cust FOREIGN KEY (customer_id) REFERENCES customers (customer_id) ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS fee_payments (
    payment_id                  BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    customer_id                 BIGINT NOT NULL,
    installment_id              BIGINT,
    receipt_number              VARCHAR(64) NOT NULL,
    amount                      NUMERIC(12, 2) NOT NULL,
    payment_mode                VARCHAR(32) NOT NULL,
    reference_no                VARCHAR(128),
    payment_date                DATE NOT NULL DEFAULT CURRENT_DATE,
    created_by_user_id          BIGINT NOT NULL,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_fp_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_fp_cust FOREIGN KEY (customer_id) REFERENCES customers (customer_id) ON DELETE RESTRICT,
    CONSTRAINT uq_tenant_receipt_number UNIQUE (tenant_id, receipt_number)
);

CREATE TABLE IF NOT EXISTS pdc_cheques (
    pdc_id                      BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    customer_id                 BIGINT NOT NULL,
    cheque_number               VARCHAR(32) NOT NULL,
    bank_name                   VARCHAR(128) NOT NULL,
    amount                      NUMERIC(12, 2) NOT NULL,
    due_date                    DATE NOT NULL,
    status                      pdc_status_enum NOT NULL DEFAULT 'CREATED',
    parent_pdc_id               BIGINT,
    bounce_penalty_amount       NUMERIC(12, 2) DEFAULT 0.00,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_pdc_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_pdc_cust FOREIGN KEY (customer_id) REFERENCES customers (customer_id) ON DELETE RESTRICT,
    CONSTRAINT fk_pdc_parent FOREIGN KEY (parent_pdc_id) REFERENCES pdc_cheques (pdc_id) ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS security_deposits (
    deposit_id                  BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    customer_id                 BIGINT NOT NULL,
    deposit_amount              NUMERIC(12, 2) NOT NULL,
    damage_deduction            NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    fine_deduction              NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    fee_due_deduction           NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    refund_amount               NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    status                      deposit_status_enum NOT NULL DEFAULT 'COLLECTED',
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_dep_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_dep_cust FOREIGN KEY (customer_id) REFERENCES customers (customer_id) ON DELETE RESTRICT
);

-- ----------------------------------------------------------------------------
-- 9. DOUBLE-ENTRY ACCOUNTING ENGINE (ACCOUNT HEADS, LEDGERS, VOUCHERS)
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS account_heads (
    account_id                  BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    account_code                VARCHAR(32) NOT NULL,
    account_name                VARCHAR(128) NOT NULL,
    account_type                VARCHAR(32) NOT NULL,
    is_active                   BOOLEAN NOT NULL DEFAULT TRUE,
    CONSTRAINT fk_acc_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT uq_tenant_acc_code UNIQUE (tenant_id, account_code)
);

CREATE TABLE IF NOT EXISTS ledgers (
    ledger_id                   BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    account_id                  BIGINT NOT NULL,
    ledger_code                 VARCHAR(32) NOT NULL,
    ledger_name                 VARCHAR(128) NOT NULL,
    opening_balance             NUMERIC(14, 2) NOT NULL DEFAULT 0.00,
    opening_dr_cr               VARCHAR(2) NOT NULL DEFAULT 'DR',
    is_active                   BOOLEAN NOT NULL DEFAULT TRUE,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_ldg_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_ldg_account FOREIGN KEY (account_id) REFERENCES account_heads (account_id) ON DELETE RESTRICT,
    CONSTRAINT uq_tenant_ledger_code UNIQUE (tenant_id, ledger_code)
);

CREATE TABLE IF NOT EXISTS vouchers (
    voucher_id                  BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    branch_id                   BIGINT NOT NULL,
    voucher_number              VARCHAR(64) NOT NULL,
    voucher_type                voucher_type_enum NOT NULL,
    voucher_date                DATE NOT NULL,
    narration                   TEXT,
    is_posted                   BOOLEAN NOT NULL DEFAULT TRUE,
    is_reversed                 BOOLEAN NOT NULL DEFAULT FALSE,
    reversal_reason             TEXT,
    created_by_user_id          BIGINT NOT NULL,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_vouch_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_vouch_branch FOREIGN KEY (branch_id) REFERENCES branches (branch_id) ON DELETE RESTRICT,
    CONSTRAINT uq_tenant_branch_voucher_number UNIQUE (tenant_id, branch_id, voucher_number)
);

CREATE TABLE IF NOT EXISTS voucher_entries (
    entry_id                    BIGSERIAL PRIMARY KEY,
    voucher_id                  BIGINT NOT NULL,
    account_id                  BIGINT NOT NULL,
    ledger_id                   BIGINT,
    debit_amount                NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    credit_amount               NUMERIC(12, 2) NOT NULL DEFAULT 0.00,
    CONSTRAINT fk_ve_voucher FOREIGN KEY (voucher_id) REFERENCES vouchers (voucher_id) ON DELETE CASCADE,
    CONSTRAINT fk_ve_account FOREIGN KEY (account_id) REFERENCES account_heads (account_id) ON DELETE RESTRICT,
    CONSTRAINT fk_ve_ledger FOREIGN KEY (ledger_id) REFERENCES ledgers (ledger_id) ON DELETE RESTRICT
);

-- ----------------------------------------------------------------------------
-- 10. INVENTORY, VENDORS & STOCK TRANSACTIONS
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS vendors (
    vendor_id                   BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    vendor_code                 VARCHAR(32) NOT NULL,
    vendor_name                 VARCHAR(128) NOT NULL,
    contact_phone               VARCHAR(32),
    gst_number                  VARCHAR(32),
    is_active                   BOOLEAN NOT NULL DEFAULT TRUE,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_vnd_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT uq_tenant_vendor_code UNIQUE (tenant_id, vendor_code)
);

CREATE TABLE IF NOT EXISTS items (
    item_id                     BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    item_code                   VARCHAR(32) NOT NULL,
    item_name                   VARCHAR(128) NOT NULL,
    category                    VARCHAR(64) NOT NULL DEFAULT 'RATION',
    unit_of_measure             VARCHAR(24) NOT NULL DEFAULT 'KG',
    reorder_level               NUMERIC(12, 3) NOT NULL DEFAULT 0.000,
    current_stock               NUMERIC(12, 3) NOT NULL DEFAULT 0.000,
    is_active                   BOOLEAN NOT NULL DEFAULT TRUE,
    CONSTRAINT fk_itm_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT uq_tenant_item_code UNIQUE (tenant_id, item_code)
);

CREATE TABLE IF NOT EXISTS stock_transactions (
    stock_txn_id                BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    item_id                     BIGINT NOT NULL,
    vendor_id                   BIGINT,
    txn_type                    stock_txn_type_enum NOT NULL DEFAULT 'PURCHASE_IN',
    quantity                    NUMERIC(12, 3) NOT NULL,
    unit_price                  NUMERIC(12, 2) DEFAULT 0.00,
    txn_date                    DATE NOT NULL DEFAULT CURRENT_DATE,
    remarks                     TEXT,
    created_by_user_id          BIGINT NOT NULL,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_st_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_st_item FOREIGN KEY (item_id) REFERENCES items (item_id) ON DELETE RESTRICT,
    CONSTRAINT fk_st_vendor FOREIGN KEY (vendor_id) REFERENCES vendors (vendor_id) ON DELETE RESTRICT
);

-- ----------------------------------------------------------------------------
-- 11. VERSIONED NOTIFICATIONS & IMMUTABLE AUDIT LOGS
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS notification_templates (
    template_id                 BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    template_code               VARCHAR(64) NOT NULL,
    channel                     notification_channel_enum NOT NULL,
    version_no                  INT NOT NULL DEFAULT 1,
    subject_line                VARCHAR(255),
    body_template               TEXT NOT NULL,
    is_active                   BOOLEAN NOT NULL DEFAULT TRUE,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_nt_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT uq_template_ver UNIQUE (tenant_id, template_code, channel, version_no)
);

CREATE TABLE IF NOT EXISTS notifications (
    notification_id             BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT NOT NULL,
    template_id                 BIGINT,
    recipient_phone_or_email    VARCHAR(128) NOT NULL,
    channel                     notification_channel_enum NOT NULL,
    payload_preview             TEXT NOT NULL,
    delivery_status             notification_delivery_status_enum NOT NULL DEFAULT 'PENDING',
    retry_count                 INT NOT NULL DEFAULT 0,
    last_error                  TEXT,
    sent_at                     TIMESTAMPTZ,
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_notif_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (tenant_id) ON DELETE RESTRICT,
    CONSTRAINT fk_notif_tmpl FOREIGN KEY (template_id) REFERENCES notification_templates (template_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_notifications_tenant_delivery_status
    ON notifications (tenant_id, delivery_status);

CREATE TABLE IF NOT EXISTS audit_logs (
    audit_id                    BIGSERIAL PRIMARY KEY,
    tenant_id                   BIGINT,
    actor_id                    BIGINT NOT NULL,
    action_type                 VARCHAR(64) NOT NULL,
    entity_name                 VARCHAR(64) NOT NULL,
    entity_id                   BIGINT,
    old_values                  JSONB,
    new_values                  JSONB,
    reason_note                 TEXT,
    audit_scope                 VARCHAR(32) NOT NULL DEFAULT 'TENANT',
    created_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_audit_logs_tenant_created_at
    ON audit_logs (tenant_id, created_at);

-- ----------------------------------------------------------------------------
-- 12. ROW-LEVEL SECURITY (RLS) ACTIVATION, FORCE & FULL TENANT COVERAGE
-- ----------------------------------------------------------------------------
ALTER TABLE tenants ENABLE ROW LEVEL SECURITY;
ALTER TABLE tenants FORCE ROW LEVEL SECURITY;

ALTER TABLE tenant_privacy_settings ENABLE ROW LEVEL SECURITY;
ALTER TABLE tenant_privacy_settings FORCE ROW LEVEL SECURITY;

ALTER TABLE support_access_requests ENABLE ROW LEVEL SECURITY;
ALTER TABLE support_access_requests FORCE ROW LEVEL SECURITY;

ALTER TABLE branches ENABLE ROW LEVEL SECURITY;
ALTER TABLE branches FORCE ROW LEVEL SECURITY;

ALTER TABLE users ENABLE ROW LEVEL SECURITY;
ALTER TABLE users FORCE ROW LEVEL SECURITY;

ALTER TABLE user_sessions ENABLE ROW LEVEL SECURITY;
ALTER TABLE user_sessions FORCE ROW LEVEL SECURITY;

ALTER TABLE login_audit ENABLE ROW LEVEL SECURITY;
ALTER TABLE login_audit FORCE ROW LEVEL SECURITY;

ALTER TABLE api_request_log ENABLE ROW LEVEL SECURITY;
ALTER TABLE api_request_log FORCE ROW LEVEL SECURITY;

ALTER TABLE buildings ENABLE ROW LEVEL SECURITY;
ALTER TABLE buildings FORCE ROW LEVEL SECURITY;

ALTER TABLE floors ENABLE ROW LEVEL SECURITY;
ALTER TABLE floors FORCE ROW LEVEL SECURITY;

ALTER TABLE flats ENABLE ROW LEVEL SECURITY;
ALTER TABLE flats FORCE ROW LEVEL SECURITY;

ALTER TABLE rooms ENABLE ROW LEVEL SECURITY;
ALTER TABLE rooms FORCE ROW LEVEL SECURITY;

ALTER TABLE beds ENABLE ROW LEVEL SECURITY;
ALTER TABLE beds FORCE ROW LEVEL SECURITY;

ALTER TABLE customers ENABLE ROW LEVEL SECURITY;
ALTER TABLE customers FORCE ROW LEVEL SECURITY;

ALTER TABLE customer_guardians ENABLE ROW LEVEL SECURITY;
ALTER TABLE customer_guardians FORCE ROW LEVEL SECURITY;

ALTER TABLE customer_documents ENABLE ROW LEVEL SECURITY;
ALTER TABLE customer_documents FORCE ROW LEVEL SECURITY;

ALTER TABLE admissions ENABLE ROW LEVEL SECURITY;
ALTER TABLE admissions FORCE ROW LEVEL SECURITY;

ALTER TABLE attendance_logs ENABLE ROW LEVEL SECURITY;
ALTER TABLE attendance_logs FORCE ROW LEVEL SECURITY;

ALTER TABLE leave_passes ENABLE ROW LEVEL SECURITY;
ALTER TABLE leave_passes FORCE ROW LEVEL SECURITY;

ALTER TABLE visitor_logs ENABLE ROW LEVEL SECURITY;
ALTER TABLE visitor_logs FORCE ROW LEVEL SECURITY;

ALTER TABLE meal_plans ENABLE ROW LEVEL SECURITY;
ALTER TABLE meal_plans FORCE ROW LEVEL SECURITY;

ALTER TABLE meal_eligibility ENABLE ROW LEVEL SECURITY;
ALTER TABLE meal_eligibility FORCE ROW LEVEL SECURITY;

ALTER TABLE container_deliveries ENABLE ROW LEVEL SECURITY;
ALTER TABLE container_deliveries FORCE ROW LEVEL SECURITY;

ALTER TABLE fee_installments ENABLE ROW LEVEL SECURITY;
ALTER TABLE fee_installments FORCE ROW LEVEL SECURITY;

ALTER TABLE fee_payments ENABLE ROW LEVEL SECURITY;
ALTER TABLE fee_payments FORCE ROW LEVEL SECURITY;

ALTER TABLE pdc_cheques ENABLE ROW LEVEL SECURITY;
ALTER TABLE pdc_cheques FORCE ROW LEVEL SECURITY;

ALTER TABLE security_deposits ENABLE ROW LEVEL SECURITY;
ALTER TABLE security_deposits FORCE ROW LEVEL SECURITY;

ALTER TABLE account_heads ENABLE ROW LEVEL SECURITY;
ALTER TABLE account_heads FORCE ROW LEVEL SECURITY;

ALTER TABLE ledgers ENABLE ROW LEVEL SECURITY;
ALTER TABLE ledgers FORCE ROW LEVEL SECURITY;

ALTER TABLE vouchers ENABLE ROW LEVEL SECURITY;
ALTER TABLE vouchers FORCE ROW LEVEL SECURITY;

ALTER TABLE vendors ENABLE ROW LEVEL SECURITY;
ALTER TABLE vendors FORCE ROW LEVEL SECURITY;

ALTER TABLE items ENABLE ROW LEVEL SECURITY;
ALTER TABLE items FORCE ROW LEVEL SECURITY;

ALTER TABLE stock_transactions ENABLE ROW LEVEL SECURITY;
ALTER TABLE stock_transactions FORCE ROW LEVEL SECURITY;

ALTER TABLE notification_templates ENABLE ROW LEVEL SECURITY;
ALTER TABLE notification_templates FORCE ROW LEVEL SECURITY;

ALTER TABLE notifications ENABLE ROW LEVEL SECURITY;
ALTER TABLE notifications FORCE ROW LEVEL SECURITY;

ALTER TABLE audit_logs ENABLE ROW LEVEL SECURITY;
ALTER TABLE audit_logs FORCE ROW LEVEL SECURITY;

-- Dedicated RLS Policy for tenants table (tenant_id is primary key)
DROP POLICY IF EXISTS rls_tenants_self_isolation ON tenants;
CREATE POLICY rls_tenants_self_isolation ON tenants
    USING (
        current_setting('app.is_platform_super_admin', true) = 'true'
        OR tenant_id = NULLIF(current_setting('app.current_tenant_id', true), '')::BIGINT
    )
    WITH CHECK (
        current_setting('app.is_platform_super_admin', true) = 'true'
        OR tenant_id = NULLIF(current_setting('app.current_tenant_id', true), '')::BIGINT
    );

-- Platform-Only Isolation Policy for support_access_requests
DROP POLICY IF EXISTS rls_support_access_requests_platform_only ON support_access_requests;
CREATE POLICY rls_support_access_requests_platform_only ON support_access_requests
    USING (current_setting('app.is_platform_super_admin', true) = 'true')
    WITH CHECK (current_setting('app.is_platform_super_admin', true) = 'true');

-- Apply Standard Tenant Isolation Policy to All Tenant-Scoped Tables
DO $$
DECLARE
    tbl TEXT;
    tenant_tables TEXT[] := ARRAY[
        'tenant_privacy_settings',
        'branches',
        'users',
        'user_sessions',
        'login_audit',
        'api_request_log',
        'buildings',
        'floors',
        'flats',
        'rooms',
        'beds',
        'customers',
        'customer_guardians',
        'customer_documents',
        'admissions',
        'attendance_logs',
        'leave_passes',
        'visitor_logs',
        'meal_plans',
        'meal_eligibility',
        'container_deliveries',
        'fee_installments',
        'fee_payments',
        'pdc_cheques',
        'security_deposits',
        'account_heads',
        'ledgers',
        'vouchers',
        'vendors',
        'items',
        'stock_transactions',
        'notification_templates',
        'notifications',
        'audit_logs'
    ];
BEGIN
    FOREACH tbl IN ARRAY tenant_tables
    LOOP
        EXECUTE format('DROP POLICY IF EXISTS rls_%I_tenant_isolation ON %I;', tbl, tbl);
        EXECUTE format(
            'CREATE POLICY rls_%I_tenant_isolation ON %I
                USING (
                    current_setting(''app.is_platform_super_admin'', true) = ''true''
                    OR tenant_id = NULLIF(current_setting(''app.current_tenant_id'', true), '''')::BIGINT
                )
                WITH CHECK (
                    current_setting(''app.is_platform_super_admin'', true) = ''true''
                    OR tenant_id = NULLIF(current_setting(''app.current_tenant_id'', true), '''')::BIGINT
                );',
            tbl, tbl
        );
    END LOOP;
END
$$;

-- ----------------------------------------------------------------------------
-- 13. ANALYTICS LAYER - MATERIALIZED VIEWS (OPTIONAL / PERFORMANCE LAYER)
-- ----------------------------------------------------------------------------
CREATE MATERIALIZED VIEW IF NOT EXISTS mv_dashboard_occupancy AS
SELECT
    tenant_id,
    COUNT(*) AS total_beds,
    COUNT(*) FILTER (WHERE bed_status = 'GREEN') AS available_beds,
    COUNT(*) FILTER (WHERE bed_status = 'RED') AS occupied_beds,
    COUNT(*) FILTER (WHERE bed_status = 'YELLOW') AS reserved_beds,
    COUNT(*) FILTER (WHERE bed_status = 'BLUE') AS maintenance_beds,
    COUNT(*) FILTER (WHERE bed_status = 'GREY') AS blocked_beds
FROM beds
GROUP BY tenant_id;

CREATE UNIQUE INDEX IF NOT EXISTS idx_mv_dashboard_occupancy_tenant
    ON mv_dashboard_occupancy (tenant_id);

CREATE MATERIALIZED VIEW IF NOT EXISTS mv_meal_counts AS
SELECT
    tenant_id,
    meal_date,
    meal_slot,
    COUNT(*) FILTER (WHERE is_eligible) AS eligible_count,
    COALESCE(SUM(extra_plates) FILTER (WHERE is_eligible), 0) AS total_extra_plates,
    COUNT(*) FILTER (WHERE delivery_mode = 'INDIVIDUAL_TIFFIN' AND is_eligible) AS tiffin_count
FROM meal_eligibility
GROUP BY tenant_id, meal_date, meal_slot;

CREATE UNIQUE INDEX IF NOT EXISTS idx_mv_meal_counts_tenant_date_slot
    ON mv_meal_counts (tenant_id, meal_date, meal_slot);

CREATE MATERIALIZED VIEW IF NOT EXISTS mv_outstanding_fees AS
SELECT
    tenant_id,
    customer_id,
    COUNT(*) AS total_installments,
    COALESCE(SUM(amount), 0.00) AS total_billed,
    COALESCE(SUM(paid_amount), 0.00) AS total_paid,
    COALESCE(SUM(waived_amount), 0.00) AS total_waived,
    COALESCE(SUM(GREATEST(amount - paid_amount - waived_amount, 0.00)), 0.00) AS outstanding_balance
FROM fee_installments
GROUP BY tenant_id, customer_id;

CREATE UNIQUE INDEX IF NOT EXISTS idx_mv_outstanding_fees_tenant_customer
    ON mv_outstanding_fees (tenant_id, customer_id);

CREATE MATERIALIZED VIEW IF NOT EXISTS mv_daily_revenue AS
SELECT
    tenant_id,
    payment_date AS revenue_date,
    COUNT(*) AS payment_count,
    COALESCE(SUM(amount), 0.00) AS total_collected
FROM fee_payments
GROUP BY tenant_id, payment_date;

CREATE UNIQUE INDEX IF NOT EXISTS idx_mv_daily_revenue_tenant_date
    ON mv_daily_revenue (tenant_id, revenue_date);