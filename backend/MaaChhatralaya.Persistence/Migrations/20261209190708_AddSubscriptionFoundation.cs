using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSubscriptionFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "subscription_plans",
                columns: table => new
                {
                    SubscriptionPlanId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    MonthlyPrice = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    AnnualPrice = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    MaxActiveUsers = table.Column<int>(type: "integer", nullable: true),
                    MaxStudents = table.Column<int>(type: "integer", nullable: true),
                    MaxBranches = table.Column<int>(type: "integer", nullable: true),
                    MaxHostels = table.Column<int>(type: "integer", nullable: true),
                    MaxActiveBeds = table.Column<int>(type: "integer", nullable: true),
                    IsCustomPricing = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subscription_plans", x => x.SubscriptionPlanId);
                });

            migrationBuilder.CreateTable(
                name: "tenant_subscriptions",
                columns: table => new
                {
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    SubscriptionPlanId = table.Column<long>(type: "bigint", nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TrialStartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TrialEndsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TrialDurationDays = table.Column<int>(type: "integer", nullable: true),
                    TrialExtendedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    TrialExtendedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TrialExtensionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ChangedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    ChangedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PreviousStatus = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    NewStatus = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PreviousPlanId = table.Column<long>(type: "bigint", nullable: true),
                    NewPlanId = table.Column<long>(type: "bigint", nullable: true),
                    ChangeReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_subscriptions", x => x.TenantId);
                    table.ForeignKey(
                        name: "FK_tenant_subscriptions_subscription_plans_SubscriptionPlanId",
                        column: x => x.SubscriptionPlanId,
                        principalTable: "subscription_plans",
                        principalColumn: "SubscriptionPlanId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tenant_subscriptions_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "TenantId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "subscription_plans",
                columns: new[] { "SubscriptionPlanId", "AnnualPrice", "Code", "CreatedAtUtc", "Currency", "Description", "IsActive", "IsCustomPricing", "MaxActiveBeds", "MaxActiveUsers", "MaxBranches", "MaxHostels", "MaxStudents", "MonthlyPrice", "Name" },
                values: new object[,]
                {
                    { 1L, null, "STARTER", new DateTime(2026, 12, 10, 0, 0, 0, 0, DateTimeKind.Utc), "INR", "Starter subscription plan.", true, false, 100, 5, 1, 1, 100, 999m, "Starter" },
                    { 2L, null, "PROFESSIONAL", new DateTime(2026, 12, 10, 0, 0, 0, 0, DateTimeKind.Utc), "INR", "Professional subscription plan.", true, false, 500, 20, 3, 3, 500, 2999m, "Professional" },
                    { 3L, null, "ENTERPRISE", new DateTime(2026, 12, 10, 0, 0, 0, 0, DateTimeKind.Utc), "INR", "Custom enterprise subscription plan.", true, true, null, null, null, null, null, null, "Enterprise" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_subscription_plans_Code",
                table: "subscription_plans",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tenant_subscriptions_Status",
                table: "tenant_subscriptions",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_subscriptions_SubscriptionPlanId",
                table: "tenant_subscriptions",
                column: "SubscriptionPlanId");

            migrationBuilder.Sql(
                """
                SELECT setval(
                    pg_get_serial_sequence('subscription_plans', 'SubscriptionPlanId'),
                    GREATEST(
                        COALESCE(
                            (SELECT MAX("SubscriptionPlanId") FROM subscription_plans),
                            1),
                        1));

                INSERT INTO tenant_subscriptions
                    ("TenantId", "Status", "NewStatus", "CreatedAtUtc", "UpdatedAtUtc")
                SELECT
                    "TenantId",
                    'Unassigned',
                    'Unassigned',
                    NOW(),
                    NOW()
                FROM tenants
                ON CONFLICT ("TenantId") DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tenant_subscriptions");

            migrationBuilder.DropTable(
                name: "subscription_plans");
        }
    }
}
