-- ============================================================================
-- Maa Chhatralaya Management Software (SaaS-Ready)
-- File: database/seeds/001_roles.sql
-- Purpose: Seed platform & tenant system roles with JSONB permissions
-- ============================================================================

INSERT INTO system_roles (
    role_id,
    tenant_id,
    role_code,
    role_name,
    description,
    permissions,
    is_system_role,
    is_active,
    created_by,
    updated_by,
    created_at,
    updated_at
)
VALUES
    (
        '11111111-1111-4111-8111-000000000001'::uuid,
        NULL,
        'PLATFORM_SUPER_ADMIN',
        'Platform Super Admin',
        'SaaS platform administrator with governance, tenant provisioning, and governed support access controls.',
        '{
            "platform": ["MANAGE_TENANTS", "MANAGE_PLANS", "MANAGE_SUPPORT_ACCESS", "VIEW_PLATFORM_AUDITS"],
            "privacy": {"default_mode": "APPROVAL", "can_request_full_access": true, "can_approve_support_access": true},
            "tenants": ["READ", "CREATE", "UPDATE", "SUSPEND"],
            "users": ["READ", "CREATE", "UPDATE", "DEACTIVATE", "MANAGE_USERS", "RESET_PASSWORD"],
            "roles": ["READ", "CREATE", "UPDATE"],
            "audits": ["READ_PLATFORM", "READ_SUPPORT_ACCESS"]
        }'::jsonb,
        TRUE,
        TRUE,
        'SYSTEM',
        'SYSTEM',
        NOW(),
        NOW()
    ),
    (
        '11111111-1111-4111-8111-000000000002'::uuid,
        NULL,
        'OWNER',
        'Hostel / Mess Owner',
        'Primary tenant administrator with full operational, financial, privacy, and user management authority within the tenant.',
        '{
            "tenant_settings": ["READ", "UPDATE", "MANAGE_PRIVACY"],
            "branches": ["READ", "CREATE", "UPDATE", "TRANSFER"],
            "users": ["READ", "CREATE", "UPDATE", "DEACTIVATE", "ASSIGN_ROLES", "MANAGE_USERS", "RESET_PASSWORD"],
            "property": ["READ", "CREATE", "UPDATE", "DELETE", "OVERRIDE_GENDER_LOCK"],
            "customers": ["VIEW_CUSTOMER", "CREATE_CUSTOMER", "EDIT_CUSTOMER", "VIEW_PII_FULL", "EXPORT_DATA"],
            "admissions": ["READ", "CREATE", "UPDATE", "APPROVE", "CHECK_IN", "CHECK_OUT"],
            "attendance": ["READ", "MARK", "APPROVE_LEAVE", "VIEW_OVERDUE"],
            "meals": ["READ", "MANAGE_PLANS", "VIEW_COUNTS", "MARK_DELIVERY"],
            "fees": ["READ", "CREATE_INVOICE", "RECORD_PAYMENT", "APPROVE_DISCOUNT", "SETTLE_DEPOSIT"],
            "accounting": ["READ", "CREATE_VOUCHER", "POST_VOUCHER", "MANAGE_PDC", "LOCK_PERIOD", "VIEW_FINANCE"],
            "inventory": ["READ", "CREATE_ITEM", "RECORD_STOCK", "MANAGE_VENDORS", "MANAGE_MAINTENANCE"],
            "analytics": ["VIEW_DASHBOARD", "REFRESH_VIEWS"],
            "audits": ["READ_TENANT_AUDIT", "READ_LOGIN_AUDIT", "READ_API_LOG"]
        }'::jsonb,
        TRUE,
        TRUE,
        'SYSTEM',
        'SYSTEM',
        NOW(),
        NOW()
    ),
    (
        '11111111-1111-4111-8111-000000000003'::uuid,
        NULL,
        'ACCOUNTANT',
        'Accountant',
        'Handles fee installments, receipts, security deposits, PDC chains, ledgers, vouchers, and financial reports.',
        '{
            "customers": ["VIEW_CUSTOMER", "VIEW_FINANCIAL_SUMMARY"],
            "admissions": ["READ"],
            "fees": ["READ", "CREATE_INVOICE", "RECORD_PAYMENT", "REQUEST_DISCOUNT", "SETTLE_DEPOSIT"],
            "accounting": ["READ", "CREATE_VOUCHER", "POST_VOUCHER", "MANAGE_PDC", "VIEW_TRIAL_BALANCE", "VIEW_DAYBOOK", "VIEW_FINANCE"],
            "inventory": ["READ", "VIEW_PURCHASES"],
            "analytics": ["VIEW_FEE_DASHBOARD", "VIEW_REVENUE_ANALYTICS"],
            "reports": ["VIEW_FINANCIAL_REPORTS", "EXPORT_ACCOUNTING"]
        }'::jsonb,
        TRUE,
        TRUE,
        'SYSTEM',
        'SYSTEM',
        NOW(),
        NOW()
    ),
    (
        '11111111-1111-4111-8111-000000000004'::uuid,
        NULL,
        'WARDEN',
        'Hostel Warden',
        'Manages resident admissions, bed allocations, daily attendance, leave gate passes, visitors, and room maintenance.',
        '{
            "property": ["READ", "UPDATE_BED_STATUS"],
            "customers": ["VIEW_CUSTOMER", "CREATE_CUSTOMER", "EDIT_CUSTOMER", "UPLOAD_DOCUMENTS"],
            "admissions": ["READ", "CREATE", "UPDATE", "CHECK_IN", "CHECK_OUT"],
            "attendance": ["READ", "MARK", "APPROVE_LEAVE", "MARK_RETURN", "VIEW_OVERDUE"],
            "visitors": ["READ", "CREATE", "CHECK_OUT"],
            "meals": ["READ", "VIEW_COUNTS"],
            "fees": ["READ", "REQUEST_DISCOUNT"],
            "inventory": ["READ", "CREATE_MAINTENANCE_TICKET", "LOG_INCIDENT"],
            "analytics": ["VIEW_OCCUPANCY_DASHBOARD"]
        }'::jsonb,
        TRUE,
        TRUE,
        'SYSTEM',
        'SYSTEM',
        NOW(),
        NOW()
    ),
    (
        '11111111-1111-4111-8111-000000000005'::uuid,
        NULL,
        'COOK',
        'Mess Cook / Kitchen Manager',
        'Views meal plans, meal eligibility counts, kitchen preparation summaries, and kitchen stock/maintenance requests.',
        '{
            "meals": ["READ", "VIEW_MEAL_PLANS", "VIEW_MEAL_COUNTS", "UPDATE_PREP_STATUS"],
            "attendance": ["READ_MEAL_ELIGIBILITY"],
            "inventory": ["READ_KITCHEN_STOCK", "REQUEST_STOCK_ISSUE", "CREATE_MAINTENANCE_TICKET"],
            "analytics": ["VIEW_MEAL_ANALYTICS"]
        }'::jsonb,
        TRUE,
        TRUE,
        'SYSTEM',
        'SYSTEM',
        NOW(),
        NOW()
    ),
    (
        '11111111-1111-4111-8111-000000000006'::uuid,
        NULL,
        'DELIVERY_RUNNER',
        'Tiffin Delivery Runner',
        'Executes tiffin/meal container dispatches, delivery confirmations, and empty container return tracking.',
        '{
            "meals": ["READ_DELIVERY_LIST", "MARK_CONTAINER_DELIVERED", "MARK_CONTAINER_RETURNED"],
            "customers": ["VIEW_CUSTOMER_MASKED"]
        }'::jsonb,
        TRUE,
        TRUE,
        'SYSTEM',
        'SYSTEM',
        NOW(),
        NOW()
    ),
    (
        '11111111-1111-4111-8111-000000000007'::uuid,
        NULL,
        'SECURITY',
        'Gate Security',
        'Manages visitor entry/exit logs, resident gate pass verification, attendance check-ins, and incident reporting.',
        '{
            "visitors": ["READ", "CREATE", "CHECK_OUT"],
            "attendance": ["READ", "MARK", "VERIFY_LEAVE_PASS"],
            "customers": ["VIEW_CUSTOMER_MASKED"],
            "inventory": ["LOG_INCIDENT"]
        }'::jsonb,
        TRUE,
        TRUE,
        'SYSTEM',
        'SYSTEM',
        NOW(),
        NOW()
    ),
    (
        '11111111-1111-4111-8111-000000000008'::uuid,
        NULL,
        'PARENT',
        'Parent / Guardian',
        'Portal access for parents/guardians to view ward attendance, leave passes, fee dues/receipts, and notices.',
        '{
            "ward_profile": ["READ_OWN_WARD"],
            "attendance": ["READ_OWN_WARD"],
            "leave_passes": ["READ_OWN_WARD", "REQUEST_LEAVE"],
            "fees": ["READ_OWN_WARD_DUES", "VIEW_RECEIPTS"],
            "notifications": ["READ_OWN_WARD"]
        }'::jsonb,
        TRUE,
        TRUE,
        'SYSTEM',
        'SYSTEM',
        NOW(),
        NOW()
    )
ON CONFLICT (role_id) DO UPDATE SET
    role_name = EXCLUDED.role_name,
    description = EXCLUDED.description,
    permissions = EXCLUDED.permissions,
    is_active = EXCLUDED.is_active,
    updated_by = 'SYSTEM',
    updated_at = NOW();