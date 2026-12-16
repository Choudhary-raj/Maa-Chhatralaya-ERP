using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentAllocationFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PayableStatus",
                table: "StudentFeeAssignments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(
                """ALTER TABLE public."StudentFeeAssignments" ALTER COLUMN "PayableStatus" SET DEFAULT 1;""");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StudentFeeAssignments_PayableStatus",
                table: "StudentFeeAssignments",
                sql: "\"PayableStatus\" BETWEEN 0 AND 4");

            migrationBuilder.AddColumn<int>(
                name: "AllocationVersion",
                table: "FeeTransactions",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PaymentAllocations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    FeeTransactionId = table.Column<long>(type: "bigint", nullable: false),
                    StudentFeeAssignmentId = table.Column<long>(type: "bigint", nullable: false),
                    AllocatedAmount = table.Column<decimal>(type: "numeric", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentAllocations", x => x.Id);
                    table.CheckConstraint("CK_PaymentAllocations_AllocatedAmount", "\"AllocatedAmount\" > 0");
                    table.ForeignKey(
                        name: "FK_PaymentAllocations_FeeTransactions_FeeTransactionId",
                        column: x => x.FeeTransactionId,
                        principalTable: "FeeTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentAllocations_StudentFeeAssignments_StudentFeeAssignme~",
                        column: x => x.StudentFeeAssignmentId,
                        principalTable: "StudentFeeAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocations_FeeTransactionId",
                table: "PaymentAllocations",
                column: "FeeTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocations_StudentFeeAssignmentId",
                table: "PaymentAllocations",
                column: "StudentFeeAssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocations_TenantId_FeeTransactionId_StudentFeeAssi~",
                table: "PaymentAllocations",
                columns: new[] { "TenantId", "FeeTransactionId", "StudentFeeAssignmentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocations_TenantId_StudentFeeAssignmentId",
                table: "PaymentAllocations",
                columns: new[] { "TenantId", "StudentFeeAssignmentId" });

            migrationBuilder.Sql(
                """
                GRANT SELECT, INSERT ON TABLE public."PaymentAllocations" TO maa_chhatralaya_app;
                GRANT USAGE ON SEQUENCE public."PaymentAllocations_Id_seq" TO maa_chhatralaya_app;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PaymentAllocations");

            migrationBuilder.DropColumn(
                name: "AllocationVersion",
                table: "FeeTransactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StudentFeeAssignments_PayableStatus",
                table: "StudentFeeAssignments");

            migrationBuilder.DropColumn(
                name: "PayableStatus",
                table: "StudentFeeAssignments");
        }
    }
}
