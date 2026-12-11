\set ON_ERROR_STOP on

\if :{?s0_04_provisioning_approved}
\else
\echo 'STOP: supply -v s0_04_provisioning_approved=true after approving this target.'
\quit
\endif

\if :s0_04_provisioning_approved
\else
\echo 'STOP: provisioning approval flag must be true.'
\quit
\endif

\echo 'S0-04 role provisioning target database: ' :DBNAME

BEGIN;

SELECT
    'CREATE ROLE maa_chhatralaya_app LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT NOBYPASSRLS NOREPLICATION'
WHERE NOT EXISTS (
    SELECT 1
    FROM pg_catalog.pg_roles
    WHERE rolname = 'maa_chhatralaya_app')
\gexec

SELECT
    'CREATE ROLE maa_chhatralaya_migrator LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT NOBYPASSRLS NOREPLICATION'
WHERE NOT EXISTS (
    SELECT 1
    FROM pg_catalog.pg_roles
    WHERE rolname = 'maa_chhatralaya_migrator')
\gexec

DO $s004_role_bootstrap$
DECLARE
    app_role_oid oid;
    migrator_role_oid oid;
BEGIN
    SELECT oid
    INTO app_role_oid
    FROM pg_catalog.pg_roles
    WHERE rolname = 'maa_chhatralaya_app';

    SELECT oid
    INTO migrator_role_oid
    FROM pg_catalog.pg_roles
    WHERE rolname = 'maa_chhatralaya_migrator';

    IF EXISTS (
        SELECT 1
        FROM pg_catalog.pg_roles
        WHERE oid IN (app_role_oid, migrator_role_oid)
          AND (
              NOT rolcanlogin
              OR rolsuper
              OR rolcreatedb
              OR rolcreaterole
              OR rolinherit
              OR rolreplication
              OR rolbypassrls))
    THEN
        RAISE EXCEPTION
            'S0-04 roles have unsafe or incompatible attributes; review them manually';
    END IF;

    IF EXISTS (
        SELECT 1
        FROM pg_catalog.pg_auth_members
        WHERE member IN (app_role_oid, migrator_role_oid))
    THEN
        RAISE EXCEPTION
            'S0-04 roles have role memberships; review effective privileges before proceeding';
    END IF;

    IF EXISTS (
        SELECT 1
        FROM pg_catalog.pg_class
        WHERE relowner = app_role_oid)
    THEN
        RAISE EXCEPTION
            'Runtime role owns database relations; review ownership before proceeding';
    END IF;
END;
$s004_role_bootstrap$;

SELECT format(
    'GRANT CONNECT ON DATABASE %I TO maa_chhatralaya_app, maa_chhatralaya_migrator',
    current_database())
\gexec

REVOKE ALL ON SCHEMA public FROM maa_chhatralaya_app;
GRANT USAGE ON SCHEMA public TO maa_chhatralaya_app;
GRANT USAGE, CREATE ON SCHEMA public TO maa_chhatralaya_migrator;
DO $s004_history_grant$
BEGIN
    IF to_regclass('public."__EFMigrationsHistory"') IS NULL THEN
        RAISE EXCEPTION
            'EF migration history is missing; apply the approved historical migration chain before role provisioning';
    END IF;
END;
$s004_history_grant$;

GRANT SELECT, INSERT, UPDATE
    ON TABLE public."__EFMigrationsHistory"
    TO maa_chhatralaya_migrator;

ALTER DEFAULT PRIVILEGES FOR ROLE maa_chhatralaya_migrator
    IN SCHEMA public
    GRANT USAGE ON TYPES TO maa_chhatralaya_app;

DO $s004_privilege_check$
BEGIN
    IF has_schema_privilege('maa_chhatralaya_app', 'public', 'CREATE') THEN
        RAISE EXCEPTION
            'Runtime role effectively has CREATE on public; inspect inherited and PUBLIC grants';
    END IF;

    IF EXISTS (
        SELECT 1
        FROM pg_catalog.pg_class AS c
        WHERE c.relkind IN ('r', 'p', 'v', 'm', 'f')
          AND (
              has_table_privilege(
                  'maa_chhatralaya_app',
                  c.oid,
                  'DELETE')
              OR has_table_privilege(
                  'maa_chhatralaya_app',
                  c.oid,
                  'TRUNCATE')))
    THEN
        RAISE EXCEPTION
            'Runtime role effectively has DELETE or TRUNCATE on a public relation; inspect inherited and PUBLIC grants';
    END IF;
END;
$s004_privilege_check$;

COMMIT;

\echo 'S0-04 roles provisioned without passwords. Configure distinct credentials through the approved secret/authentication mechanism.'
