using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAttendanceCorrections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "Attendances",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Attendances_TenantId_AttendanceId",
                table: "Attendances",
                columns: new[] { "TenantId", "AttendanceId" });

            migrationBuilder.CreateTable(
                name: "AttendanceCorrections",
                columns: table => new
                {
                    AttendanceCorrectionId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    AttendanceId = table.Column<long>(type: "bigint", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    OldIsPresent = table.Column<bool>(type: "boolean", nullable: false),
                    NewIsPresent = table.Column<bool>(type: "boolean", nullable: false),
                    OldRemarks = table.Column<string>(type: "text", nullable: false),
                    NewRemarks = table.Column<string>(type: "text", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CorrectedByUserId = table.Column<long>(type: "bigint", nullable: false),
                    CorrectedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    HostelIdAtCorrection = table.Column<long>(type: "bigint", nullable: true),
                    TimeZoneAtCorrection = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceCorrections", x => x.AttendanceCorrectionId);
                    table.ForeignKey(
                        name: "FK_AttendanceCorrections_Attendances_TenantId_AttendanceId",
                        columns: x => new { x.TenantId, x.AttendanceId },
                        principalTable: "Attendances",
                        principalColumns: new[] { "TenantId", "AttendanceId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrections_TenantId_AttendanceId_Version",
                table: "AttendanceCorrections",
                columns: new[] { "TenantId", "AttendanceId", "Version" },
                unique: true);

            // Permissions go only to the system ADMIN and SUPER_ADMIN roles. The triggers make the
            // history append-only for every account, including the table owner.
            migrationBuilder.Sql(
                """
                INSERT INTO public."PermissionDefinitions" ("Code", "Description", "CreatedAt")
                VALUES
                    ('attendance.correct', 'Correct attendance records', now()),
                    ('attendance.correction.view', 'View attendance correction history', now())
                ON CONFLICT DO NOTHING;

                INSERT INTO public."RolePermissionGrants" ("RoleId", "TenantId", "PermissionCode")
                SELECT role."RoleId", NULL, permission.code
                FROM public.system_roles AS role
                CROSS JOIN (VALUES ('attendance.correct'), ('attendance.correction.view')) AS permission(code)
                WHERE role."TenantId" IS NULL AND role."IsSystemRole" = TRUE
                  AND role."RoleCode" IN ('ADMIN', 'SUPER_ADMIN')
                ON CONFLICT DO NOTHING;

                CREATE FUNCTION public.reject_attendance_correction_change() RETURNS trigger
                LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'Attendance correction history is append-only.';
                END;
                $$;

                CREATE TRIGGER "TR_AttendanceCorrections_AppendOnly"
                    BEFORE UPDATE OR DELETE ON public."AttendanceCorrections"
                    FOR EACH ROW EXECUTE FUNCTION public.reject_attendance_correction_change();

                GRANT SELECT, INSERT ON TABLE public."AttendanceCorrections" TO maa_chhatralaya_app;
                GRANT USAGE ON SEQUENCE public."AttendanceCorrections_AttendanceCorrectionId_seq"
                    TO maa_chhatralaya_app;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuses to discard history. The lock stops a correction slipping in after the check.
            migrationBuilder.Sql(
                """
                LOCK TABLE public."AttendanceCorrections" IN ACCESS EXCLUSIVE MODE;

                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM public."AttendanceCorrections") THEN
                        RAISE EXCEPTION 'Attendance corrections exist; rolling back would destroy history.';
                    END IF;
                END;
                $$;

                DELETE FROM public."RolePermissionGrants"
                WHERE "PermissionCode" IN ('attendance.correct', 'attendance.correction.view');

                DELETE FROM public."PermissionDefinitions"
                WHERE "Code" IN ('attendance.correct', 'attendance.correction.view');
                """);

            migrationBuilder.DropTable(
                name: "AttendanceCorrections");

            migrationBuilder.Sql("DROP FUNCTION public.reject_attendance_correction_change();");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Attendances_TenantId_AttendanceId",
                table: "Attendances");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Attendances");
        }
    }
}
