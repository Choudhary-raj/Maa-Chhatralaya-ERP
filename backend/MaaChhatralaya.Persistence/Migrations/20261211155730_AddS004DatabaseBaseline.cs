using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MaaChhatralaya.Persistence.Migrations;

[DbContext(typeof(HostelDbContext))]
[Migration("20261211155730_AddS004DatabaseBaseline")]
public sealed class AddS004DatabaseBaseline : Migration
{
    private static readonly EnumDefinition[] EnumDefinitions =
    [
        new("tenant_status_enum", ["Active", "Suspended"]),
        new("subscription_status_enum", ["Activated", "Expired", "Suspended"]),
        new("bed_type_enum", ["Single", "BunkUpper", "BunkLower"]),
        new("attendance_type_enum", ["In", "Out", "RollCall"]),
        new("attendance_source_enum", ["Biometric", "Rfid", "Qr", "Barcode", "Manual"]),
        new("meal_slot_enum", ["Breakfast", "Lunch", "EveningSnacks", "Dinner"]),
        new("lunch_location_enum", ["HostelDining", "SchoolBulkContainer", "IndividualTiffin"]),
        new("visitor_type_enum", ["Parent", "Relative", "Courier", "Vendor", "Other"]),
        new("ticket_priority_enum", ["Normal", "High", "Critical", "Emergency"]),
        new("account_head_type_enum", ["Asset", "Liability", "Income", "Expense"]),
        new("audit_scope_enum", ["Tenant", "Platform", "SupportAccess", "System"]),
        new("audit_retention_category_enum", ["Operational", "Financial", "Platform", "SupportAccess"]),
        new("approval_request_type_enum", ["Discount", "Refund", "PenaltyWaiver", "DepositAdjustment", "CapacityOverride", "PeriodReopen"]),
        new("notification_channel_enum", ["Sms", "WhatsApp", "App", "Email"]),
        new("usage_metric_type_enum", ["Login", "ModuleUse", "StaffActivity", "FeatureUse"]),
        new("user_type_enum", ["Platform", "Staff", "Parent", "Student"]),
        new("user_login_status_enum", ["Active", "Locked", "Exited"]),
        new("staff_category_enum", ["Office", "Kitchen", "Temporary", "Housekeeping", "Security"]),
        new("vendor_category_enum", ["Grocery", "Maintenance", "Service", "Other"]),
        new("period_lock_type_enum", ["Day", "Month", "Year"]),
        new("period_lock_status_enum", ["Locked", "Reopened"]),
        new("lead_source_enum", ["WalkIn", "Referral", "ExistingParent", "SocialMedia", "Website", "Agent", "SchoolReference", "Advertisement"]),
        new("follow_up_type_enum", ["Call", "Meeting", "Visit", "Sms", "WhatsApp", "Email", "Note"]),
        new("document_type_enum", ["Photo", "IdProof", "SchoolCollegeId", "Medical", "Aadhaar", "Pan", "PoliceVerification", "RentAgreement", "License", "IncidentEvidence", "Other"]),
        new("consent_type_enum", ["Parent", "Medical", "EmergencyTreatment", "HostelRules", "PrivacyPolicy"]),
        new("consent_status_enum", ["Active", "Expired", "Revoked"]),
        new("session_revoke_reason_enum", ["Logout", "RoleChanged", "UserLocked", "UserExited", "PasswordChanged", "TokenReuseDetected", "AdminRevoked", "Expired"]),
        new("discount_reason_enum", ["Siblings", "OneTimePayment", "Other"]),
        new("fee_effective_mode_enum", ["Immediate", "NextBillingCycle", "Custom"]),
        new("outbox_status_enum", ["Pending", "Processed", "Dead"]),
        new("sequence_type_enum", ["CustomerCode", "ReceiptVoucher", "PaymentVoucher", "JournalVoucher", "ContraVoucher", "LeadNumber", "EmployeeCode", "SubscriptionInvoice"]),
        new("leave_approval_status_enum", ["Requested", "Approved", "Rejected", "Cancelled"]),
        new("payment_mode_enum", ["Cash", "BankTransfer", "Upi", "Cheque", "Card"]),
        new("system_ledger_role_enum", ["Cash", "Bank", "AccountsReceivable", "FeeIncome", "PenaltyIncome", "FineIncome", "DamageRecoveryIncome", "DiscountAllowed", "SecurityDepositLiability", "TokenAdvanceLiability", "StockInHand", "RationExpense", "VendorPayable"]),
        new("education_level_enum", ["School", "College", "Coaching", "Other"])
    ];

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            DO $s004_extension$
            DECLARE
                existing_schema text;
            BEGIN
                SELECT n.nspname
                INTO existing_schema
                FROM pg_catalog.pg_extension AS e
                JOIN pg_catalog.pg_namespace AS n
                    ON n.oid = e.extnamespace
                WHERE e.extname = 'btree_gist';

                IF FOUND THEN
                    IF existing_schema <> 'public' THEN
                        RAISE EXCEPTION
                            'btree_gist is installed in schema %, expected public',
                            existing_schema;
                    END IF;
                ELSE
                    EXECUTE 'CREATE EXTENSION btree_gist WITH SCHEMA public';
                END IF;
            END;
            $s004_extension$;
            """);

        foreach (var definition in EnumDefinitions)
        {
            migrationBuilder.Sql(EnsureEnumTypeSql(definition));
        }

        migrationBuilder.Sql(
            """
            DO $s004_row_version$
            BEGIN
                IF EXISTS (
                    SELECT 1
                    FROM pg_catalog.pg_proc AS p
                    JOIN pg_catalog.pg_namespace AS n
                        ON n.oid = p.pronamespace
                    WHERE n.nspname = 'public'
                      AND p.proname = 's0_04_increment_row_version')
                THEN
                    RAISE EXCEPTION
                        'public.s0_04_increment_row_version already exists; review it before applying this migration';
                END IF;
            END;
            $s004_row_version$;

            CREATE FUNCTION public.s0_04_increment_row_version()
            RETURNS trigger
            LANGUAGE plpgsql
            SET search_path = pg_catalog
            AS $s004_row_version_function$
            BEGIN
                NEW.row_version := COALESCE(OLD.row_version, 0) + 1;
                RETURN NEW;
            END;
            $s004_row_version_function$;

            REVOKE ALL
                ON FUNCTION public.s0_04_increment_row_version()
                FROM PUBLIC;
            GRANT EXECUTE
                ON FUNCTION public.s0_04_increment_row_version()
                TO maa_chhatralaya_app;
            """);

        migrationBuilder.Sql(
            """
            DO $s004_append_only$
            BEGIN
                IF EXISTS (
                    SELECT 1
                    FROM pg_catalog.pg_proc AS p
                    JOIN pg_catalog.pg_namespace AS n
                        ON n.oid = p.pronamespace
                    WHERE n.nspname = 'public'
                      AND p.proname = 's0_04_reject_append_only_mutation')
                THEN
                    RAISE EXCEPTION
                        'public.s0_04_reject_append_only_mutation already exists; review it before applying this migration';
                END IF;
            END;
            $s004_append_only$;

            CREATE FUNCTION public.s0_04_reject_append_only_mutation()
            RETURNS trigger
            LANGUAGE plpgsql
            SET search_path = pg_catalog
            AS $s004_append_only_function$
            BEGIN
                RAISE EXCEPTION
                    USING ERRCODE = '55000',
                          MESSAGE = 'Append-only records cannot be updated or deleted.';
            END;
            $s004_append_only_function$;

            REVOKE ALL
                ON FUNCTION public.s0_04_reject_append_only_mutation()
                FROM PUBLIC;
            GRANT EXECUTE
                ON FUNCTION public.s0_04_reject_append_only_mutation()
                TO maa_chhatralaya_app;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            DO $s004_down$
            BEGIN
                RAISE EXCEPTION
                    USING ERRCODE = '0A000',
                          MESSAGE = 'S0-04 baseline objects are additive and may be shared. Retain them on persistent databases; discard only an approved disposable verification database.';
            END;
            $s004_down$;
            """);
    }

    private static string EnsureEnumTypeSql(EnumDefinition definition)
    {
        var typeName = QuoteLiteral(definition.Name);
        var expectedLabels = $"ARRAY[{string.Join(", ", definition.Labels.Select(QuoteLiteral))}]::text[]";
        var createLabels = string.Join(", ", definition.Labels.Select(QuoteLiteral));

        return $"""
            DO $s004_enum$
            DECLARE
                matching_count integer;
                existing_oid oid;
                existing_schema text;
                existing_owner text;
                existing_labels text[];
            BEGIN
                IF EXISTS (
                    SELECT 1
                    FROM pg_catalog.pg_type AS t
                    JOIN pg_catalog.pg_namespace AS n
                        ON n.oid = t.typnamespace
                    WHERE t.typname = {typeName}
                      AND n.nspname <> 'public')
                THEN
                    RAISE EXCEPTION
                        'Type name % already exists outside the approved public schema',
                        {typeName};
                END IF;

                SELECT count(*)
                INTO matching_count
                FROM pg_catalog.pg_type AS t
                JOIN pg_catalog.pg_namespace AS n
                    ON n.oid = t.typnamespace
                WHERE n.nspname = 'public'
                  AND t.typname = {typeName}
                  AND t.typtype = 'e';

                IF matching_count > 1 THEN
                    RAISE EXCEPTION
                        'Enum type name % exists in multiple schemas',
                        {typeName};
                ELSIF matching_count = 1 THEN
                    SELECT t.oid, n.nspname, pg_catalog.pg_get_userbyid(t.typowner)
                    INTO existing_oid, existing_schema, existing_owner
                    FROM pg_catalog.pg_type AS t
                    JOIN pg_catalog.pg_namespace AS n
                        ON n.oid = t.typnamespace
                    WHERE n.nspname = 'public'
                      AND t.typname = {typeName}
                      AND t.typtype = 'e';

                    IF existing_schema <> 'public' THEN
                        RAISE EXCEPTION
                            'Enum type % exists in schema %, expected public',
                            {typeName},
                            existing_schema;
                    END IF;

                    IF existing_owner = 'maa_chhatralaya_app' THEN
                        RAISE EXCEPTION
                            'Runtime role must not own baseline enum public.%',
                            {typeName};
                    END IF;

                    SELECT array_agg(e.enumlabel::text ORDER BY e.enumsortorder)
                    INTO existing_labels
                    FROM pg_catalog.pg_enum AS e
                    WHERE e.enumtypid = existing_oid;

                    IF existing_labels IS DISTINCT FROM {expectedLabels} THEN
                        RAISE EXCEPTION
                            'Enum type public.% has labels that do not match the approved S0-04 manifest',
                            {typeName};
                    END IF;

                    IF NOT has_type_privilege(current_user, existing_oid, 'USAGE') THEN
                        RAISE EXCEPTION
                            'Migration role lacks USAGE on existing enum public.%; review ownership and grants',
                            {typeName};
                    END IF;
                ELSE
                    IF EXISTS (
                        SELECT 1
                        FROM pg_catalog.pg_type AS t
                        JOIN pg_catalog.pg_namespace AS n
                            ON n.oid = t.typnamespace
                        WHERE n.nspname = 'public'
                          AND t.typname = {typeName})
                    THEN
                        RAISE EXCEPTION
                            'A non-enum type named % already exists; review the catalog before applying S0-04',
                            {typeName};
                    END IF;

                    EXECUTE format(
                        'CREATE TYPE public.%I AS ENUM (%s)',
                        {typeName},
                        {QuoteLiteral(createLabels)});
                END IF;
            END;
            $s004_enum$;
            """;
    }

    private static string QuoteLiteral(string value) =>
        $"'{value.Replace("'", "''", StringComparison.Ordinal)}'";

    private sealed record EnumDefinition(string Name, string[] Labels);
}
