-- ============================================================================
-- Maa Chhatralaya Management Software (SaaS-Ready)
-- File: database/seeds/004_privacy_settings.sql
-- Purpose: Seed default tenant privacy configuration (FULL / MASKED / APPROVAL)
-- ============================================================================

INSERT INTO tenant_privacy_settings (
    privacy_setting_id,
    tenant_id,
    default_privacy_mode,
    require_owner_approval,
    mask_pii_fields,
    mask_financial_summary,
    created_by,
    updated_by,
    created_at,
    updated_at
)
VALUES (
    '33333333-3333-4333-8333-000000000001'::uuid,
    '00000000-0000-4000-8000-000000000001'::uuid,
    'MASKED',
    TRUE,
    TRUE,
    FALSE,
    'SYSTEM',
    'SYSTEM',
    NOW(),
    NOW()
)
ON CONFLICT (tenant_id) DO UPDATE SET
    default_privacy_mode = EXCLUDED.default_privacy_mode,
    require_owner_approval = EXCLUDED.require_owner_approval,
    mask_pii_fields = EXCLUDED.mask_pii_fields,
    mask_financial_summary = EXCLUDED.mask_financial_summary,
    updated_by = 'SYSTEM',
    updated_at = NOW();