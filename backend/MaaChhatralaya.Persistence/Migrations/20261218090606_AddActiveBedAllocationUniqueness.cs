using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddActiveBedAllocationUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "UX_BedAllocations_Bed_Active",
                table: "BedAllocations",
                column: "BedId",
                unique: true,
                filter: "\"IsActive\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "UX_BedAllocations_Student_Active",
                table: "BedAllocations",
                column: "StudentId",
                unique: true,
                filter: "\"IsActive\" = TRUE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_BedAllocations_Bed_Active",
                table: "BedAllocations");

            migrationBuilder.DropIndex(
                name: "UX_BedAllocations_Student_Active",
                table: "BedAllocations");
        }
    }
}
