-- ============================================================================
-- Maa Chhatralaya Management Software (SaaS-Ready)
-- File: database/seeds/005_notification_templates.sql
-- Purpose: Seed baseline operational reminders & Sprint-11 email templates
-- ============================================================================

INSERT INTO notification_templates (
    template_id,
    tenant_id,
    template_code,
    channel,
    subject,
    body_template,
    is_active,
    created_by,
    updated_by,
    created_at,
    updated_at
)
VALUES
    (
        '55555555-5555-4555-8555-000000000001'::uuid,
        '00000000-0000-4000-8000-000000000001'::uuid,
        'FEE_REMINDER_DUE',
        'WHATSAPP',
        'Fee Installment Reminder',
        'Namaste {{guardian_name}}, fee installment of INR {{amount}} for {{student_name}} is due on {{due_date}}. - {{tenant_name}}',
        TRUE,
        'SYSTEM',
        'SYSTEM',
        NOW(),
        NOW()
    ),
    (
        '55555555-5555-4555-8555-000000000002'::uuid,
        '00000000-0000-4000-8000-000000000001'::uuid,
        'LEAVE_OVERDUE_ALERT',
        'SMS',
        'Leave Return Overdue Alert',
        'Alert: {{student_name}} has not returned from leave (expected {{expected_return_at}}). Please contact Warden. - {{tenant_name}}',
        TRUE,
        'SYSTEM',
        'SYSTEM',
        NOW(),
        NOW()
    ),
    (
        '55555555-5555-4555-8555-000000000003'::uuid,
        '00000000-0000-4000-8000-000000000001'::uuid,
        'PDC_REMINDER',
        'EMAIL',
        'Upcoming PDC Deposit Reminder',
        'Dear {{guardian_name}}, post-dated cheque #{{cheque_number}} of INR {{amount}} for {{student_name}} is scheduled for deposit on {{cheque_date}} at {{tenant_name}}.',
        TRUE,
        'SYSTEM',
        'SYSTEM',
        NOW(),
        NOW()
    ),
    (
        '55555555-5555-4555-8555-000000000004'::uuid,
        '00000000-0000-4000-8000-000000000001'::uuid,
        'WELCOME_ADMISSION',
        'EMAIL',
        'Welcome to {{tenant_name}} — Admission Confirmed ({{admission_code}})',
        'Dear {{student_name}} / {{guardian_name}}, welcome to {{tenant_name}} ({{branch_name}}). Your admission ({{admission_code}}) is confirmed with Bed {{bed_code}} effective {{check_in_date}}. Please keep your onboarding details and hostel guidelines handy.',
        TRUE,
        'SYSTEM',
        'SYSTEM',
        NOW(),
        NOW()
    ),
    (
        '55555555-5555-4555-8555-000000000005'::uuid,
        '00000000-0000-4000-8000-000000000001'::uuid,
        'PAYMENT_RECEIPT',
        'EMAIL',
        'Payment Receipt #{{receipt_number}} — {{tenant_name}}',
        'Dear {{guardian_name}}, we have received a payment of INR {{amount}} via {{payment_mode}} on {{payment_date}} for {{student_name}} (Receipt #{{receipt_number}}). Pending balance: INR {{balance_due}}.',
        TRUE,
        'SYSTEM',
        'SYSTEM',
        NOW(),
        NOW()
    ),
    (
        '55555555-5555-4555-8555-000000000006'::uuid,
        '00000000-0000-4000-8000-000000000001'::uuid,
        'DEPOSIT_SETTLEMENT',
        'EMAIL',
        'Security Deposit Settlement Statement — {{student_name}} ({{tenant_name}})',
        'Dear {{guardian_name}}, the security deposit settlement for {{student_name}} (Checkout Date: {{checkout_date}}) has been processed. Gross Deposit: INR {{deposit_amount}}, Deductions (Dues/Damages): INR {{deduction_amount}}, Net Refund/Settlement: INR {{net_settlement_amount}}.',
        TRUE,
        'SYSTEM',
        'SYSTEM',
        NOW(),
        NOW()
    )
ON CONFLICT (template_id) DO UPDATE SET
    subject = EXCLUDED.subject,
    body_template = EXCLUDED.body_template,
    is_active = EXCLUDED.is_active,
    updated_by = 'SYSTEM',
    updated_at = NOW();