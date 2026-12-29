using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.ClinicalRecords.Migrations
{
    /// <inheritdoc />
    public partial class HardenSchemaConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "ck_visit_vitals_bp_relationship",
                schema: "clinical",
                table: "visit_vitals",
                sql: "systolic_mm_hg IS NULL OR diastolic_mm_hg IS NULL OR systolic_mm_hg > diastolic_mm_hg");

            migrationBuilder.AddCheckConstraint(
                name: "ck_visit_vitals_diastolic_range",
                schema: "clinical",
                table: "visit_vitals",
                sql: "diastolic_mm_hg IS NULL OR (diastolic_mm_hg >= 30 AND diastolic_mm_hg <= 200)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_visit_vitals_height_range",
                schema: "clinical",
                table: "visit_vitals",
                sql: "height_cm IS NULL OR (height_cm >= 10 AND height_cm <= 300)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_visit_vitals_oxygen_range",
                schema: "clinical",
                table: "visit_vitals",
                sql: "oxygen_saturation_pct IS NULL OR (oxygen_saturation_pct >= 50 AND oxygen_saturation_pct <= 100)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_visit_vitals_pulse_range",
                schema: "clinical",
                table: "visit_vitals",
                sql: "pulse_bpm IS NULL OR (pulse_bpm >= 20 AND pulse_bpm <= 250)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_visit_vitals_systolic_range",
                schema: "clinical",
                table: "visit_vitals",
                sql: "systolic_mm_hg IS NULL OR (systolic_mm_hg >= 50 AND systolic_mm_hg <= 300)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_visit_vitals_temperature_range",
                schema: "clinical",
                table: "visit_vitals",
                sql: "temperature_c IS NULL OR (temperature_c >= 25 AND temperature_c <= 45)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_visit_vitals_weight_range",
                schema: "clinical",
                table: "visit_vitals",
                sql: "weight_kg IS NULL OR (weight_kg >= 0.1 AND weight_kg <= 500)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_visit_attachments_content_size_matches",
                schema: "clinical",
                table: "visit_attachments",
                sql: "octet_length(content) = size_bytes");

            migrationBuilder.AddCheckConstraint(
                name: "ck_visit_attachments_file_not_blank",
                schema: "clinical",
                table: "visit_attachments",
                sql: "btrim(file_name) <> '' AND btrim(sha256) <> '' AND btrim(uploaded_by) <> '' AND btrim(facility_id) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_visit_attachments_size_range",
                schema: "clinical",
                table: "visit_attachments",
                sql: "size_bytes > 0 AND size_bytes <= 10485760");

            migrationBuilder.AddCheckConstraint(
                name: "ck_facility_histories_facility_not_blank",
                schema: "clinical",
                table: "facility_histories",
                sql: "btrim(facility_id) <> '' AND btrim(normalized_facility_id) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_facility_histories_patient_not_empty",
                schema: "clinical",
                table: "facility_histories",
                sql: "patient_id <> '00000000-0000-0000-0000-000000000000'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_encounters_facility_not_blank",
                schema: "clinical",
                table: "encounters",
                sql: "btrim(facility_id) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_encounters_patient_not_empty",
                schema: "clinical",
                table: "encounters",
                sql: "patient_id <> '00000000-0000-0000-0000-000000000000'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_encounters_status_valid",
                schema: "clinical",
                table: "encounters",
                sql: "status IN ('Open', 'InQueue', 'AwaitingDoctor', 'Closed')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_clinical_notifications_recipient_and_message_not_blank",
                schema: "clinical",
                table: "clinical_notifications",
                sql: "btrim(recipient_id) <> '' AND btrim(message) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_clinical_notifications_type_valid",
                schema: "clinical",
                table: "clinical_notifications",
                sql: "type IN ('DoctorQueue', 'LabResultReady', 'VisitRouted')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_clinical_entries_required_text_not_blank",
                schema: "clinical",
                table: "clinical_entries",
                sql: "btrim(type) <> '' AND btrim(author_id) <> '' AND btrim(facility_id) <> '' AND btrim(hash) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_clinical_entries_sequence_positive",
                schema: "clinical",
                table: "clinical_entries",
                sql: "sequence >= 1");

            migrationBuilder.AddCheckConstraint(
                name: "ck_clinical_audit_logs_required_text_not_blank",
                schema: "clinical",
                table: "clinical_audit_logs",
                sql: "btrim(action) <> '' AND btrim(resource) <> '' AND btrim(result) <> '' AND btrim(hash) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_clinical_audit_logs_sequence_positive",
                schema: "clinical",
                table: "clinical_audit_logs",
                sql: "sequence >= 1");

            migrationBuilder.AddCheckConstraint(
                name: "ck_addenda_required_text_not_blank",
                schema: "clinical",
                table: "addenda",
                sql: "btrim(content) <> '' AND btrim(author_id) <> '' AND btrim(facility_id) <> ''");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_visit_vitals_bp_relationship",
                schema: "clinical",
                table: "visit_vitals");

            migrationBuilder.DropCheckConstraint(
                name: "ck_visit_vitals_diastolic_range",
                schema: "clinical",
                table: "visit_vitals");

            migrationBuilder.DropCheckConstraint(
                name: "ck_visit_vitals_height_range",
                schema: "clinical",
                table: "visit_vitals");

            migrationBuilder.DropCheckConstraint(
                name: "ck_visit_vitals_oxygen_range",
                schema: "clinical",
                table: "visit_vitals");

            migrationBuilder.DropCheckConstraint(
                name: "ck_visit_vitals_pulse_range",
                schema: "clinical",
                table: "visit_vitals");

            migrationBuilder.DropCheckConstraint(
                name: "ck_visit_vitals_systolic_range",
                schema: "clinical",
                table: "visit_vitals");

            migrationBuilder.DropCheckConstraint(
                name: "ck_visit_vitals_temperature_range",
                schema: "clinical",
                table: "visit_vitals");

            migrationBuilder.DropCheckConstraint(
                name: "ck_visit_vitals_weight_range",
                schema: "clinical",
                table: "visit_vitals");

            migrationBuilder.DropCheckConstraint(
                name: "ck_visit_attachments_content_size_matches",
                schema: "clinical",
                table: "visit_attachments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_visit_attachments_file_not_blank",
                schema: "clinical",
                table: "visit_attachments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_visit_attachments_size_range",
                schema: "clinical",
                table: "visit_attachments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_facility_histories_facility_not_blank",
                schema: "clinical",
                table: "facility_histories");

            migrationBuilder.DropCheckConstraint(
                name: "ck_facility_histories_patient_not_empty",
                schema: "clinical",
                table: "facility_histories");

            migrationBuilder.DropCheckConstraint(
                name: "ck_encounters_facility_not_blank",
                schema: "clinical",
                table: "encounters");

            migrationBuilder.DropCheckConstraint(
                name: "ck_encounters_patient_not_empty",
                schema: "clinical",
                table: "encounters");

            migrationBuilder.DropCheckConstraint(
                name: "ck_encounters_status_valid",
                schema: "clinical",
                table: "encounters");

            migrationBuilder.DropCheckConstraint(
                name: "ck_clinical_notifications_recipient_and_message_not_blank",
                schema: "clinical",
                table: "clinical_notifications");

            migrationBuilder.DropCheckConstraint(
                name: "ck_clinical_notifications_type_valid",
                schema: "clinical",
                table: "clinical_notifications");

            migrationBuilder.DropCheckConstraint(
                name: "ck_clinical_entries_required_text_not_blank",
                schema: "clinical",
                table: "clinical_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_clinical_entries_sequence_positive",
                schema: "clinical",
                table: "clinical_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_clinical_audit_logs_required_text_not_blank",
                schema: "clinical",
                table: "clinical_audit_logs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_clinical_audit_logs_sequence_positive",
                schema: "clinical",
                table: "clinical_audit_logs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_addenda_required_text_not_blank",
                schema: "clinical",
                table: "addenda");
        }
    }
}
