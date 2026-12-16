using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHostelBranchFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "HostelId",
                table: "branches",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Hostels_TenantId_HostelId",
                table: "Hostels",
                columns: new[] { "TenantId", "HostelId" });

            migrationBuilder.CreateIndex(
                name: "IX_branches_TenantId_HostelId",
                table: "branches",
                columns: new[] { "TenantId", "HostelId" });

            migrationBuilder.AddForeignKey(
                name: "FK_branches_Hostels_TenantId_HostelId",
                table: "branches",
                columns: new[] { "TenantId", "HostelId" },
                principalTable: "Hostels",
                principalColumns: new[] { "TenantId", "HostelId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_branches_Hostels_TenantId_HostelId",
                table: "branches");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Hostels_TenantId_HostelId",
                table: "Hostels");

            migrationBuilder.DropIndex(
                name: "IX_branches_TenantId_HostelId",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "HostelId",
                table: "branches");
        }
    }
}
