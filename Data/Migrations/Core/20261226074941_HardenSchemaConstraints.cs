using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Data.Migrations.Core
{
    /// <inheritdoc />
    public partial class HardenSchemaConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "ck_system_policies_policy_name_not_blank",
                schema: "core",
                table: "system_policies",
                sql: "btrim(policy_name) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_system_policies_policy_value_not_blank",
                schema: "core",
                table: "system_policies",
                sql: "btrim(policy_value) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_staff_members_license_number_not_blank",
                schema: "core",
                table: "staff_members",
                sql: "btrim(license_number) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_staff_members_status_valid",
                schema: "core",
                table: "staff_members",
                sql: "status IN ('Inactive', 'Active', 'Suspended', 'Rejected')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_facilities_license_number_not_blank",
                schema: "core",
                table: "facilities",
                sql: "btrim(license_number) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_facilities_status_valid",
                schema: "core",
                table: "facilities",
                sql: "status IN ('Pending', 'Verified', 'Rejected', 'Suspended')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_system_policies_policy_name_not_blank",
                schema: "core",
                table: "system_policies");

            migrationBuilder.DropCheckConstraint(
                name: "ck_system_policies_policy_value_not_blank",
                schema: "core",
                table: "system_policies");

            migrationBuilder.DropCheckConstraint(
                name: "ck_staff_members_license_number_not_blank",
                schema: "core",
                table: "staff_members");

            migrationBuilder.DropCheckConstraint(
                name: "ck_staff_members_status_valid",
                schema: "core",
                table: "staff_members");

            migrationBuilder.DropCheckConstraint(
                name: "ck_facilities_license_number_not_blank",
                schema: "core",
                table: "facilities");

            migrationBuilder.DropCheckConstraint(
                name: "ck_facilities_status_valid",
                schema: "core",
                table: "facilities");
        }
    }
}
