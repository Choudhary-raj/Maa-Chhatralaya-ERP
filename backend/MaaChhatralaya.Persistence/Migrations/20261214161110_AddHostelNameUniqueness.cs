using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHostelNameUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NormalizedHostelName",
                table: "Hostels",
                type: "text",
                nullable: true,
                computedColumnSql: "lower(regexp_replace(regexp_replace(\"HostelName\", '^[\\u0009-\\u000D\\u0020\\u0085\\u00A0\\u1680\\u2000-\\u200A\\u2028\\u2029\\u202F\\u205F\\u3000]+|[\\u0009-\\u000D\\u0020\\u0085\\u00A0\\u1680\\u2000-\\u200A\\u2028\\u2029\\u202F\\u205F\\u3000]+$', '', 'g'), '[\\u0009-\\u000D\\u0020\\u0085\\u00A0\\u1680\\u2000-\\u200A\\u2028\\u2029\\u202F\\u205F\\u3000]+', ' ', 'g'))",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "UX_Hostels_TenantId_NormalizedHostelName",
                table: "Hostels",
                columns: new[] { "TenantId", "NormalizedHostelName" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Hostels_TenantId_NormalizedHostelName",
                table: "Hostels");

            migrationBuilder.DropColumn(
                name: "NormalizedHostelName",
                table: "Hostels");
        }
    }
}
