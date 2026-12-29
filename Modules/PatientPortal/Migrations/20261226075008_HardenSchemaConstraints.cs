using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.PatientPortal.Migrations
{
    /// <inheritdoc />
    public partial class HardenSchemaConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "ck_patient_preferences_language_not_blank",
                schema: "portal",
                table: "patient_preferences",
                sql: "btrim(language) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_patient_preferences_timezone_not_blank",
                schema: "portal",
                table: "patient_preferences",
                sql: "timezone IS NULL OR btrim(timezone) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_patient_devices_required_text_not_blank",
                schema: "portal",
                table: "patient_devices",
                sql: "btrim(device_token) <> '' AND btrim(platform) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_notifications_channel_valid",
                schema: "portal",
                table: "notifications",
                sql: "channel IN ('InApp', 'Email', 'Sms')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_notifications_required_text_not_blank",
                schema: "portal",
                table: "notifications",
                sql: "btrim(channel) <> '' AND btrim(title) <> '' AND btrim(body) <> ''");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_patient_preferences_language_not_blank",
                schema: "portal",
                table: "patient_preferences");

            migrationBuilder.DropCheckConstraint(
                name: "ck_patient_preferences_timezone_not_blank",
                schema: "portal",
                table: "patient_preferences");

            migrationBuilder.DropCheckConstraint(
                name: "ck_patient_devices_required_text_not_blank",
                schema: "portal",
                table: "patient_devices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_notifications_channel_valid",
                schema: "portal",
                table: "notifications");

            migrationBuilder.DropCheckConstraint(
                name: "ck_notifications_required_text_not_blank",
                schema: "portal",
                table: "notifications");
        }
    }
}
