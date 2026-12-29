using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.IdentityConsent.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffMultiRoleAndRoleSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<List<string>>(
                name: "roles",
                schema: "identity",
                table: "staff_users",
                type: "text[]",
                nullable: true);

            migrationBuilder.AddColumn<List<string>>(
                name: "roles_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens",
                type: "text[]",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE identity.staff_users
                SET roles = ARRAY[role]
                WHERE btrim(role) <> '';
                """);

            migrationBuilder.Sql(
                """
                UPDATE identity.staff_refresh_tokens
                SET roles_snapshot = ARRAY[role_snapshot]
                WHERE btrim(role_snapshot) <> '';
                """);

            migrationBuilder.DropCheckConstraint(
                name: "ck_staff_users_role_not_blank",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropColumn(
                name: "role",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropColumn(
                name: "role_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens");

            migrationBuilder.AlterColumn<List<string>>(
                name: "roles",
                schema: "identity",
                table: "staff_users",
                type: "text[]",
                nullable: false,
                oldClrType: typeof(List<string>),
                oldType: "text[]",
                oldNullable: true);

            migrationBuilder.AlterColumn<List<string>>(
                name: "roles_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens",
                type: "text[]",
                nullable: false,
                oldClrType: typeof(List<string>),
                oldType: "text[]",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_staff_users_roles_valid",
                schema: "identity",
                table: "staff_users",
                sql: "cardinality(roles) > 0 AND array_position(roles, NULL) IS NULL AND roles <@ ARRAY['Receptionist','Doctor','Nurse','LabTechnician','Pharmacist','FacilityAdmin','Admin']::text[]");

            migrationBuilder.AddCheckConstraint(
                name: "ck_staff_refresh_tokens_roles_snapshot_valid",
                schema: "identity",
                table: "staff_refresh_tokens",
                sql: "cardinality(roles_snapshot) > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_staff_users_roles_valid",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_staff_refresh_tokens_roles_snapshot_valid",
                schema: "identity",
                table: "staff_refresh_tokens");

            migrationBuilder.AddColumn<string>(
                name: "role",
                schema: "identity",
                table: "staff_users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "role_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens",
                type: "text",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE identity.staff_users
                SET role = roles[1]
                WHERE cardinality(roles) > 0;
                """);

            migrationBuilder.Sql(
                """
                UPDATE identity.staff_refresh_tokens
                SET role_snapshot = roles_snapshot[1]
                WHERE cardinality(roles_snapshot) > 0;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "role",
                schema: "identity",
                table: "staff_users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "role_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "roles",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropColumn(
                name: "roles_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens");

            migrationBuilder.AddCheckConstraint(
                name: "ck_staff_users_role_not_blank",
                schema: "identity",
                table: "staff_users",
                sql: "btrim(role) <> ''");
        }
    }
}
