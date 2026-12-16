using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAssignmentOwnershipFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_StudentFeeAssignments_TenantId_Id",
                table: "StudentFeeAssignments",
                columns: new[] { "TenantId", "Id" });

            migrationBuilder.CreateTable(
                name: "AssignmentOwnerships",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    StudentFeeAssignmentId = table.Column<long>(type: "bigint", nullable: false),
                    BranchId = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssignmentOwnerships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssignmentOwnerships_StudentFeeAssignments_TenantId_Student~",
                        columns: x => new { x.TenantId, x.StudentFeeAssignmentId },
                        principalTable: "StudentFeeAssignments",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AssignmentOwnerships_branches_TenantId_BranchId",
                        columns: x => new { x.TenantId, x.BranchId },
                        principalTable: "branches",
                        principalColumns: new[] { "TenantId", "BranchId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentOwnerships_TenantId_BranchId",
                table: "AssignmentOwnerships",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentOwnerships_TenantId_StudentFeeAssignmentId",
                table: "AssignmentOwnerships",
                columns: new[] { "TenantId", "StudentFeeAssignmentId" },
                unique: true);

            migrationBuilder.Sql(
                """
                GRANT SELECT, INSERT ON TABLE public."AssignmentOwnerships" TO maa_chhatralaya_app;
                GRANT USAGE ON SEQUENCE public."AssignmentOwnerships_Id_seq" TO maa_chhatralaya_app;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssignmentOwnerships");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_StudentFeeAssignments_TenantId_Id",
                table: "StudentFeeAssignments");
        }
    }
}
