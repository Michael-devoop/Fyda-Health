using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.Pharmacy.Migrations
{
    /// <inheritdoc />
    public partial class HardenSchemaConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "ck_drugs_low_stock_threshold_range",
                schema: "pharmacy",
                table: "drugs",
                sql: "low_stock_threshold >= 0 AND low_stock_threshold <= 100000");

            migrationBuilder.AddCheckConstraint(
                name: "ck_drugs_max_quantity_per_line_range",
                schema: "pharmacy",
                table: "drugs",
                sql: "max_quantity_per_line >= 1 AND max_quantity_per_line <= 10000");

            migrationBuilder.AddCheckConstraint(
                name: "ck_drugs_price_range",
                schema: "pharmacy",
                table: "drugs",
                sql: "price_etb >= 0 AND price_etb <= 1000000");

            migrationBuilder.AddCheckConstraint(
                name: "ck_drugs_refill_limit_range",
                schema: "pharmacy",
                table: "drugs",
                sql: "refill_limit >= 0 AND refill_limit <= 12");

            migrationBuilder.AddCheckConstraint(
                name: "ck_drugs_status_valid",
                schema: "pharmacy",
                table: "drugs",
                sql: "status IN ('Active', 'Expired', 'Recalled')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_drugs_stock_range",
                schema: "pharmacy",
                table: "drugs",
                sql: "stock_quantity >= 0 AND stock_quantity <= 1000000");

            migrationBuilder.AddCheckConstraint(
                name: "ck_drugs_version_positive",
                schema: "pharmacy",
                table: "drugs",
                sql: "version >= 1");

            migrationBuilder.AddCheckConstraint(
                name: "ck_drug_versions_change_reason_not_blank",
                schema: "pharmacy",
                table: "drug_versions",
                sql: "btrim(change_reason) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_drug_versions_identity_not_blank",
                schema: "pharmacy",
                table: "drug_versions",
                sql: "btrim(name) <> '' AND btrim(strength) <> '' AND btrim(form) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_drug_versions_max_quantity_per_line_range",
                schema: "pharmacy",
                table: "drug_versions",
                sql: "max_quantity_per_line >= 1 AND max_quantity_per_line <= 10000");

            migrationBuilder.AddCheckConstraint(
                name: "ck_drug_versions_price_range",
                schema: "pharmacy",
                table: "drug_versions",
                sql: "price_etb >= 0 AND price_etb <= 1000000");

            migrationBuilder.AddCheckConstraint(
                name: "ck_drug_versions_refill_limit_range",
                schema: "pharmacy",
                table: "drug_versions",
                sql: "refill_limit >= 0 AND refill_limit <= 12");

            migrationBuilder.AddCheckConstraint(
                name: "ck_drug_versions_status_valid",
                schema: "pharmacy",
                table: "drug_versions",
                sql: "status IN ('Active', 'Expired', 'Recalled')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_drug_versions_version_number_positive",
                schema: "pharmacy",
                table: "drug_versions",
                sql: "version_number >= 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_drugs_low_stock_threshold_range",
                schema: "pharmacy",
                table: "drugs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_drugs_max_quantity_per_line_range",
                schema: "pharmacy",
                table: "drugs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_drugs_price_range",
                schema: "pharmacy",
                table: "drugs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_drugs_refill_limit_range",
                schema: "pharmacy",
                table: "drugs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_drugs_status_valid",
                schema: "pharmacy",
                table: "drugs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_drugs_stock_range",
                schema: "pharmacy",
                table: "drugs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_drugs_version_positive",
                schema: "pharmacy",
                table: "drugs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_drug_versions_change_reason_not_blank",
                schema: "pharmacy",
                table: "drug_versions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_drug_versions_identity_not_blank",
                schema: "pharmacy",
                table: "drug_versions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_drug_versions_max_quantity_per_line_range",
                schema: "pharmacy",
                table: "drug_versions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_drug_versions_price_range",
                schema: "pharmacy",
                table: "drug_versions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_drug_versions_refill_limit_range",
                schema: "pharmacy",
                table: "drug_versions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_drug_versions_status_valid",
                schema: "pharmacy",
                table: "drug_versions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_drug_versions_version_number_positive",
                schema: "pharmacy",
                table: "drug_versions");
        }
    }
}
