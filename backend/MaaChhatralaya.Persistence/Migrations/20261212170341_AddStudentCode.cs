using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "StudentCode",
                table: "Students",
                type: "character varying(44)",
                maxLength: 44,
                nullable: true);

            migrationBuilder.Sql(
                """
                DO $$
                DECLARE
                    tenant_record record;
                    series_record record;
                BEGIN
                    FOR tenant_record IN
                        SELECT "TenantId", COUNT(*) AS student_count
                        FROM "Students"
                        GROUP BY "TenantId"
                        ORDER BY "TenantId"
                    LOOP
                        SELECT "NumberSeriesId", "Prefix", "LastNumber"
                        INTO series_record
                        FROM number_series
                        WHERE "TenantId" = tenant_record."TenantId"
                          AND "IdentifierType" = 1
                        FOR UPDATE;

                        IF NOT FOUND THEN
                            RAISE EXCEPTION 'Student number series missing for tenant %', tenant_record."TenantId";
                        END IF;

                        IF series_record."LastNumber"::numeric + tenant_record.student_count > 9223372036854775807 THEN
                            RAISE EXCEPTION 'Student number series exhausted for tenant %', tenant_record."TenantId";
                        END IF;

                        WITH numbered AS (
                            SELECT "StudentId",
                                   series_record."LastNumber" + ROW_NUMBER() OVER (ORDER BY "StudentId") AS number
                            FROM "Students"
                            WHERE "TenantId" = tenant_record."TenantId"
                        )
                        UPDATE "Students" AS student
                        SET "StudentCode" = series_record."Prefix" || '-STU-' ||
                            LPAD(numbered.number::text, GREATEST(6, LENGTH(numbered.number::text)), '0')
                        FROM numbered
                        WHERE student."StudentId" = numbered."StudentId"
                          AND student."TenantId" = tenant_record."TenantId";

                        UPDATE number_series
                        SET "LastNumber" = series_record."LastNumber" + tenant_record.student_count
                        WHERE "NumberSeriesId" = series_record."NumberSeriesId";
                    END LOOP;

                    IF EXISTS (SELECT 1 FROM "Students" WHERE "StudentCode" IS NULL)
                       OR EXISTS (
                           SELECT 1 FROM "Students"
                           GROUP BY "TenantId", "StudentCode"
                           HAVING COUNT(*) > 1
                       ) THEN
                        RAISE EXCEPTION 'StudentCode backfill is incomplete or contains duplicates';
                    END IF;
                END $$;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "StudentCode",
                table: "Students",
                type: "character varying(44)",
                maxLength: 44,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(44)",
                oldMaxLength: 44,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Students_TenantId_StudentCode",
                table: "Students",
                columns: new[] { "TenantId", "StudentCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Students_TenantId_StudentCode",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "StudentCode",
                table: "Students");
        }
    }
}
