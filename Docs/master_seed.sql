-- ============================================================================
-- Maa Chhatralaya Management Software
-- File: master_seed.sql
-- Purpose: Execute all seed files in correct dependency order
-- Compatible With: PostgreSQL 16+
-- ============================================================================

\echo ''
\echo '============================================='
\echo 'Maa Chhatralaya Master Seed Started'
\echo '============================================='
\echo ''

-- --------------------------------------------------------------------------
-- STEP 1 : Tenant Foundation
-- --------------------------------------------------------------------------

\echo 'Executing 003_default_tenant.sql'
\i 003_default_tenant.sql

-- --------------------------------------------------------------------------
-- STEP 2 : System Roles
-- --------------------------------------------------------------------------

\echo 'Executing 001_roles.sql'
\i 001_roles.sql

-- --------------------------------------------------------------------------
-- STEP 3 : Chart Of Accounts
-- --------------------------------------------------------------------------

\echo 'Executing 002_chart_of_accounts.sql'
\i 002_chart_of_accounts.sql

-- --------------------------------------------------------------------------
-- STEP 4 : Privacy Defaults
-- --------------------------------------------------------------------------

\echo 'Executing 004_privacy_settings.sql'
\i 004_privacy_settings.sql

-- --------------------------------------------------------------------------
-- STEP 5 : Notification Templates
-- --------------------------------------------------------------------------

\echo 'Executing 005_notification_templates.sql'
\i 005_notification_templates.sql

\echo ''
\echo '============================================='
\echo 'Master Seed Completed Successfully'
\echo '============================================='
\echo ''