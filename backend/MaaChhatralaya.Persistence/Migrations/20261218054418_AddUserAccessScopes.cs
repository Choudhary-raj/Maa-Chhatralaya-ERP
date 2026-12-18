using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUserAccessScopes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserAccessScopes",
                columns: table => new
                {
                    UserAccessScopeId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    RoleId = table.Column<long>(type: "bigint", nullable: false),
                    HostelId = table.Column<long>(type: "bigint", nullable: true),
                    BranchId = table.Column<long>(type: "bigint", nullable: true),
                    GrantedByUserId = table.Column<long>(type: "bigint", nullable: false),
                    GrantedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RevokedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    RevokedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserAccessScopes", x => x.UserAccessScopeId);
                    table.CheckConstraint("CK_UserAccessScopes_ExactlyOneTarget", "num_nonnulls(\"HostelId\", \"BranchId\") = 1");
                    table.CheckConstraint("CK_UserAccessScopes_Revocation", "(\"RevokedAtUtc\" IS NULL AND \"RevokedByUserId\" IS NULL) OR (\"RevokedAtUtc\" IS NOT NULL AND \"RevokedByUserId\" IS NOT NULL AND \"RevokedAtUtc\" >= \"GrantedAtUtc\")");
                    table.ForeignKey(
                        name: "FK_UserAccessScopes_Hostels_TenantId_HostelId",
                        columns: x => new { x.TenantId, x.HostelId },
                        principalTable: "Hostels",
                        principalColumns: new[] { "TenantId", "HostelId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserAccessScopes_branches_TenantId_BranchId",
                        columns: x => new { x.TenantId, x.BranchId },
                        principalTable: "branches",
                        principalColumns: new[] { "TenantId", "BranchId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserAccessScopes_system_roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "system_roles",
                        principalColumn: "RoleId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserAccessScopes_users_TenantId_GrantedByUserId",
                        columns: x => new { x.TenantId, x.GrantedByUserId },
                        principalTable: "users",
                        principalColumns: new[] { "TenantId", "UserId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserAccessScopes_users_TenantId_RevokedByUserId",
                        columns: x => new { x.TenantId, x.RevokedByUserId },
                        principalTable: "users",
                        principalColumns: new[] { "TenantId", "UserId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserAccessScopes_users_TenantId_UserId",
                        columns: x => new { x.TenantId, x.UserId },
                        principalTable: "users",
                        principalColumns: new[] { "TenantId", "UserId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserAccessScopes_RoleId",
                table: "UserAccessScopes",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_UserAccessScopes_TenantId_BranchId",
                table: "UserAccessScopes",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_UserAccessScopes_TenantId_GrantedByUserId",
                table: "UserAccessScopes",
                columns: new[] { "TenantId", "GrantedByUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_UserAccessScopes_TenantId_HostelId",
                table: "UserAccessScopes",
                columns: new[] { "TenantId", "HostelId" });

            migrationBuilder.CreateIndex(
                name: "IX_UserAccessScopes_TenantId_RevokedByUserId",
                table: "UserAccessScopes",
                columns: new[] { "TenantId", "RevokedByUserId" });

            migrationBuilder.CreateIndex(
                name: "UX_UserAccessScopes_ActiveBranch",
                table: "UserAccessScopes",
                columns: new[] { "TenantId", "UserId", "RoleId", "BranchId" },
                unique: true,
                filter: "\"BranchId\" IS NOT NULL AND \"RevokedAtUtc\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_UserAccessScopes_ActiveHostel",
                table: "UserAccessScopes",
                columns: new[] { "TenantId", "UserId", "RoleId", "HostelId" },
                unique: true,
                filter: "\"HostelId\" IS NOT NULL AND \"RevokedAtUtc\" IS NULL");

            // A global role has no TenantId, so a composite key cannot check it. The first trigger admits
            // only the global WARDEN and ACCOUNTANT roles or a custom role of the row's own tenant. The
            // second keeps history: no delete, and an update may only record a revocation, once.
            // TRUNCATE is not blocked, as for AttendanceCorrections: test resets rely on it.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION public.reject_ineligible_access_scope_role() RETURNS trigger
                LANGUAGE plpgsql AS $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1
                        FROM public.system_roles AS role
                        WHERE role."RoleId" = NEW."RoleId"
                          AND ((role."TenantId" IS NULL AND role."IsSystemRole"
                                AND role."RoleCode" IN ('WARDEN', 'ACCOUNTANT'))
                            OR (role."TenantId" = NEW."TenantId" AND NOT role."IsSystemRole"))) THEN
                        RAISE EXCEPTION 'This role cannot hold an access scope in this tenant.'
                            USING ERRCODE = 'check_violation';
                    END IF;
                    RETURN NEW;
                END;
                $$;

                CREATE TRIGGER "TR_UserAccessScopes_RoleEligibility"
                    BEFORE INSERT ON public."UserAccessScopes"
                    FOR EACH ROW EXECUTE FUNCTION public.reject_ineligible_access_scope_role();

                CREATE FUNCTION public.protect_user_access_scope_history() RETURNS trigger
                LANGUAGE plpgsql AS $$
                BEGIN
                    IF TG_OP = 'DELETE' THEN
                        RAISE EXCEPTION 'Access scope history cannot be deleted.'
                            USING ERRCODE = 'restrict_violation';
                    END IF;
                    IF OLD."RevokedAtUtc" IS NOT NULL OR NEW."RevokedAtUtc" IS NULL
                       OR (NEW."UserAccessScopeId", NEW."TenantId", NEW."UserId", NEW."RoleId", NEW."HostelId",
                           NEW."BranchId", NEW."GrantedByUserId", NEW."GrantedAtUtc")
                          IS DISTINCT FROM
                          (OLD."UserAccessScopeId", OLD."TenantId", OLD."UserId", OLD."RoleId", OLD."HostelId",
                           OLD."BranchId", OLD."GrantedByUserId", OLD."GrantedAtUtc") THEN
                        RAISE EXCEPTION 'An access scope can only be revoked, once; nothing else may change.'
                            USING ERRCODE = 'restrict_violation';
                    END IF;
                    RETURN NEW;
                END;
                $$;

                CREATE TRIGGER "TR_UserAccessScopes_ProtectHistory"
                    BEFORE UPDATE OR DELETE ON public."UserAccessScopes"
                    FOR EACH ROW EXECUTE FUNCTION public.protect_user_access_scope_history();

                GRANT SELECT, INSERT ON TABLE public."UserAccessScopes" TO maa_chhatralaya_app;
                GRANT UPDATE ("RevokedByUserId", "RevokedAtUtc") ON TABLE public."UserAccessScopes"
                    TO maa_chhatralaya_app;
                GRANT USAGE ON SEQUENCE public."UserAccessScopes_UserAccessScopeId_seq" TO maa_chhatralaya_app;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuses to discard delegation history. The lock stops a scope slipping in after the check.
            migrationBuilder.Sql(
                """
                LOCK TABLE public."UserAccessScopes" IN ACCESS EXCLUSIVE MODE;

                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM public."UserAccessScopes") THEN
                        RAISE EXCEPTION 'Access scopes exist; rolling back would destroy delegation history.';
                    END IF;
                END;
                $$;
                """);

            migrationBuilder.DropTable(
                name: "UserAccessScopes");

            migrationBuilder.Sql(
                """
                DROP FUNCTION public.protect_user_access_scope_history();
                DROP FUNCTION public.reject_ineligible_access_scope_role();
                """);
        }
    }
}
