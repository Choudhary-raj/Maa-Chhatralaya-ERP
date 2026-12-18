using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAttendanceBranchIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "BranchId",
                table: "Attendances",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_TenantId_BranchId",
                table: "Attendances",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.AddForeignKey(
                name: "FK_Attendances_branches_TenantId_BranchId",
                table: "Attendances",
                columns: new[] { "TenantId", "BranchId" },
                principalTable: "branches",
                principalColumns: new[] { "TenantId", "BranchId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Attendances_branches_TenantId_BranchId",
                table: "Attendances");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_TenantId_BranchId",
                table: "Attendances");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "Attendances");
        }
    }
}
