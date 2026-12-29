using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.IdentityConsent.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffRefreshTokenFacilitySnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "facility_name_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "facility_type_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(
                """
                UPDATE identity.staff_refresh_tokens AS token
                SET facility_name_snapshot = COALESCE(facility.name, ''),
                    facility_type_snapshot = COALESCE(facility.type, '')
                FROM core.facilities AS facility
                WHERE facility.facility_id = token.facility_id_snapshot;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "facility_name_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens");

            migrationBuilder.DropColumn(
                name: "facility_type_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens");
        }
    }
}
