using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantPrimaryAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "PrimaryAdminUserId",
                table: "tenants",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_users_TenantId_UserId",
                table: "users",
                columns: new[] { "TenantId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_tenants_TenantId_PrimaryAdminUserId",
                table: "tenants",
                columns: new[] { "TenantId", "PrimaryAdminUserId" });

            migrationBuilder.AddForeignKey(
                name: "FK_tenants_users_TenantId_PrimaryAdminUserId",
                table: "tenants",
                columns: new[] { "TenantId", "PrimaryAdminUserId" },
                principalTable: "users",
                principalColumns: new[] { "TenantId", "UserId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuses to forget a designation. The lock stops one being made after the check.
            migrationBuilder.Sql(
                """
                LOCK TABLE public.tenants IN ACCESS EXCLUSIVE MODE;

                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM public.tenants WHERE "PrimaryAdminUserId" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Primary ADMIN designations exist; rolling back would discard them.';
                    END IF;
                END;
                $$;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_tenants_users_TenantId_PrimaryAdminUserId",
                table: "tenants");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_users_TenantId_UserId",
                table: "users");

            migrationBuilder.DropIndex(
                name: "IX_tenants_TenantId_PrimaryAdminUserId",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "PrimaryAdminUserId",
                table: "tenants");
        }
    }
}
