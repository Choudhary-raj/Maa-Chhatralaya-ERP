-- ============================================================================
-- Maa Chhatralaya Management Software
-- File: 004_privacy_settings.sql
-- Purpose: Default Privacy Configuration
-- Depends On: 003_default_tenant.sql
-- Compatible With: SCHEMA_v1.6_complete-v7.sql
-- ============================================================================

BEGIN;

INSERT INTO tenant_privacy_settings
(
    tenant_id,
    default_privacy_mode,
    require_owner_approval,
    mask_pii_fields,
    mask_financial_summary,
    updated_by_user_id,
    updated_at
)
SELECT
    t.tenant_id,
    'MASKED',
    TRUE,
    TRUE,
    FALSE,
    NULL,
    NOW()
FROM tenants t
WHERE t.tenant_code = 'MAA_CHHATRALAYA'

ON CONFLICT (tenant_id)
DO UPDATE
SET
    default_privacy_mode    = EXCLUDED.default_privacy_mode,
    require_owner_approval  = EXCLUDED.require_owner_approval,
    mask_pii_fields         = EXCLUDED.mask_pii_fields,
    mask_financial_summary  = EXCLUDED.mask_financial_summary,
    updated_at              = NOW();

COMMIT;