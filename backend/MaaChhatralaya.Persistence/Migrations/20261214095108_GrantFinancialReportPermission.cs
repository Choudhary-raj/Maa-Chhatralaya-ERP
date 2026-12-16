using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GrantFinancialReportPermission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO public."RolePermissionGrants" ("RoleId", "TenantId", "PermissionCode")
                SELECT "RoleId", NULL, 'finance.reporting.read'
                FROM public.system_roles
                WHERE "TenantId" IS NULL AND "IsSystemRole" = TRUE
                  AND "RoleCode" IN ('ADMIN', 'SUPER_ADMIN')
                ON CONFLICT DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException(
                "Reporting permission grants require a separately controlled rollback.");
        }
    }
}
