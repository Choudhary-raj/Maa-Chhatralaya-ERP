using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWingFloorStructure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "FloorId",
                table: "Rooms",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Wings",
                columns: table => new
                {
                    WingId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    BranchId = table.Column<long>(type: "bigint", nullable: false),
                    WingName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    WingCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    NormalizedWingName = table.Column<string>(type: "text", nullable: true, computedColumnSql: "lower(regexp_replace(regexp_replace(\"WingName\", '^[\\u0009-\\u000D\\u0020\\u0085\\u00A0\\u1680\\u2000-\\u200A\\u2028\\u2029\\u202F\\u205F\\u3000]+|[\\u0009-\\u000D\\u0020\\u0085\\u00A0\\u1680\\u2000-\\u200A\\u2028\\u2029\\u202F\\u205F\\u3000]+$', '', 'g'), '[\\u0009-\\u000D\\u0020\\u0085\\u00A0\\u1680\\u2000-\\u200A\\u2028\\u2029\\u202F\\u205F\\u3000]+', ' ', 'g'))", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Wings", x => x.WingId);
                    table.UniqueConstraint("AK_Wings_TenantId_BranchId_WingId", x => new { x.TenantId, x.BranchId, x.WingId });
                    table.ForeignKey(
                        name: "FK_Wings_branches_TenantId_BranchId",
                        columns: x => new { x.TenantId, x.BranchId },
                        principalTable: "branches",
                        principalColumns: new[] { "TenantId", "BranchId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Floors",
                columns: table => new
                {
                    FloorId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    BranchId = table.Column<long>(type: "bigint", nullable: false),
                    WingId = table.Column<long>(type: "bigint", nullable: true),
                    FloorNumber = table.Column<int>(type: "integer", nullable: false),
                    FloorName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Floors", x => x.FloorId);
                    table.UniqueConstraint("AK_Floors_TenantId_BranchId_FloorId", x => new { x.TenantId, x.BranchId, x.FloorId });
                    table.ForeignKey(
                        name: "FK_Floors_Wings_TenantId_BranchId_WingId",
                        columns: x => new { x.TenantId, x.BranchId, x.WingId },
                        principalTable: "Wings",
                        principalColumns: new[] { "TenantId", "BranchId", "WingId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Floors_branches_TenantId_BranchId",
                        columns: x => new { x.TenantId, x.BranchId },
                        principalTable: "branches",
                        principalColumns: new[] { "TenantId", "BranchId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Rooms_TenantId_BranchId_FloorId",
                table: "Rooms",
                columns: new[] { "TenantId", "BranchId", "FloorId" });

            migrationBuilder.CreateIndex(
                name: "IX_Rooms_TenantId_FloorId",
                table: "Rooms",
                columns: new[] { "TenantId", "FloorId" });

            migrationBuilder.CreateIndex(
                name: "UX_Floors_TenantId_BranchId_FloorNumber_NoWing",
                table: "Floors",
                columns: new[] { "TenantId", "BranchId", "FloorNumber" },
                unique: true,
                filter: "\"WingId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Floors_TenantId_BranchId_WingId_FloorNumber",
                table: "Floors",
                columns: new[] { "TenantId", "BranchId", "WingId", "FloorNumber" },
                unique: true,
                filter: "\"WingId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Wings_TenantId_BranchId_NormalizedWingName",
                table: "Wings",
                columns: new[] { "TenantId", "BranchId", "NormalizedWingName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Wings_TenantId_BranchId_WingCode",
                table: "Wings",
                columns: new[] { "TenantId", "BranchId", "WingCode" },
                unique: true,
                filter: "\"WingCode\" IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Rooms_Floors_TenantId_BranchId_FloorId",
                table: "Rooms",
                columns: new[] { "TenantId", "BranchId", "FloorId" },
                principalTable: "Floors",
                principalColumns: new[] { "TenantId", "BranchId", "FloorId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql(
                """
                GRANT SELECT, INSERT, UPDATE ON TABLE public."Wings", public."Floors" TO maa_chhatralaya_app;
                GRANT USAGE ON SEQUENCE public."Wings_WingId_seq", public."Floors_FloorId_seq" TO maa_chhatralaya_app;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Rooms_Floors_TenantId_BranchId_FloorId",
                table: "Rooms");

            migrationBuilder.DropTable(
                name: "Floors");

            migrationBuilder.DropTable(
                name: "Wings");

            migrationBuilder.DropIndex(
                name: "IX_Rooms_TenantId_BranchId_FloorId",
                table: "Rooms");

            migrationBuilder.DropIndex(
                name: "IX_Rooms_TenantId_FloorId",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "FloorId",
                table: "Rooms");
        }
    }
}
