using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.Audit.Migrations
{
    /// <inheritdoc />
    public partial class HardenSchemaConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "ck_audit_exports_event_count_non_negative",
                schema: "audit",
                table: "audit_exports",
                sql: "event_count >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_audit_exports_status_valid",
                schema: "audit",
                table: "audit_exports",
                sql: "status IN ('Pending', 'Completed', 'Failed')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_audit_events_action_not_blank",
                schema: "audit",
                table: "audit_events",
                sql: "btrim(action) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_audit_alerts_severity_valid",
                schema: "audit",
                table: "audit_alerts",
                sql: "severity IN ('Low', 'Medium', 'High')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_audit_alerts_status_valid",
                schema: "audit",
                table: "audit_alerts",
                sql: "status IN ('Open', 'Acknowledged', 'Resolved')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_audit_alerts_title_not_blank",
                schema: "audit",
                table: "audit_alerts",
                sql: "btrim(title) <> ''");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_audit_exports_event_count_non_negative",
                schema: "audit",
                table: "audit_exports");

            migrationBuilder.DropCheckConstraint(
                name: "ck_audit_exports_status_valid",
                schema: "audit",
                table: "audit_exports");

            migrationBuilder.DropCheckConstraint(
                name: "ck_audit_events_action_not_blank",
                schema: "audit",
                table: "audit_events");

            migrationBuilder.DropCheckConstraint(
                name: "ck_audit_alerts_severity_valid",
                schema: "audit",
                table: "audit_alerts");

            migrationBuilder.DropCheckConstraint(
                name: "ck_audit_alerts_status_valid",
                schema: "audit",
                table: "audit_alerts");

            migrationBuilder.DropCheckConstraint(
                name: "ck_audit_alerts_title_not_blank",
                schema: "audit",
                table: "audit_alerts");
        }
    }
}
