using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.Audit.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditAlertsAndExports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "audit_alerts",
                schema: "audit",
                columns: table => new
                {
                    alert_id = table.Column<Guid>(type: "uuid", nullable: false),
                    severity = table.Column<string>(type: "text", nullable: false),
                    title = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    related_event_id = table.Column<Guid>(type: "uuid", nullable: true),
                    patient_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    assigned_to = table.Column<string>(type: "text", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    resolved_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    resolution_note = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_alerts", x => x.alert_id);
                    table.ForeignKey(
                        name: "fk_audit_alerts_audit_events_related_event_id",
                        column: x => x.related_event_id,
                        principalSchema: "audit",
                        principalTable: "audit_events",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "audit_exports",
                schema: "audit",
                columns: table => new
                {
                    export_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    download_url = table.Column<string>(type: "text", nullable: true),
                    event_count = table.Column<int>(type: "integer", nullable: false),
                    requested_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_exports", x => x.export_id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_audit_alerts_created_at_utc",
                schema: "audit",
                table: "audit_alerts",
                column: "created_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_audit_alerts_related_event_id",
                schema: "audit",
                table: "audit_alerts",
                column: "related_event_id");

            migrationBuilder.CreateIndex(
                name: "ix_audit_alerts_status_created_at_utc",
                schema: "audit",
                table: "audit_alerts",
                columns: new[] { "status", "created_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_exports_requested_at_utc",
                schema: "audit",
                table: "audit_exports",
                column: "requested_at_utc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit_alerts",
                schema: "audit");

            migrationBuilder.DropTable(
                name: "audit_exports",
                schema: "audit");
        }
    }
}
