using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAttendanceViewPermission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Additive only: one definition and one global grant for each built-in role that reads
            // attendance today (ADMIN, SUPER_ADMIN, WARDEN), so no existing access changes. ACCOUNTANT,
            // STUDENT and every other role gain nothing. Rerunning is harmless.
            migrationBuilder.Sql(
                """
                INSERT INTO public."PermissionDefinitions" ("Code", "Description", "CreatedAt")
                VALUES ('attendance.view', 'View student attendance records and analytics', now())
                ON CONFLICT DO NOTHING;

                INSERT INTO public."RolePermissionGrants" ("RoleId", "TenantId", "PermissionCode")
                SELECT role."RoleId", NULL, 'attendance.view'
                FROM public.system_roles AS role
                WHERE role."TenantId" IS NULL AND role."IsSystemRole" = TRUE
                  AND role."RoleCode" IN ('ADMIN', 'SUPER_ADMIN', 'WARDEN')
                ON CONFLICT DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Removes only what concerns this permission; every other definition and grant is untouched.
            migrationBuilder.Sql(
                """
                DELETE FROM public."RolePermissionGrants" WHERE "PermissionCode" = 'attendance.view';

                DELETE FROM public."PermissionDefinitions" WHERE "Code" = 'attendance.view';
                """);
        }
    }
}
