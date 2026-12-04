-- ============================================================================
-- Maa Chhatralaya Management Software (SaaS-Ready)
-- File: database/seeds/master_seed.sql
-- Purpose: Orchestrate ordered, transactional seed execution with RLS context
-- Execution: psql -v ON_ERROR_STOP=1 -h <host> -U <user> -d <db> -f database/seeds/master_seed.sql
-- ============================================================================

BEGIN;

-- Set seed/super-admin context for Row-Level Security (RLS) policies
SELECT set_config('app.is_platform_super_admin', 'true', true);
SELECT set_config('app.current_tenant_id', '', true);

\ir 001_roles.sql
\ir 002_chart_of_accounts.sql
\ir 003_default_tenant.sql
\ir 004_privacy_settings.sql
\ir 005_notification_templates.sql

COMMIT;