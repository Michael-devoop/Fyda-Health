using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.ClinicalRecords.Migrations
{
    /// <inheritdoc />
    public partial class AddClinicalNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "clinical_notifications",
                schema: "clinical",
                columns: table => new
                {
                    notification_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "text", nullable: false),
                    recipient_id = table.Column<string>(type: "text", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: true),
                    visit_id = table.Column<Guid>(type: "uuid", nullable: true),
                    message = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_clinical_notifications", x => x.notification_id);
                    table.ForeignKey(
                        name: "fk_clinical_notifications_encounters_visit_id",
                        column: x => x.visit_id,
                        principalSchema: "clinical",
                        principalTable: "encounters",
                        principalColumn: "encounter_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_clinical_notifications_patient_id_created_at",
                schema: "clinical",
                table: "clinical_notifications",
                columns: new[] { "patient_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_clinical_notifications_recipient_id_created_at",
                schema: "clinical",
                table: "clinical_notifications",
                columns: new[] { "recipient_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_clinical_notifications_visit_id",
                schema: "clinical",
                table: "clinical_notifications",
                column: "visit_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "clinical_notifications",
                schema: "clinical");
        }
    }
}
