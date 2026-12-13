using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffBranchAssignment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "BranchId",
                table: "staff",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_branches_TenantId_BranchId",
                table: "branches",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_staff_TenantId_BranchId",
                table: "staff",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.AddForeignKey(
                name: "FK_staff_branches_TenantId_BranchId",
                table: "staff",
                columns: new[] { "TenantId", "BranchId" },
                principalTable: "branches",
                principalColumns: new[] { "TenantId", "BranchId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_staff_branches_TenantId_BranchId",
                table: "staff");

            migrationBuilder.DropIndex(
                name: "IX_staff_TenantId_BranchId",
                table: "staff");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_branches_TenantId_BranchId",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "staff");
        }
    }
}
