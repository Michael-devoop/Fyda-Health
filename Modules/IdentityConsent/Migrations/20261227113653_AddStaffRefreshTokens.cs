using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.IdentityConsent.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffRefreshTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "staff_refresh_tokens",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    staff_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_staff_refresh_tokens", x => x.id);
                    table.CheckConstraint("ck_staff_refresh_tokens_expires_after_created", "expires_at > created_at");
                    table.CheckConstraint("ck_staff_refresh_tokens_token_hash_not_blank", "btrim(token_hash) <> ''");
                });

            migrationBuilder.CreateIndex(
                name: "ix_staff_refresh_tokens_expires_at",
                schema: "identity",
                table: "staff_refresh_tokens",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "ix_staff_refresh_tokens_family_id",
                schema: "identity",
                table: "staff_refresh_tokens",
                column: "family_id");

            migrationBuilder.CreateIndex(
                name: "ix_staff_refresh_tokens_staff_user_id_created_at",
                schema: "identity",
                table: "staff_refresh_tokens",
                columns: new[] { "staff_user_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ux_staff_refresh_tokens_token_hash",
                schema: "identity",
                table: "staff_refresh_tokens",
                column: "token_hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "staff_refresh_tokens",
                schema: "identity");
        }
    }
}
