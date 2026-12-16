using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHostelCodeUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "UX_Hostels_TenantId_HostelCode",
                table: "Hostels",
                columns: new[] { "TenantId", "HostelCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Hostels_TenantId_HostelCode",
                table: "Hostels");
        }
    }
}
