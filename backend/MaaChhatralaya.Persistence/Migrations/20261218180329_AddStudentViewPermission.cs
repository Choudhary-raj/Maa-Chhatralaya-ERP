using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentViewPermission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Additive only: one definition and one global grant for each built-in role that reads students today
            // (ADMIN, SUPER_ADMIN, WARDEN, ACCOUNTANT), so no existing access changes. STUDENT and every other role
            // gain nothing. The permission is tenant-wide, not Hostel/Branch scoped. Rerunning is harmless.
            migrationBuilder.Sql(
                """
                INSERT INTO public."PermissionDefinitions" ("Code", "Description", "CreatedAt")
                VALUES ('student.view', 'View the tenant student list (tenant-wide; Hostel/Branch scope is not enforced)', now())
                ON CONFLICT DO NOTHING;

                INSERT INTO public."RolePermissionGrants" ("RoleId", "TenantId", "PermissionCode")
                SELECT role."RoleId", NULL, 'student.view'
                FROM public.system_roles AS role
                WHERE role."TenantId" IS NULL AND role."IsSystemRole" = TRUE
                  AND role."RoleCode" IN ('ADMIN', 'SUPER_ADMIN', 'WARDEN', 'ACCOUNTANT')
                ON CONFLICT DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Removes only what concerns this permission; every other definition and grant is untouched.
            migrationBuilder.Sql(
                """
                DELETE FROM public."RolePermissionGrants" WHERE "PermissionCode" = 'student.view';

                DELETE FROM public."PermissionDefinitions" WHERE "Code" = 'student.view';
                """);
        }
    }
}
