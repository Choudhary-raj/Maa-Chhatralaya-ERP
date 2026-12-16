using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStructurePermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO public."PermissionDefinitions" ("Code", "Description", "CreatedAt")
                VALUES
                    ('structure.view', 'View branch wings, floors and room placement', now()),
                    ('structure.wing.create', 'Create branch wings', now()),
                    ('structure.wing.update', 'Update branch wings', now()),
                    ('structure.wing.deactivate', 'Deactivate branch wings', now()),
                    ('structure.wing.reactivate', 'Reactivate branch wings', now()),
                    ('structure.floor.create', 'Create branch floors', now()),
                    ('structure.floor.update', 'Update branch floors', now()),
                    ('structure.floor.deactivate', 'Deactivate branch floors', now()),
                    ('structure.floor.reactivate', 'Reactivate branch floors', now()),
                    ('structure.room.assign-floor', 'Assign rooms to floors', now())
                ON CONFLICT DO NOTHING;

                INSERT INTO public."RolePermissionGrants" ("RoleId", "TenantId", "PermissionCode")
                SELECT role."RoleId", NULL, permission.code
                FROM public.system_roles AS role
                CROSS JOIN (VALUES
                    ('structure.view'),
                    ('structure.wing.create'),
                    ('structure.wing.update'),
                    ('structure.wing.deactivate'),
                    ('structure.wing.reactivate'),
                    ('structure.floor.create'),
                    ('structure.floor.update'),
                    ('structure.floor.deactivate'),
                    ('structure.floor.reactivate'),
                    ('structure.room.assign-floor')) AS permission(code)
                WHERE role."TenantId" IS NULL AND role."IsSystemRole" = TRUE
                  AND role."RoleCode" IN ('ADMIN', 'SUPER_ADMIN')
                ON CONFLICT DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException(
                "Structure permission definitions and grants require a separately controlled rollback.");
        }
    }
}
