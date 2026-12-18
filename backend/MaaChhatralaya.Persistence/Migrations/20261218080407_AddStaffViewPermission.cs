using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffViewPermission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Additive only: one definition and one global grant per built-in owner role. Nothing that
            // already exists is updated or removed, and rerunning is harmless. No other role gains it:
            // staff.view is reserved for the built-in ADMIN and SUPER_ADMIN roles in code as well.
            migrationBuilder.Sql(
                """
                INSERT INTO public."PermissionDefinitions" ("Code", "Description", "CreatedAt")
                VALUES ('staff.view', 'View the tenant staff list', now())
                ON CONFLICT DO NOTHING;

                INSERT INTO public."RolePermissionGrants" ("RoleId", "TenantId", "PermissionCode")
                SELECT role."RoleId", NULL, 'staff.view'
                FROM public.system_roles AS role
                WHERE role."TenantId" IS NULL AND role."IsSystemRole" = TRUE
                  AND role."RoleCode" IN ('ADMIN', 'SUPER_ADMIN')
                ON CONFLICT DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Removes only what this migration added; every other definition and grant is untouched.
            migrationBuilder.Sql(
                """
                DELETE FROM public."RolePermissionGrants" WHERE "PermissionCode" = 'staff.view';

                DELETE FROM public."PermissionDefinitions" WHERE "Code" = 'staff.view';
                """);
        }
    }
}
