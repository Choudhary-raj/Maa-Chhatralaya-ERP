-- ============================================================================
-- Maa Chhatralaya Management Software
-- File: 005_notification_templates.sql
-- Purpose: Default Notification Templates
-- Depends On: 003_default_tenant.sql
-- Compatible With: SCHEMA_v1.6_complete-v7.sql
-- ============================================================================

BEGIN;

INSERT INTO notification_templates
(
    tenant_id,
    template_code,
    channel,
    version_no,
    subject_line,
    body_template,
    is_active
)
SELECT
    t.tenant_id,
    nt.template_code,
    nt.channel::notification_channel_enum,
    1,
    nt.subject_line,
    nt.body_template,
    TRUE
FROM tenants t

CROSS JOIN
(
    VALUES

    (
        'FEE_REMINDER_DUE',
        'WHATSAPP',
        'Fee Installment Reminder',
        'Namaste {{guardian_name}}, fee installment of INR {{amount}} for {{student_name}} is due on {{due_date}}. - {{tenant_name}}'
    ),

    (
        'LEAVE_OVERDUE_ALERT',
        'SMS',
        'Leave Return Overdue Alert',
        'Alert: {{student_name}} has not returned from leave. Expected return was {{expected_return_at}}. Please contact the hostel office immediately.'
    ),

    (
        'PDC_REMINDER',
        'EMAIL',
        'PDC Deposit Reminder',
        'Dear {{guardian_name}}, cheque number {{cheque_number}} for INR {{amount}} is scheduled for deposit on {{cheque_date}}.'
    ),

    (
        'WELCOME_ADMISSION',
        'EMAIL',
        'Admission Confirmation',
        'Welcome {{student_name}} to {{tenant_name}}. Your admission has been successfully confirmed. Branch: {{branch_name}}, Bed: {{bed_code}}.'
    ),

    (
        'PAYMENT_RECEIPT',
        'EMAIL',
        'Payment Receipt',
        'We have received INR {{amount}} from {{guardian_name}} for {{student_name}}. Receipt No: {{receipt_number}}.'
    ),

    (
        'DEPOSIT_SETTLEMENT',
        'EMAIL',
        'Security Deposit Settlement',
        'Security deposit settlement for {{student_name}} has been completed. Net settlement amount: INR {{net_settlement_amount}}.'
    )

) AS nt
(
    template_code,
    channel,
    subject_line,
    body_template
)

WHERE t.tenant_code = 'MAA_CHHATRALAYA'

ON CONFLICT
(
    tenant_id,
    template_code,
    channel,
    version_no
)
DO NOTHING;

COMMIT;