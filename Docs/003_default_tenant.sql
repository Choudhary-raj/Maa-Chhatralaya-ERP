-- ============================================================================
-- Maa Chhatralaya Management Software (SaaS-Ready)
-- File: database/seeds/003_default_tenant.sql
-- Purpose: Seed baseline tenant (Maa Chhatralaya) and default main branch
-- ============================================================================

INSERT INTO tenants (
    tenant_id,
    tenant_code,
    tenant_name,
    business_mode,
    plan_type,
    is_active,
    settings,
    created_by,
    updated_by,
    created_at,
    updated_at
)
VALUES (
    '00000000-0000-4000-8000-000000000001'::uuid,
    'MAA_CHHATRALAYA',
    'Maa Chhatralaya',
    'COMBINED',
    'ENTERPRISE',
    TRUE,
    '{
        "currency": "INR",
        "timezone": "Asia/Kolkata",
        "meal_cutoff_time": "20:00",
        "leave_overdue_grace_minutes": 30,
        "deposit_settlement_order": ["UNPAID_FEES", "INCIDENT_DAMAGES", "REFUND_REMAINDER"]
    }'::jsonb,
    'SYSTEM',
    'SYSTEM',
    NOW(),
    NOW()
)
ON CONFLICT (tenant_id) DO UPDATE SET
    tenant_name = EXCLUDED.tenant_name,
    business_mode = EXCLUDED.business_mode,
    plan_type = EXCLUDED.plan_type,
    settings = EXCLUDED.settings,
    is_active = EXCLUDED.is_active,
    updated_by = 'SYSTEM',
    updated_at = NOW();

INSERT INTO branches (
    branch_id,
    tenant_id,
    branch_code,
    branch_name,
    business_mode,
    address,
    is_active,
    created_by,
    updated_by,
    created_at,
    updated_at
)
VALUES (
    '44444444-4444-4444-8444-000000000001'::uuid,
    '00000000-0000-4000-8000-000000000001'::uuid,
    'BR-MAIN-01',
    'Maa Chhatralaya - Main Campus',
    'COMBINED',
    'Kanchanwadi, Chhatrapati Sambhajinagar, Maharashtra',
    TRUE,
    'SYSTEM',
    'SYSTEM',
    NOW(),
    NOW()
)
ON CONFLICT (branch_id) DO UPDATE SET
    branch_name = EXCLUDED.branch_name,
    business_mode = EXCLUDED.business_mode,
    address = EXCLUDED.address,
    is_active = EXCLUDED.is_active,
    updated_by = 'SYSTEM',
    updated_at = NOW();