using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.Prescriptions.Migrations
{
    /// <inheritdoc />
    public partial class HardenSchemaConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "ck_prescriptions_dates_valid",
                schema: "prescriptions",
                table: "prescriptions",
                sql: "expires_at_utc > issued_at_utc");

            migrationBuilder.AddCheckConstraint(
                name: "ck_prescriptions_patient_not_empty",
                schema: "prescriptions",
                table: "prescriptions",
                sql: "patient_id <> '00000000-0000-0000-0000-000000000000'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_prescriptions_status_valid",
                schema: "prescriptions",
                table: "prescriptions",
                sql: "status IN ('Open', 'PartiallyDispensed', 'Completed', 'Cancelled')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_prescription_items_dispensed_range",
                schema: "prescriptions",
                table: "prescription_items",
                sql: "dispensed_quantity >= 0 AND dispensed_quantity <= quantity");

            migrationBuilder.AddCheckConstraint(
                name: "ck_prescription_items_duration_range",
                schema: "prescriptions",
                table: "prescription_items",
                sql: "duration_days >= 1 AND duration_days <= 365");

            migrationBuilder.AddCheckConstraint(
                name: "ck_prescription_items_quantity_range",
                schema: "prescriptions",
                table: "prescription_items",
                sql: "quantity >= 1 AND quantity <= 500");

            migrationBuilder.AddCheckConstraint(
                name: "ck_prescription_items_refills_range",
                schema: "prescriptions",
                table: "prescription_items",
                sql: "max_refills >= 0 AND max_refills <= 12");

            migrationBuilder.AddCheckConstraint(
                name: "ck_prescription_items_refills_used_range",
                schema: "prescriptions",
                table: "prescription_items",
                sql: "refills_used >= 0 AND refills_used <= max_refills");

            migrationBuilder.AddCheckConstraint(
                name: "ck_medication_schedules_dates_valid",
                schema: "prescriptions",
                table: "medication_schedules",
                sql: "end_date_utc > start_date_utc");

            migrationBuilder.AddCheckConstraint(
                name: "ck_medication_schedules_duration_range",
                schema: "prescriptions",
                table: "medication_schedules",
                sql: "duration_days >= 1 AND duration_days <= 365");

            migrationBuilder.AddCheckConstraint(
                name: "ck_medication_schedules_gap_hours_range",
                schema: "prescriptions",
                table: "medication_schedules",
                sql: "gap_hours >= 1 AND gap_hours <= 72");

            migrationBuilder.AddCheckConstraint(
                name: "ck_medication_schedules_times_per_day_range",
                schema: "prescriptions",
                table: "medication_schedules",
                sql: "times_per_day >= 1 AND times_per_day <= 24");

            migrationBuilder.AddCheckConstraint(
                name: "ck_dispensations_batch_not_blank",
                schema: "prescriptions",
                table: "dispensations",
                sql: "batch_number IS NULL OR btrim(batch_number) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_dispensation_items_batch_not_blank",
                schema: "prescriptions",
                table: "dispensation_items",
                sql: "btrim(batch_number) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_dispensation_items_quantity_range",
                schema: "prescriptions",
                table: "dispensation_items",
                sql: "quantity >= 1 AND quantity <= 500");

            migrationBuilder.AddCheckConstraint(
                name: "ck_dispensation_items_substitution_reason",
                schema: "prescriptions",
                table: "dispensation_items",
                sql: "is_substitution = false OR (substitution_reason IS NOT NULL AND btrim(substitution_reason) <> '')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_audit_outbox_action_not_blank",
                schema: "prescriptions",
                table: "audit_outbox",
                sql: "btrim(action) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_audit_outbox_attempt_count_non_negative",
                schema: "prescriptions",
                table: "audit_outbox",
                sql: "attempt_count >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_prescriptions_dates_valid",
                schema: "prescriptions",
                table: "prescriptions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_prescriptions_patient_not_empty",
                schema: "prescriptions",
                table: "prescriptions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_prescriptions_status_valid",
                schema: "prescriptions",
                table: "prescriptions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_prescription_items_dispensed_range",
                schema: "prescriptions",
                table: "prescription_items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_prescription_items_duration_range",
                schema: "prescriptions",
                table: "prescription_items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_prescription_items_quantity_range",
                schema: "prescriptions",
                table: "prescription_items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_prescription_items_refills_range",
                schema: "prescriptions",
                table: "prescription_items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_prescription_items_refills_used_range",
                schema: "prescriptions",
                table: "prescription_items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_medication_schedules_dates_valid",
                schema: "prescriptions",
                table: "medication_schedules");

            migrationBuilder.DropCheckConstraint(
                name: "ck_medication_schedules_duration_range",
                schema: "prescriptions",
                table: "medication_schedules");

            migrationBuilder.DropCheckConstraint(
                name: "ck_medication_schedules_gap_hours_range",
                schema: "prescriptions",
                table: "medication_schedules");

            migrationBuilder.DropCheckConstraint(
                name: "ck_medication_schedules_times_per_day_range",
                schema: "prescriptions",
                table: "medication_schedules");

            migrationBuilder.DropCheckConstraint(
                name: "ck_dispensations_batch_not_blank",
                schema: "prescriptions",
                table: "dispensations");

            migrationBuilder.DropCheckConstraint(
                name: "ck_dispensation_items_batch_not_blank",
                schema: "prescriptions",
                table: "dispensation_items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_dispensation_items_quantity_range",
                schema: "prescriptions",
                table: "dispensation_items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_dispensation_items_substitution_reason",
                schema: "prescriptions",
                table: "dispensation_items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_audit_outbox_action_not_blank",
                schema: "prescriptions",
                table: "audit_outbox");

            migrationBuilder.DropCheckConstraint(
                name: "ck_audit_outbox_attempt_count_non_negative",
                schema: "prescriptions",
                table: "audit_outbox");
        }
    }
}
