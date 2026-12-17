using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProvisionBuiltInAdminRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Data only. An existing built-in ADMIN and its grants are left exactly as they are.
            // A new one receives the grants that earlier migrations gave to the built-in ADMIN.
            // Global role codes have no unique index, so the lock keeps a second writer out.
            migrationBuilder.Sql(
                """
                LOCK TABLE public.system_roles IN SHARE ROW EXCLUSIVE MODE;

                DO $$
                DECLARE
                    admin_role_id bigint;
                BEGIN
                    IF EXISTS (SELECT 1 FROM public.system_roles
                               WHERE "TenantId" IS NULL AND "RoleCode" = 'ADMIN' AND "IsSystemRole") THEN
                        RETURN;
                    END IF;

                    IF EXISTS (SELECT 1 FROM public.system_roles
                               WHERE "TenantId" IS NULL AND upper("RoleCode") = 'ADMIN') THEN
                        RAISE EXCEPTION 'A global role uses the code ADMIN but is not the built-in role. Review it before migrating.';
                    END IF;

                    INSERT INTO public.system_roles
                        ("TenantId", "RoleCode", "RoleName", "Permissions", "IsSystemRole", "CreatedAt")
                    VALUES (NULL, 'ADMIN', 'Admin', '{}', TRUE, now())
                    RETURNING "RoleId" INTO admin_role_id;

                    INSERT INTO public."RolePermissionGrants" ("RoleId", "TenantId", "PermissionCode")
                    SELECT admin_role_id, NULL, permission.code
                    FROM (VALUES
                        ('finance.balance-transfer'),
                        ('finance.reporting.read'),
                        ('rbac.roles.manage'),
                        ('structure.view'),
                        ('structure.wing.create'),
                        ('structure.wing.update'),
                        ('structure.wing.deactivate'),
                        ('structure.wing.reactivate'),
                        ('structure.floor.create'),
                        ('structure.floor.update'),
                        ('structure.floor.deactivate'),
                        ('structure.floor.reactivate'),
                        ('structure.room.assign-floor')) AS permission(code);
                END;
                $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentionally keeps the role. Users may hold it, and it cannot be told apart from an
            // ADMIN role that existed before Up.
        }
    }
}
