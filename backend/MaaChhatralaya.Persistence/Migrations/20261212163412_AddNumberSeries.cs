using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNumberSeries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "number_series",
                columns: table => new
                {
                    NumberSeriesId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    IdentifierType = table.Column<int>(type: "integer", nullable: false),
                    Prefix = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    LastNumber = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_number_series", x => x.NumberSeriesId);
                    table.CheckConstraint("CK_number_series_identifier_type", "\"IdentifierType\" BETWEEN 1 AND 6");
                    table.CheckConstraint("CK_number_series_last_number", "\"LastNumber\" >= 0");
                    table.CheckConstraint("CK_number_series_prefix", "\"Prefix\" ~ '^[A-Z0-9]+(-[A-Z0-9]+)*$'");
                    table.ForeignKey(
                        name: "FK_number_series_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "TenantId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_number_series_TenantId_IdentifierType",
                table: "number_series",
                columns: new[] { "TenantId", "IdentifierType" },
                unique: true);

            migrationBuilder.Sql(
                """
                GRANT SELECT, INSERT, UPDATE ON TABLE public.number_series TO maa_chhatralaya_app;
                GRANT USAGE ON SEQUENCE public."number_series_NumberSeriesId_seq" TO maa_chhatralaya_app;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "number_series");
        }
    }
}
