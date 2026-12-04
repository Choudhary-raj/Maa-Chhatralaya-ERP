-- ============================================================================
-- Maa Chhatralaya Management Software (SaaS-Ready)
-- File: database/seeds/002_chart_of_accounts.sql
-- Purpose: Seed standard Chart of Accounts (Assets, Liabilities, Income, Expenses)
-- ============================================================================

INSERT INTO account_heads (
    account_head_id,
    tenant_id,
    account_code,
    account_name,
    account_type,
    parent_account_id,
    normal_balance,
    is_system_account,
    is_active,
    description,
    created_by,
    updated_by,
    created_at,
    updated_at
)
VALUES
    -- ASSETS
    ('22222222-2222-4222-8222-000000000100'::uuid, NULL, 'AST-1000', 'Assets', 'ASSET', NULL, 'DEBIT', TRUE, TRUE, 'Root Asset Group', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000101'::uuid, NULL, 'AST-1100', 'Cash in Hand', 'ASSET', '22222222-2222-4222-8222-000000000100'::uuid, 'DEBIT', TRUE, TRUE, 'Petty cash and physical cash collected at hostel/mess counter', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000102'::uuid, NULL, 'AST-1105', 'Bank Accounts (UPI / NEFT / Cheque)', 'ASSET', '22222222-2222-4222-8222-000000000100'::uuid, 'DEBIT', TRUE, TRUE, 'Primary bank operating and settlement accounts', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000103'::uuid, NULL, 'AST-1110', 'Post-Dated Cheques (PDC) in Hand', 'ASSET', '22222222-2222-4222-8222-000000000100'::uuid, 'DEBIT', TRUE, TRUE, 'PDC cheques received from residents/guardians pending realization', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000110'::uuid, NULL, 'AST-1200', 'Student / Resident Fee Receivables', 'ASSET', '22222222-2222-4222-8222-000000000100'::uuid, 'DEBIT', TRUE, TRUE, 'Billed hostel/mess fee installments pending collection', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000120'::uuid, NULL, 'AST-1300', 'Mess & Kitchen Inventory Stock', 'ASSET', '22222222-2222-4222-8222-000000000100'::uuid, 'DEBIT', TRUE, TRUE, 'Grains, groceries, provisions, and kitchen consumables stock', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000121'::uuid, NULL, 'AST-1305', 'Housekeeping & Maintenance Stock', 'ASSET', '22222222-2222-4222-8222-000000000100'::uuid, 'DEBIT', TRUE, TRUE, 'Cleaning supplies, electrical/plumbing spares, and linen stock', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000130'::uuid, NULL, 'AST-1400', 'Building & Lease Deposits Receivable', 'ASSET', '22222222-2222-4222-8222-000000000100'::uuid, 'DEBIT', TRUE, TRUE, 'Security deposit paid to property landlords/lessors', 'SYSTEM', 'SYSTEM', NOW(), NOW()),

    -- LIABILITIES
    ('22222222-2222-4222-8222-000000000200'::uuid, NULL, 'LIA-2000', 'Liabilities', 'LIABILITY', NULL, 'CREDIT', TRUE, TRUE, 'Root Liability Group', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000201'::uuid, NULL, 'LIA-2100', 'Resident Security Deposits Liability', 'LIABILITY', '22222222-2222-4222-8222-000000000200'::uuid, 'CREDIT', TRUE, TRUE, 'Refundable/adjustable security deposits held from residents', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000202'::uuid, NULL, 'LIA-2105', 'Advance Fee & Token Booking Liability', 'LIABILITY', '22222222-2222-4222-8222-000000000200'::uuid, 'CREDIT', TRUE, TRUE, 'Advance payments and token bookings before installment recognition', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000210'::uuid, NULL, 'LIA-2200', 'Accounts Payable — Vendors & Suppliers', 'LIABILITY', '22222222-2222-4222-8222-000000000200'::uuid, 'CREDIT', TRUE, TRUE, 'Amounts payable to grocery, maintenance, and utility vendors', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000220'::uuid, NULL, 'LIA-2300', 'Deposit Refund / Settlement Payable', 'LIABILITY', '22222222-2222-4222-8222-000000000200'::uuid, 'CREDIT', TRUE, TRUE, 'Approved net security deposit refunds payable upon checkout', 'SYSTEM', 'SYSTEM', NOW(), NOW()),

    -- INCOME
    ('22222222-2222-4222-8222-000000000300'::uuid, NULL, 'INC-3000', 'Income', 'INCOME', NULL, 'CREDIT', TRUE, TRUE, 'Root Income Group', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000301'::uuid, NULL, 'INC-3100', 'Hostel Accommodation / Room Rent Income', 'INCOME', '22222222-2222-4222-8222-000000000300'::uuid, 'CREDIT', TRUE, TRUE, 'Recurring room and bed rent charges', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000302'::uuid, NULL, 'INC-3105', 'Mess / Meal Plan Income', 'INCOME', '22222222-2222-4222-8222-000000000300'::uuid, 'CREDIT', TRUE, TRUE, 'Breakfast, lunch, snacks, dinner, and tiffin meal charges', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000310'::uuid, NULL, 'INC-3200', 'Admission & Registration Fees', 'INCOME', '22222222-2222-4222-8222-000000000300'::uuid, 'CREDIT', TRUE, TRUE, 'One-time admission/onboarding fees', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000320'::uuid, NULL, 'INC-3300', 'Fines, Late Fees & Damage Recoveries', 'INCOME', '22222222-2222-4222-8222-000000000300'::uuid, 'CREDIT', TRUE, TRUE, 'Late fee charges, cheque bounce charges, incident/damage recoveries, and deposit forfeitures', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000390'::uuid, NULL, 'INC-3900', 'Fee Discounts & Concessions', 'INCOME', '22222222-2222-4222-8222-000000000300'::uuid, 'DEBIT', TRUE, TRUE, 'Approved fee discounts and scholarships (contra-revenue)', 'SYSTEM', 'SYSTEM', NOW(), NOW()),

    -- EXPENSES
    ('22222222-2222-4222-8222-000000000400'::uuid, NULL, 'EXP-4000', 'Expenses', 'EXPENSE', NULL, 'DEBIT', TRUE, TRUE, 'Root Expense Group', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000401'::uuid, NULL, 'EXP-4100', 'Groceries, Vegetables & Kitchen Provisions', 'EXPENSE', '22222222-2222-4222-8222-000000000400'::uuid, 'DEBIT', TRUE, TRUE, 'Daily mess groceries, dairy, vegetables, and cooking fuel/gas', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000402'::uuid, NULL, 'EXP-4105', 'Tiffin Packaging & Delivery Expense', 'EXPENSE', '22222222-2222-4222-8222-000000000400'::uuid, 'DEBIT', TRUE, TRUE, 'Tiffin containers, packaging, and delivery logistics expenses', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000410'::uuid, NULL, 'EXP-4200', 'Staff Salaries, Wages & Allowances', 'EXPENSE', '22222222-2222-4222-8222-000000000400'::uuid, 'DEBIT', TRUE, TRUE, 'Wardens, cooks, helpers, security, and support staff payroll', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000420'::uuid, NULL, 'EXP-4300', 'Building Rent / Lease Expense', 'EXPENSE', '22222222-2222-4222-8222-000000000400'::uuid, 'DEBIT', TRUE, TRUE, 'Monthly hostel/mess property rent or lease expense', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000430'::uuid, NULL, 'EXP-4400', 'Electricity, Water & Utility Bills', 'EXPENSE', '22222222-2222-4222-8222-000000000400'::uuid, 'DEBIT', TRUE, TRUE, 'Commercial electricity, water tanker/municipal water, and internet bills', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000440'::uuid, NULL, 'EXP-4500', 'Repairs, Maintenance & Housekeeping', 'EXPENSE', '22222222-2222-4222-8222-000000000400'::uuid, 'DEBIT', TRUE, TRUE, 'Room/bed repairs, plumbing, electrical maintenance, and cleaning supplies', 'SYSTEM', 'SYSTEM', NOW(), NOW()),
    ('22222222-2222-4222-8222-000000000450'::uuid, NULL, 'EXP-4600', 'Software, SaaS & Administrative Expenses', 'EXPENSE', '22222222-2222-4222-8222-000000000400'::uuid, 'DEBIT', TRUE, TRUE, 'Platform subscription, SMS/WhatsApp/email gateway, printing, and office expenses', 'SYSTEM', 'SYSTEM', NOW(), NOW())
ON CONFLICT (account_head_id) DO UPDATE SET
    account_name = EXCLUDED.account_name,
    account_type = EXCLUDED.account_type,
    normal_balance = EXCLUDED.normal_balance,
    description = EXCLUDED.description,
    is_active = EXCLUDED.is_active,
    updated_by = 'SYSTEM',
    updated_at = NOW();