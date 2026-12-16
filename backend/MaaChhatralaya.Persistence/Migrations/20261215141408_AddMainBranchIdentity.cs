using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMainBranchIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsMainBranch",
                table: "branches",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "CK_branches_MainBranchRequiresHostel",
                table: "branches",
                sql: "\"IsMainBranch\" = FALSE OR \"HostelId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_branches_TenantId_HostelId_MainBranch",
                table: "branches",
                columns: new[] { "TenantId", "HostelId" },
                unique: true,
                filter: "\"IsMainBranch\" = TRUE");

            migrationBuilder.Sql(
                """
                CREATE FUNCTION public.prevent_main_branch_identity_change()
                RETURNS trigger
                LANGUAGE plpgsql
                SET search_path = pg_catalog
                AS $main_branch_identity$
                BEGIN
                    IF OLD."IsMainBranch" AND (
                        NEW."IsMainBranch" IS DISTINCT FROM OLD."IsMainBranch"
                        OR NEW."HostelId" IS DISTINCT FROM OLD."HostelId"
                    ) THEN
                        RAISE EXCEPTION 'Main Branch designation and HostelId are permanent.'
                            USING ERRCODE = 'check_violation';
                    END IF;
                    RETURN NEW;
                END;
                $main_branch_identity$;

                CREATE TRIGGER TR_branches_MainBranchIdentity
                    BEFORE UPDATE OF "IsMainBranch", "HostelId"
                    ON public.branches
                    FOR EACH ROW
                    EXECUTE FUNCTION public.prevent_main_branch_identity_change();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DROP TRIGGER IF EXISTS TR_branches_MainBranchIdentity ON public.branches;
                DROP FUNCTION IF EXISTS public.prevent_main_branch_identity_change();
                """);

            migrationBuilder.DropIndex(
                name: "UX_branches_TenantId_HostelId_MainBranch",
                table: "branches");

            migrationBuilder.DropCheckConstraint(
                name: "CK_branches_MainBranchRequiresHostel",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "IsMainBranch",
                table: "branches");
        }
    }
}
