using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBalanceTransferFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BalanceTransfers",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    StudentId = table.Column<long>(type: "bigint", nullable: false),
                    SourceBranchId = table.Column<long>(type: "bigint", nullable: false),
                    DestinationBranchId = table.Column<long>(type: "bigint", nullable: false),
                    ApprovedByUserId = table.Column<long>(type: "bigint", nullable: false),
                    ApprovedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    SnapshotToken = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TotalAmount = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BalanceTransfers", x => x.Id);
                    table.UniqueConstraint("AK_BalanceTransfers_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_BalanceTransfers_Branches", "\"SourceBranchId\" <> \"DestinationBranchId\"");
                    table.CheckConstraint("CK_BalanceTransfers_TotalAmount", "\"TotalAmount\" > 0");
                    table.ForeignKey(
                        name: "FK_BalanceTransfers_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "StudentId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BalanceTransfers_branches_TenantId_DestinationBranchId",
                        columns: x => new { x.TenantId, x.DestinationBranchId },
                        principalTable: "branches",
                        principalColumns: new[] { "TenantId", "BranchId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BalanceTransfers_branches_TenantId_SourceBranchId",
                        columns: x => new { x.TenantId, x.SourceBranchId },
                        principalTable: "branches",
                        principalColumns: new[] { "TenantId", "BranchId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RolePermissionGrants",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RoleId = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<long>(type: "bigint", nullable: true),
                    PermissionCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolePermissionGrants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RolePermissionGrants_system_roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "system_roles",
                        principalColumn: "RoleId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RolePermissionGrants_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "TenantId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BalanceTransferLines",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    BalanceTransferId = table.Column<long>(type: "bigint", nullable: false),
                    StudentFeeAssignmentId = table.Column<long>(type: "bigint", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BalanceTransferLines", x => x.Id);
                    table.CheckConstraint("CK_BalanceTransferLines_Amount", "\"Amount\" > 0");
                    table.ForeignKey(
                        name: "FK_BalanceTransferLines_BalanceTransfers_TenantId_BalanceTrans~",
                        columns: x => new { x.TenantId, x.BalanceTransferId },
                        principalTable: "BalanceTransfers",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BalanceTransferLines_StudentFeeAssignments_TenantId_Student~",
                        columns: x => new { x.TenantId, x.StudentFeeAssignmentId },
                        principalTable: "StudentFeeAssignments",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BalanceTransferLines_TenantId_BalanceTransferId_StudentFeeA~",
                table: "BalanceTransferLines",
                columns: new[] { "TenantId", "BalanceTransferId", "StudentFeeAssignmentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BalanceTransferLines_TenantId_StudentFeeAssignmentId",
                table: "BalanceTransferLines",
                columns: new[] { "TenantId", "StudentFeeAssignmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_BalanceTransfers_StudentId",
                table: "BalanceTransfers",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_BalanceTransfers_TenantId_DestinationBranchId",
                table: "BalanceTransfers",
                columns: new[] { "TenantId", "DestinationBranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_BalanceTransfers_TenantId_IdempotencyKey",
                table: "BalanceTransfers",
                columns: new[] { "TenantId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BalanceTransfers_TenantId_SourceBranchId",
                table: "BalanceTransfers",
                columns: new[] { "TenantId", "SourceBranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_BalanceTransfers_TenantId_StudentId_Id",
                table: "BalanceTransfers",
                columns: new[] { "TenantId", "StudentId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_RolePermissionGrants_RoleId_PermissionCode",
                table: "RolePermissionGrants",
                columns: new[] { "RoleId", "PermissionCode" },
                unique: true,
                filter: "\"TenantId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RolePermissionGrants_TenantId_RoleId_PermissionCode",
                table: "RolePermissionGrants",
                columns: new[] { "TenantId", "RoleId", "PermissionCode" },
                unique: true,
                filter: "\"TenantId\" IS NOT NULL");

            migrationBuilder.Sql(
                """
                INSERT INTO public."RolePermissionGrants" ("RoleId", "TenantId", "PermissionCode")
                SELECT "RoleId", NULL, 'finance.balance-transfer'
                FROM public.system_roles
                WHERE "TenantId" IS NULL AND "IsSystemRole" = TRUE
                  AND "RoleCode" IN ('ADMIN', 'SUPER_ADMIN');

                GRANT SELECT ON TABLE public."RolePermissionGrants" TO maa_chhatralaya_app;
                GRANT SELECT, INSERT ON TABLE public."BalanceTransfers", public."BalanceTransferLines" TO maa_chhatralaya_app;
                GRANT USAGE ON SEQUENCE public."BalanceTransfers_Id_seq", public."BalanceTransferLines_Id_seq" TO maa_chhatralaya_app;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BalanceTransferLines");

            migrationBuilder.DropTable(
                name: "RolePermissionGrants");

            migrationBuilder.DropTable(
                name: "BalanceTransfers");
        }
    }
}
