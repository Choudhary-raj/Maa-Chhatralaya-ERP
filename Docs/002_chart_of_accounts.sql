-- ============================================================================
-- Maa Chhatralaya Management Software
-- File: 002_chart_of_accounts.sql
-- Purpose: Standard Chart of Accounts
-- Schema Compatible: SCHEMA_v1.6_complete-v7.sql
-- Depends On: 003_default_tenant.sql
-- ============================================================================

BEGIN;

INSERT INTO account_heads
(
    tenant_id,
    account_code,
    account_name,
    account_type,
    is_active
)
SELECT
    t.tenant_id,
    coa.account_code,
    coa.account_name,
    coa.account_type,
    TRUE
FROM tenants t

CROSS JOIN
(
    VALUES

    -- =========================
    -- ASSETS
    -- =========================

    ('AST-1100','Cash In Hand','ASSET'),
    ('AST-1105','Bank Account','ASSET'),
    ('AST-1110','PDC Cheques In Hand','ASSET'),
    ('AST-1200','Student Fee Receivables','ASSET'),
    ('AST-1300','Kitchen Inventory Stock','ASSET'),
    ('AST-1305','Maintenance Inventory Stock','ASSET'),
    ('AST-1400','Lease Deposit Receivable','ASSET'),

    -- =========================
    -- LIABILITIES
    -- =========================

    ('LIA-2100','Security Deposit Liability','LIABILITY'),
    ('LIA-2105','Advance Fee Liability','LIABILITY'),
    ('LIA-2200','Accounts Payable','LIABILITY'),
    ('LIA-2300','Deposit Settlement Payable','LIABILITY'),

    -- =========================
    -- INCOME
    -- =========================

    ('INC-3100','Hostel Accommodation Income','INCOME'),
    ('INC-3105','Mess Income','INCOME'),
    ('INC-3200','Admission Fees','INCOME'),
    ('INC-3300','Late Fees And Fines','INCOME'),
    ('INC-3900','Discount And Concession Adjustment','INCOME'),

    -- =========================
    -- EXPENSES
    -- =========================

    ('EXP-4100','Groceries And Kitchen Supplies','EXPENSE'),
    ('EXP-4105','Tiffin Delivery Expense','EXPENSE'),
    ('EXP-4200','Salary And Wages','EXPENSE'),
    ('EXP-4300','Building Rent Expense','EXPENSE'),
    ('EXP-4400','Electricity Water Utilities','EXPENSE'),
    ('EXP-4500','Repair And Maintenance Expense','EXPENSE'),
    ('EXP-4600','Software And Administrative Expense','EXPENSE')

) AS coa
(
    account_code,
    account_name,
    account_type
)

WHERE t.tenant_code = 'MAA_CHHATRALAYA'

ON CONFLICT (tenant_id, account_code)
DO NOTHING;

COMMIT;