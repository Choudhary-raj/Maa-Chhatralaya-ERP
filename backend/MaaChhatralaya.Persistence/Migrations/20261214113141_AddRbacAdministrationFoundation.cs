using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRbacAdministrationFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PermissionDefinitions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CreatedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PermissionDefinitions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_system_roles_TenantId_RoleCode",
                table: "system_roles",
                columns: new[] { "TenantId", "RoleCode" },
                unique: true,
                filter: "\"TenantId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PermissionDefinitions_Code",
                table: "PermissionDefinitions",
                column: "Code",
                unique: true);

            migrationBuilder.Sql(
                """
                INSERT INTO public."PermissionDefinitions" ("Code", "Description", "CreatedAt")
                VALUES
                    ('finance.balance-transfer', 'Transfer outstanding balances', now()),
                    ('finance.reporting.read', 'Read financial reports', now()),
                    ('rbac.roles.manage', 'Manage tenant roles and permissions', now());

                INSERT INTO public."RolePermissionGrants" ("RoleId", "TenantId", "PermissionCode")
                SELECT "RoleId", NULL, 'rbac.roles.manage'
                FROM public.system_roles
                WHERE "TenantId" IS NULL AND "IsSystemRole" = TRUE
                  AND "RoleCode" IN ('ADMIN', 'SUPER_ADMIN')
                ON CONFLICT DO NOTHING;

                GRANT SELECT, INSERT ON TABLE public."PermissionDefinitions" TO maa_chhatralaya_app;
                GRANT USAGE ON SEQUENCE public."PermissionDefinitions_Id_seq" TO maa_chhatralaya_app;
                GRANT SELECT, INSERT ON TABLE public.system_roles TO maa_chhatralaya_app;
                GRANT UPDATE ("RoleName") ON TABLE public.system_roles TO maa_chhatralaya_app;
                GRANT USAGE ON SEQUENCE public."system_roles_RoleId_seq" TO maa_chhatralaya_app;
                GRANT INSERT, DELETE ON TABLE public."RolePermissionGrants" TO maa_chhatralaya_app;
                GRANT USAGE ON SEQUENCE public."RolePermissionGrants_Id_seq" TO maa_chhatralaya_app;

                ALTER TABLE public.system_roles ENABLE ROW LEVEL SECURITY;
                CREATE POLICY rbac_roles_read ON public.system_roles FOR SELECT USING (true);
                CREATE POLICY rbac_roles_insert ON public.system_roles FOR INSERT TO maa_chhatralaya_app
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::bigint
                        AND NOT "IsSystemRole");
                CREATE POLICY rbac_roles_update ON public.system_roles FOR UPDATE TO maa_chhatralaya_app
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::bigint
                        AND NOT "IsSystemRole")
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::bigint
                        AND NOT "IsSystemRole");

                ALTER TABLE public."RolePermissionGrants" ENABLE ROW LEVEL SECURITY;
                CREATE POLICY rbac_grants_read ON public."RolePermissionGrants" FOR SELECT USING (true);
                CREATE POLICY rbac_grants_insert ON public."RolePermissionGrants" FOR INSERT TO maa_chhatralaya_app
                    WITH CHECK ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::bigint
                        AND EXISTS (
                            SELECT 1 FROM public.system_roles AS role
                            WHERE role."RoleId" = "RolePermissionGrants"."RoleId"
                              AND ((role."TenantId" = "RolePermissionGrants"."TenantId" AND NOT role."IsSystemRole")
                                OR (role."TenantId" IS NULL AND role."IsSystemRole"
                                    AND role."RoleCode" = 'SUPER_ADMIN'))));
                CREATE POLICY rbac_grants_delete ON public."RolePermissionGrants" FOR DELETE TO maa_chhatralaya_app
                    USING ("TenantId" = NULLIF(current_setting('app.tenant_id', true), '')::bigint
                        AND EXISTS (
                            SELECT 1 FROM public.system_roles AS role
                            WHERE role."RoleId" = "RolePermissionGrants"."RoleId"
                              AND role."TenantId" = "RolePermissionGrants"."TenantId"
                              AND NOT role."IsSystemRole"));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException(
                "RBAC administration data and grants require a separately controlled rollback.");
        }
    }
}
