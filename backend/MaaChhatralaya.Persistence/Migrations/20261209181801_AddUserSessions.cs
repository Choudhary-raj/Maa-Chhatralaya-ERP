using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MaaChhatralaya.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUserSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastPasswordChangeUtc",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "user_sessions",
                columns: table => new
                {
                    UserSessionId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    RefreshTokenId = table.Column<long>(type: "bigint", nullable: false),
                    DeviceName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IpAddress = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    UserAgent = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastSeenAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RevokedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_sessions", x => x.UserSessionId);
                    table.ForeignKey(
                        name: "FK_user_sessions_refresh_tokens_RefreshTokenId",
                        column: x => x.RefreshTokenId,
                        principalTable: "refresh_tokens",
                        principalColumn: "RefreshTokenId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_user_sessions_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "TenantId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_user_sessions_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_user_sessions_RefreshTokenId",
                table: "user_sessions",
                column: "RefreshTokenId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_sessions_TenantId",
                table: "user_sessions",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_user_sessions_UserId_TenantId_RevokedAtUtc",
                table: "user_sessions",
                columns: new[] { "UserId", "TenantId", "RevokedAtUtc" });

            migrationBuilder.Sql(
                "UPDATE \"users\" SET \"LastPasswordChangeUtc\" = \"CreatedAt\" WHERE \"LastPasswordChangeUtc\" IS NULL;");

            migrationBuilder.Sql(
                """
                WITH family_lifetimes AS (
                    SELECT
                        "FamilyId",
                        MIN("CreatedAtUtc") AS family_created_at
                    FROM refresh_tokens
                    GROUP BY "FamilyId"
                ),
                active_refresh_tokens AS (
                    SELECT
                        token."RefreshTokenId",
                        token."UserId",
                        token."TenantId",
                        token."CreatedAtUtc",
                        lifetime.family_created_at,
                        ROW_NUMBER() OVER (
                            PARTITION BY token."FamilyId"
                            ORDER BY token."CreatedAtUtc" DESC, token."RefreshTokenId" DESC
                        ) AS family_rank
                    FROM refresh_tokens AS token
                    INNER JOIN family_lifetimes AS lifetime
                        ON lifetime."FamilyId" = token."FamilyId"
                    WHERE token."RevokedAtUtc" IS NULL
                      AND token."ExpiresAtUtc" > CURRENT_TIMESTAMP
                )
                INSERT INTO user_sessions (
                    "UserId",
                    "TenantId",
                    "RefreshTokenId",
                    "DeviceName",
                    "IpAddress",
                    "UserAgent",
                    "CreatedAtUtc",
                    "LastSeenAtUtc",
                    "RevokedAtUtc"
                )
                SELECT
                    active."UserId",
                    active."TenantId",
                    active."RefreshTokenId",
                    'Existing session',
                    NULL,
                    NULL,
                    active."CreatedAtUtc",
                    active."CreatedAtUtc",
                    NULL
                FROM active_refresh_tokens AS active
                WHERE active.family_rank = 1
                  AND active.family_created_at + INTERVAL '30 days' > CURRENT_TIMESTAMP;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_sessions");

            migrationBuilder.DropColumn(
                name: "LastPasswordChangeUtc",
                table: "users");
        }
    }
}
