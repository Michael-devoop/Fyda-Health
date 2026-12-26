using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.Laboratory.Migrations
{
    /// <inheritdoc />
    public partial class HardenSchemaConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "ck_lab_results_encounter_not_empty",
                schema: "laboratory",
                table: "lab_results",
                sql: "encounter_id <> '00000000-0000-0000-0000-000000000000'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_lab_results_required_text_not_blank",
                schema: "laboratory",
                table: "lab_results",
                sql: "btrim(technician_id) <> '' AND btrim(test) <> '' AND btrim(value) <> '' AND btrim(unit) <> '' AND btrim(ref_range) <> '' AND btrim(status) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_lab_orders_encounter_not_empty",
                schema: "laboratory",
                table: "lab_orders",
                sql: "encounter_id <> '00000000-0000-0000-0000-000000000000'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_lab_orders_required_text_not_blank",
                schema: "laboratory",
                table: "lab_orders",
                sql: "btrim(doctor_id) <> '' AND btrim(facility_id) <> '' AND btrim(test) <> '' AND btrim(priority) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_lab_orders_status_valid",
                schema: "laboratory",
                table: "lab_orders",
                sql: "status IN ('Ordered', 'Completed', 'Cancelled')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_lab_results_encounter_not_empty",
                schema: "laboratory",
                table: "lab_results");

            migrationBuilder.DropCheckConstraint(
                name: "ck_lab_results_required_text_not_blank",
                schema: "laboratory",
                table: "lab_results");

            migrationBuilder.DropCheckConstraint(
                name: "ck_lab_orders_encounter_not_empty",
                schema: "laboratory",
                table: "lab_orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_lab_orders_required_text_not_blank",
                schema: "laboratory",
                table: "lab_orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_lab_orders_status_valid",
                schema: "laboratory",
                table: "lab_orders");
        }
    }
}
