using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAttendanceDailyUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // One record per student per calendar date. AttendanceDate is a date label stored as
            // midnight UTC. Existing duplicates make this fail; no rows are changed or removed.
            migrationBuilder.Sql("""
                CREATE UNIQUE INDEX "UX_Attendances_TenantId_StudentId_Date"
                    ON "Attendances" ("TenantId", "StudentId", (("AttendanceDate" AT TIME ZONE 'UTC')::date));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP INDEX "UX_Attendances_TenantId_StudentId_Date";
                """);
        }
    }
}
