using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.IdentityConsent.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffRefreshTokenGraceAndSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "facility_id_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "replaced_by_token_id",
                schema: "identity",
                table: "staff_refresh_tokens",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "role_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(
                """
                UPDATE identity.staff_refresh_tokens AS token
                SET role_snapshot = staff.role,
                    facility_id_snapshot = staff.facility_id
                FROM identity.staff_users AS staff
                WHERE staff.id = token.staff_user_id
                  AND (
                      token.role_snapshot = ''
                      OR token.facility_id_snapshot = '00000000-0000-0000-0000-000000000000'::uuid
                  );
                """);

            migrationBuilder.CreateIndex(
                name: "ix_staff_refresh_tokens_replaced_by_token_id",
                schema: "identity",
                table: "staff_refresh_tokens",
                column: "replaced_by_token_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_staff_refresh_tokens_replaced_by_token_id",
                schema: "identity",
                table: "staff_refresh_tokens");

            migrationBuilder.DropColumn(
                name: "facility_id_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens");

            migrationBuilder.DropColumn(
                name: "replaced_by_token_id",
                schema: "identity",
                table: "staff_refresh_tokens");

            migrationBuilder.DropColumn(
                name: "role_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens");
        }
    }
}
