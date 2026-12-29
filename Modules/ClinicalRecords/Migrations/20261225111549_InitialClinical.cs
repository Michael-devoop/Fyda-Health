using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.ClinicalRecords.Migrations
{
    /// <inheritdoc />
    public partial class InitialClinical : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "clinical");

            migrationBuilder.CreateTable(
                name: "clinical_audit_logs",
                schema: "clinical",
                columns: table => new
                {
                    audit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor = table.Column<string>(type: "text", nullable: false),
                    action = table.Column<string>(type: "text", nullable: false),
                    resource = table.Column<string>(type: "text", nullable: false),
                    timestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ip = table.Column<string>(type: "text", nullable: false),
                    result = table.Column<string>(type: "text", nullable: false),
                    prev_hash = table.Column<string>(type: "text", nullable: false),
                    hash = table.Column<string>(type: "text", nullable: false),
                    sequence = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_clinical_audit_logs", x => x.audit_id);
                });

            migrationBuilder.CreateTable(
                name: "facility_histories",
                schema: "clinical",
                columns: table => new
                {
                    history_id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    facility_id = table.Column<string>(type: "text", nullable: false),
                    normalized_facility_id = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_visit_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_facility_histories", x => x.history_id);
                });

            migrationBuilder.CreateTable(
                name: "encounters",
                schema: "clinical",
                columns: table => new
                {
                    encounter_id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    doctor_id = table.Column<string>(type: "text", nullable: false),
                    facility_id = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: false),
                    intake_by = table.Column<string>(type: "text", nullable: false),
                    facility_history_id = table.Column<Guid>(type: "uuid", nullable: true),
                    fayda_verified = table.Column<bool>(type: "boolean", nullable: false),
                    otp_verified = table.Column<bool>(type: "boolean", nullable: false),
                    consent_verified = table.Column<bool>(type: "boolean", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    routed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    routed_by = table.Column<string>(type: "text", nullable: false),
                    sealed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    sealed_by = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_encounters", x => x.encounter_id);
                    table.ForeignKey(
                        name: "fk_encounters_facility_histories_facility_history_id",
                        column: x => x.facility_history_id,
                        principalSchema: "clinical",
                        principalTable: "facility_histories",
                        principalColumn: "history_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "clinical_entries",
                schema: "clinical",
                columns: table => new
                {
                    entry_id = table.Column<Guid>(type: "uuid", nullable: false),
                    encounter_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "text", nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    diagnosis_code = table.Column<string>(type: "text", nullable: false),
                    diagnosis_description = table.Column<string>(type: "text", nullable: false),
                    allergies = table.Column<string[]>(type: "text[]", nullable: false),
                    procedures = table.Column<string[]>(type: "text[]", nullable: false),
                    author_id = table.Column<string>(type: "text", nullable: false),
                    facility_id = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    prev_hash = table.Column<string>(type: "text", nullable: false),
                    hash = table.Column<string>(type: "text", nullable: false),
                    sequence = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_clinical_entries", x => x.entry_id);
                    table.ForeignKey(
                        name: "fk_clinical_entries_encounters_encounter_id",
                        column: x => x.encounter_id,
                        principalSchema: "clinical",
                        principalTable: "encounters",
                        principalColumn: "encounter_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "visit_attachments",
                schema: "clinical",
                columns: table => new
                {
                    attachment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    visit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file_name = table.Column<string>(type: "text", nullable: false),
                    content_type = table.Column<string>(type: "text", nullable: false),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    sha256 = table.Column<string>(type: "text", nullable: false),
                    uploaded_by = table.Column<string>(type: "text", nullable: false),
                    facility_id = table.Column<string>(type: "text", nullable: false),
                    uploaded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    content = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_visit_attachments", x => x.attachment_id);
                    table.ForeignKey(
                        name: "fk_visit_attachments_encounters_visit_id",
                        column: x => x.visit_id,
                        principalSchema: "clinical",
                        principalTable: "encounters",
                        principalColumn: "encounter_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "visit_vitals",
                schema: "clinical",
                columns: table => new
                {
                    vitals_id = table.Column<Guid>(type: "uuid", nullable: false),
                    visit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    facility_id = table.Column<string>(type: "text", nullable: false),
                    recorded_by = table.Column<string>(type: "text", nullable: false),
                    weight_kg = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    height_cm = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    systolic_mm_hg = table.Column<int>(type: "integer", nullable: true),
                    diastolic_mm_hg = table.Column<int>(type: "integer", nullable: true),
                    temperature_c = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    pulse_bpm = table.Column<int>(type: "integer", nullable: true),
                    oxygen_saturation_pct = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    recorded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    hash = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_visit_vitals", x => x.vitals_id);
                    table.ForeignKey(
                        name: "fk_visit_vitals_encounters_visit_id",
                        column: x => x.visit_id,
                        principalSchema: "clinical",
                        principalTable: "encounters",
                        principalColumn: "encounter_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "addenda",
                schema: "clinical",
                columns: table => new
                {
                    addendum_id = table.Column<Guid>(type: "uuid", nullable: false),
                    target_entry_id = table.Column<Guid>(type: "uuid", nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: false),
                    author_id = table.Column<string>(type: "text", nullable: false),
                    facility_id = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_addenda", x => x.addendum_id);
                    table.ForeignKey(
                        name: "fk_addenda_clinical_entries_target_entry_id",
                        column: x => x.target_entry_id,
                        principalSchema: "clinical",
                        principalTable: "clinical_entries",
                        principalColumn: "entry_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_addenda_target_entry_id_created_at",
                schema: "clinical",
                table: "addenda",
                columns: new[] { "target_entry_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_clinical_audit_logs_action_timestamp",
                schema: "clinical",
                table: "clinical_audit_logs",
                columns: new[] { "action", "timestamp" });

            migrationBuilder.CreateIndex(
                name: "ix_clinical_audit_logs_actor_timestamp",
                schema: "clinical",
                table: "clinical_audit_logs",
                columns: new[] { "actor", "timestamp" });

            migrationBuilder.CreateIndex(
                name: "ix_clinical_audit_logs_resource_timestamp",
                schema: "clinical",
                table: "clinical_audit_logs",
                columns: new[] { "resource", "timestamp" });

            migrationBuilder.CreateIndex(
                name: "ix_clinical_audit_logs_timestamp",
                schema: "clinical",
                table: "clinical_audit_logs",
                column: "timestamp");

            migrationBuilder.CreateIndex(
                name: "ux_clinical_audit_logs_sequence",
                schema: "clinical",
                table: "clinical_audit_logs",
                column: "sequence",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_clinical_entries_encounter_id_created_at",
                schema: "clinical",
                table: "clinical_entries",
                columns: new[] { "encounter_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_clinical_entries_facility_id_created_at",
                schema: "clinical",
                table: "clinical_entries",
                columns: new[] { "facility_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ux_clinical_entries_sequence",
                schema: "clinical",
                table: "clinical_entries",
                column: "sequence",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_encounters_doctor_id_status",
                schema: "clinical",
                table: "encounters",
                columns: new[] { "doctor_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_encounters_facility_history_id",
                schema: "clinical",
                table: "encounters",
                column: "facility_history_id");

            migrationBuilder.CreateIndex(
                name: "ix_encounters_patient_id_created_at",
                schema: "clinical",
                table: "encounters",
                columns: new[] { "patient_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_encounters_patient_id_facility_id",
                schema: "clinical",
                table: "encounters",
                columns: new[] { "patient_id", "facility_id" });

            migrationBuilder.CreateIndex(
                name: "ix_facility_histories_patient_id",
                schema: "clinical",
                table: "facility_histories",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "ux_facility_histories_patient_id_normalized_facility_id",
                schema: "clinical",
                table: "facility_histories",
                columns: new[] { "patient_id", "normalized_facility_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_visit_attachments_visit_id_uploaded_at",
                schema: "clinical",
                table: "visit_attachments",
                columns: new[] { "visit_id", "uploaded_at" });

            migrationBuilder.CreateIndex(
                name: "ix_visit_vitals_visit_id_recorded_at",
                schema: "clinical",
                table: "visit_vitals",
                columns: new[] { "visit_id", "recorded_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "addenda",
                schema: "clinical");

            migrationBuilder.DropTable(
                name: "clinical_audit_logs",
                schema: "clinical");

            migrationBuilder.DropTable(
                name: "visit_attachments",
                schema: "clinical");

            migrationBuilder.DropTable(
                name: "visit_vitals",
                schema: "clinical");

            migrationBuilder.DropTable(
                name: "clinical_entries",
                schema: "clinical");

            migrationBuilder.DropTable(
                name: "encounters",
                schema: "clinical");

            migrationBuilder.DropTable(
                name: "facility_histories",
                schema: "clinical");
        }
    }
}
