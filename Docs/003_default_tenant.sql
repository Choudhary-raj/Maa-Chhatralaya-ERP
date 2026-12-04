-- ============================================================================
-- Maa Chhatralaya Management Software
-- File: 003_default_tenant.sql
-- Purpose: Create Default Tenant and Main Branch
-- Compatible With: SCHEMA_v1.6_complete-v7.sql
-- ============================================================================

BEGIN;

-- ============================================================================
-- DEFAULT TENANT
-- ============================================================================

INSERT INTO tenants
(
    tenant_code,
    organization_name,
    business_mode,
    flat_mode_enabled,
    is_active
)
SELECT
    'MAA_CHHATRALAYA',
    'Maa Chhatralaya',
    'COMBINED',
    TRUE,
    TRUE
WHERE NOT EXISTS
(
    SELECT 1
    FROM tenants
    WHERE tenant_code = 'MAA_CHHATRALAYA'
);

-- ============================================================================
-- DEFAULT MAIN BRANCH
-- ============================================================================

INSERT INTO branches
(
    tenant_id,
    branch_code,
    branch_name,
    address,
    city,
    state,
    pincode,
    is_active
)
SELECT
    t.tenant_id,
    'MAIN',
    'Maa Chhatralaya Main Campus',
    'Kanchanwadi',
    'Chhatrapati Sambhajinagar',
    'Maharashtra',
    '431001',
    TRUE
FROM tenants t
WHERE t.tenant_code = 'MAA_CHHATRALAYA'
AND NOT EXISTS
(
    SELECT 1
    FROM branches b
    WHERE b.tenant_id = t.tenant_id
      AND b.branch_code = 'MAIN'
);

COMMIT;