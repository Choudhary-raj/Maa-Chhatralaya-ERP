-- Disposable verification relation only. Do not execute against legacy tables.
ALTER TABLE s0_04_verification.tenant_rows
    ENABLE ROW LEVEL SECURITY;

ALTER TABLE s0_04_verification.tenant_rows
    FORCE ROW LEVEL SECURITY;

CREATE POLICY s0_04_tenant_isolation
    ON s0_04_verification.tenant_rows
    USING (
        tenant_id =
        NULLIF(current_setting('app.tenant_id', true), '')::bigint)
    WITH CHECK (
        tenant_id =
        NULLIF(current_setting('app.tenant_id', true), '')::bigint);
