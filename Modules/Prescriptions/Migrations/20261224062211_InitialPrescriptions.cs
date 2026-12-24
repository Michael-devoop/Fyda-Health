using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.Prescriptions.Migrations
{
    /// <inheritdoc />
    public partial class InitialPrescriptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "prescriptions");

            migrationBuilder.CreateTable(
                name: "audit_outbox",
                schema: "prescriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    actor_role = table.Column<string>(type: "text", nullable: true),
                    action = table.Column<string>(type: "text", nullable: false),
                    patient_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    detail = table.Column<string>(type: "text", nullable: true),
                    ip_address = table.Column<string>(type: "text", nullable: true),
                    source = table.Column<string>(type: "text", nullable: false),
                    occurred_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    attempt_count = table.Column<int>(type: "integer", nullable: false),
                    last_attempt_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_error = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_outbox", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "prescriptions",
                schema: "prescriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    doctor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    visit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    facility_id = table.Column<Guid>(type: "uuid", nullable: true),
                    patient_name = table.Column<string>(type: "text", nullable: true),
                    doctor_name = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    issued_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    warnings_json = table.Column<string>(type: "text", nullable: true),
                    completed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    cancelled_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    cancellation_reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_prescriptions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "dispensations",
                schema: "prescriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    prescription_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pharmacist_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pharmacist_name = table.Column<string>(type: "text", nullable: true),
                    facility_id = table.Column<Guid>(type: "uuid", nullable: true),
                    batch_number = table.Column<string>(type: "text", nullable: true),
                    dispensed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    items_json = table.Column<string>(type: "text", nullable: false),
                    low_stock_warnings = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_dispensations", x => x.id);
                    table.ForeignKey(
                        name: "fk_dispensations_prescription_id",
                        column: x => x.prescription_id,
                        principalSchema: "prescriptions",
                        principalTable: "prescriptions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "prescription_items",
                schema: "prescriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    prescription_id = table.Column<Guid>(type: "uuid", nullable: false),
                    drug_id = table.Column<Guid>(type: "uuid", nullable: false),
                    drug_name = table.Column<string>(type: "text", nullable: false),
                    strength = table.Column<string>(type: "text", nullable: false),
                    form = table.Column<string>(type: "text", nullable: false),
                    atc_code = table.Column<string>(type: "text", nullable: false),
                    dose = table.Column<string>(type: "text", nullable: false),
                    frequency = table.Column<string>(type: "text", nullable: false),
                    duration_days = table.Column<int>(type: "integer", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    dispensed_quantity = table.Column<int>(type: "integer", nullable: false),
                    instructions = table.Column<string>(type: "text", nullable: true),
                    max_refills = table.Column<int>(type: "integer", nullable: false),
                    refills_used = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_prescription_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_prescription_items_prescription_id",
                        column: x => x.prescription_id,
                        principalSchema: "prescriptions",
                        principalTable: "prescriptions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "dispensation_items",
                schema: "prescriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    dispensation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    prescription_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dispensed_drug_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dispensed_drug_name = table.Column<string>(type: "text", nullable: false),
                    dispensed_strength = table.Column<string>(type: "text", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    batch_number = table.Column<string>(type: "text", nullable: false),
                    is_substitution = table.Column<bool>(type: "boolean", nullable: false),
                    substitution_reason = table.Column<string>(type: "text", nullable: true),
                    dispensed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_dispensation_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_dispensation_items_dispensation_id",
                        column: x => x.dispensation_id,
                        principalSchema: "prescriptions",
                        principalTable: "dispensations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_dispensation_items_prescription_item_id",
                        column: x => x.prescription_item_id,
                        principalSchema: "prescriptions",
                        principalTable: "prescription_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "medication_schedules",
                schema: "prescriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    prescription_id = table.Column<Guid>(type: "uuid", nullable: false),
                    prescription_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    times_per_day = table.Column<int>(type: "integer", nullable: false),
                    gap_hours = table.Column<int>(type: "integer", nullable: false),
                    duration_days = table.Column<int>(type: "integer", nullable: false),
                    start_date_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    end_date_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    food_instructions = table.Column<string>(type: "text", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_by_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_by_name = table.Column<string>(type: "text", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    superseded_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_medication_schedules", x => x.id);
                    table.ForeignKey(
                        name: "fk_medication_schedules_prescription_id",
                        column: x => x.prescription_id,
                        principalSchema: "prescriptions",
                        principalTable: "prescriptions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_medication_schedules_prescription_item_id",
                        column: x => x.prescription_item_id,
                        principalSchema: "prescriptions",
                        principalTable: "prescription_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_audit_outbox_occurred_at_utc",
                schema: "prescriptions",
                table: "audit_outbox",
                column: "occurred_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_dispensation_items_dispensation_id",
                schema: "prescriptions",
                table: "dispensation_items",
                column: "dispensation_id");

            migrationBuilder.CreateIndex(
                name: "ix_dispensation_items_prescription_item_id",
                schema: "prescriptions",
                table: "dispensation_items",
                column: "prescription_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_dispensations_prescription_id",
                schema: "prescriptions",
                table: "dispensations",
                column: "prescription_id");

            migrationBuilder.CreateIndex(
                name: "ix_medication_schedules_patient_id_superseded_at_utc",
                schema: "prescriptions",
                table: "medication_schedules",
                columns: new[] { "patient_id", "superseded_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_medication_schedules_prescription_id",
                schema: "prescriptions",
                table: "medication_schedules",
                column: "prescription_id");

            migrationBuilder.CreateIndex(
                name: "ix_medication_schedules_prescription_item_id",
                schema: "prescriptions",
                table: "medication_schedules",
                column: "prescription_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_prescription_items_prescription_id",
                schema: "prescriptions",
                table: "prescription_items",
                column: "prescription_id");

            migrationBuilder.CreateIndex(
                name: "ix_prescriptions_patient_id_status",
                schema: "prescriptions",
                table: "prescriptions",
                columns: new[] { "patient_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_prescriptions_status_expires_at_utc",
                schema: "prescriptions",
                table: "prescriptions",
                columns: new[] { "status", "expires_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ux_prescriptions_visit_id_active",
                schema: "prescriptions",
                table: "prescriptions",
                column: "visit_id",
                unique: true,
                filter: "status IN ('Open', 'PartiallyDispensed')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit_outbox",
                schema: "prescriptions");

            migrationBuilder.DropTable(
                name: "dispensation_items",
                schema: "prescriptions");

            migrationBuilder.DropTable(
                name: "medication_schedules",
                schema: "prescriptions");

            migrationBuilder.DropTable(
                name: "dispensations",
                schema: "prescriptions");

            migrationBuilder.DropTable(
                name: "prescription_items",
                schema: "prescriptions");

            migrationBuilder.DropTable(
                name: "prescriptions",
                schema: "prescriptions");
        }
    }
}
