using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.Laboratory.Migrations
{
    /// <inheritdoc />
    public partial class InitialLaboratory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "laboratory");

            migrationBuilder.CreateTable(
                name: "lab_orders",
                schema: "laboratory",
                columns: table => new
                {
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    encounter_id = table.Column<Guid>(type: "uuid", nullable: false),
                    doctor_id = table.Column<string>(type: "text", nullable: false),
                    facility_id = table.Column<string>(type: "text", nullable: false),
                    test = table.Column<string>(type: "text", nullable: false),
                    test_code = table.Column<string>(type: "text", nullable: false),
                    priority = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    ordered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lab_orders", x => x.order_id);
                });

            migrationBuilder.CreateTable(
                name: "lab_results",
                schema: "laboratory",
                columns: table => new
                {
                    lab_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    encounter_id = table.Column<Guid>(type: "uuid", nullable: false),
                    doctor_id = table.Column<string>(type: "text", nullable: false),
                    technician_id = table.Column<string>(type: "text", nullable: false),
                    test = table.Column<string>(type: "text", nullable: false),
                    value = table.Column<string>(type: "text", nullable: false),
                    unit = table.Column<string>(type: "text", nullable: false),
                    ref_range = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    report_uri = table.Column<string>(type: "text", nullable: true),
                    correction_of_result_id = table.Column<Guid>(type: "uuid", nullable: true),
                    correction_reason = table.Column<string>(type: "text", nullable: false),
                    hash = table.Column<string>(type: "text", nullable: false),
                    recorded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lab_results", x => x.lab_id);
                    table.CheckConstraint("ck_lab_results_correction_not_self", "correction_of_result_id IS NULL OR correction_of_result_id <> lab_id");
                    table.ForeignKey(
                        name: "fk_lab_results_lab_orders_order_id",
                        column: x => x.order_id,
                        principalSchema: "laboratory",
                        principalTable: "lab_orders",
                        principalColumn: "order_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lab_results_lab_results_correction_of_result_id",
                        column: x => x.correction_of_result_id,
                        principalSchema: "laboratory",
                        principalTable: "lab_results",
                        principalColumn: "lab_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_lab_orders_encounter_id_ordered_at",
                schema: "laboratory",
                table: "lab_orders",
                columns: new[] { "encounter_id", "ordered_at" });

            migrationBuilder.CreateIndex(
                name: "ix_lab_orders_facility_id_ordered_at",
                schema: "laboratory",
                table: "lab_orders",
                columns: new[] { "facility_id", "ordered_at" });

            migrationBuilder.CreateIndex(
                name: "ix_lab_orders_status_ordered_at",
                schema: "laboratory",
                table: "lab_orders",
                columns: new[] { "status", "ordered_at" });

            migrationBuilder.CreateIndex(
                name: "ix_lab_results_encounter_id_recorded_at",
                schema: "laboratory",
                table: "lab_results",
                columns: new[] { "encounter_id", "recorded_at" });

            migrationBuilder.CreateIndex(
                name: "ux_lab_results_correction_of_result_id",
                schema: "laboratory",
                table: "lab_results",
                column: "correction_of_result_id",
                unique: true,
                filter: "correction_of_result_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_lab_results_order_id_initial",
                schema: "laboratory",
                table: "lab_results",
                column: "order_id",
                unique: true,
                filter: "correction_of_result_id IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "lab_results",
                schema: "laboratory");

            migrationBuilder.DropTable(
                name: "lab_orders",
                schema: "laboratory");
        }
    }
}
