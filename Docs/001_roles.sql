-- ============================================================================
-- Maa Chhatralaya Management Software
-- File: 001_roles.sql
-- Purpose: Seed System Roles
-- Schema Compatible: SCHEMA_v1.6_complete-v7.sql
-- ============================================================================

BEGIN;

INSERT INTO system_roles
(
    tenant_id,
    role_code,
    role_name,
    permissions,
    is_system_role
)
VALUES

(
    NULL,
    'PLATFORM_SUPER_ADMIN',
    'Platform Super Admin',
    '{
        "platform":["MANAGE_TENANTS","MANAGE_PLANS","MANAGE_SUPPORT_ACCESS","VIEW_PLATFORM_AUDITS"],
        "users":["READ","CREATE","UPDATE","DEACTIVATE","MANAGE_USERS","RESET_PASSWORD"],
        "roles":["READ","CREATE","UPDATE"]
    }'::jsonb,
    TRUE
),

(
    NULL,
    'OWNER',
    'Hostel / Mess Owner',
    '{
        "tenant_settings":["READ","UPDATE","MANAGE_PRIVACY"],
        "users":["READ","CREATE","UPDATE","ASSIGN_ROLES"],
        "property":["READ","CREATE","UPDATE","DELETE"],
        "customers":["VIEW_CUSTOMER","CREATE_CUSTOMER","EDIT_CUSTOMER"],
        "admissions":["READ","CREATE","UPDATE","CHECK_IN","CHECK_OUT"],
        "attendance":["READ","MARK","APPROVE_LEAVE"],
        "fees":["READ","CREATE_INVOICE","RECORD_PAYMENT"],
        "accounting":["READ","CREATE_VOUCHER","POST_VOUCHER"],
        "inventory":["READ","CREATE_ITEM"],
        "analytics":["VIEW_DASHBOARD"]
    }'::jsonb,
    TRUE
),

(
    NULL,
    'ACCOUNTANT',
    'Accountant',
    '{
        "fees":["READ","CREATE_INVOICE","RECORD_PAYMENT"],
        "accounting":["READ","CREATE_VOUCHER","POST_VOUCHER","MANAGE_PDC"],
        "reports":["VIEW_FINANCIAL_REPORTS"]
    }'::jsonb,
    TRUE
),

(
    NULL,
    'WARDEN',
    'Hostel Warden',
    '{
        "property":["READ","UPDATE_BED_STATUS"],
        "customers":["VIEW_CUSTOMER","CREATE_CUSTOMER","EDIT_CUSTOMER"],
        "admissions":["READ","CREATE","UPDATE"],
        "attendance":["READ","MARK","APPROVE_LEAVE"],
        "visitors":["READ","CREATE"]
    }'::jsonb,
    TRUE
),

(
    NULL,
    'COOK',
    'Kitchen Manager',
    '{
        "meals":["READ","VIEW_MEAL_COUNTS","UPDATE_PREP_STATUS"],
        "inventory":["READ_KITCHEN_STOCK"]
    }'::jsonb,
    TRUE
),

(
    NULL,
    'DELIVERY_RUNNER',
    'Delivery Runner',
    '{
        "meals":["READ_DELIVERY_LIST","MARK_CONTAINER_DELIVERED","MARK_CONTAINER_RETURNED"]
    }'::jsonb,
    TRUE
),

(
    NULL,
    'SECURITY',
    'Gate Security',
    '{
        "visitors":["READ","CREATE","CHECK_OUT"],
        "attendance":["READ","MARK","VERIFY_LEAVE_PASS"]
    }'::jsonb,
    TRUE
),

(
    NULL,
    'PARENT',
    'Parent / Guardian',
    '{
        "attendance":["READ_OWN_WARD"],
        "leave_passes":["READ_OWN_WARD"],
        "fees":["READ_OWN_WARD_DUES"],
        "notifications":["READ_OWN_WARD"]
    }'::jsonb,
    TRUE
)

ON CONFLICT (tenant_id, role_code)
DO NOTHING;

COMMIT;