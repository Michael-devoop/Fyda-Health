using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.IdentityConsent.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffMembershipsAndOnboarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "contact_email",
                schema: "identity",
                table: "staff_users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "invite_code_hash",
                schema: "identity",
                table: "staff_users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "invite_consumed_at",
                schema: "identity",
                table: "staff_users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "invite_expires_at",
                schema: "identity",
                table: "staff_users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "license_number",
                schema: "identity",
                table: "staff_users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "must_change_password",
                schema: "identity",
                table: "staff_users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "specialty",
                schema: "identity",
                table: "staff_users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "temporary_password_expires_at",
                schema: "identity",
                table: "staff_users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "membership_id_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "staff_facility_memberships",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    staff_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                    roles = table.Column<List<string>>(type: "text[]", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    verified_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    verified_by = table.Column<Guid>(type: "uuid", nullable: true),
                    rejected_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    rejection_reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_staff_facility_memberships", x => x.id);
                    table.CheckConstraint("ck_staff_facility_memberships_facility_not_empty", "facility_id <> '00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("ck_staff_facility_memberships_roles_valid", "cardinality(roles) > 0 AND array_position(roles, NULL) IS NULL AND roles <@ ARRAY['Receptionist','Doctor','Nurse','LabTechnician','Pharmacist','FacilityAdmin','Admin']::text[]");
                    table.CheckConstraint("ck_staff_facility_memberships_status_valid", "status IN ('PendingVerification','Active','Rejected','Suspended')");
                    table.ForeignKey(
                        name: "fk_staff_facility_memberships_staff_user_id",
                        column: x => x.staff_user_id,
                        principalSchema: "identity",
                        principalTable: "staff_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Backfill one active membership per existing staff user before removing the
            // legacy single-facility columns from identity.staff_users.
            migrationBuilder.Sql(
                """
                INSERT INTO identity.staff_facility_memberships
                    (id, staff_user_id, facility_id, roles, status, created_at, verified_at)
                SELECT
                    gen_random_uuid(),
                    id,
                    facility_id,
                    roles,
                    'Active',
                    CURRENT_TIMESTAMP,
                    CURRENT_TIMESTAMP
                FROM identity.staff_users
                WHERE cardinality(roles) > 0;
                """);

            migrationBuilder.Sql(
                """
                UPDATE identity.staff_refresh_tokens rt
                SET membership_id_snapshot = matched.id
                FROM identity.staff_facility_memberships matched
                WHERE matched.staff_user_id = rt.staff_user_id
                  AND matched.facility_id = rt.facility_id_snapshot;
                """);

            // Any orphaned legacy refresh token gets a synthetic snapshot id; the refresh
            // path rejects it because no active membership has that id, then revokes it.
            migrationBuilder.Sql(
                """
                UPDATE identity.staff_refresh_tokens
                SET membership_id_snapshot = gen_random_uuid()
                WHERE membership_id_snapshot IS NULL;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "membership_id_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.DropIndex(
                name: "ix_staff_users_facility_id",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_staff_users_roles_valid",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropColumn(
                name: "facility_id",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropColumn(
                name: "roles",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.CreateIndex(
                name: "ux_staff_users_license_number",
                schema: "identity",
                table: "staff_users",
                column: "license_number",
                unique: true,
                filter: "license_number IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_staff_refresh_tokens_facility_id_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens",
                column: "facility_id_snapshot");

            migrationBuilder.CreateIndex(
                name: "ix_staff_refresh_tokens_membership_id_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens",
                column: "membership_id_snapshot");

            migrationBuilder.CreateIndex(
                name: "ix_staff_facility_memberships_facility_id_status",
                schema: "identity",
                table: "staff_facility_memberships",
                columns: new[] { "facility_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_staff_facility_memberships_staff_user_id",
                schema: "identity",
                table: "staff_facility_memberships",
                column: "staff_user_id");

            migrationBuilder.CreateIndex(
                name: "ux_staff_facility_memberships_staff_user_facility",
                schema: "identity",
                table: "staff_facility_memberships",
                columns: new[] { "staff_user_id", "facility_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "facility_id",
                schema: "identity",
                table: "staff_users",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<List<string>>(
                name: "roles",
                schema: "identity",
                table: "staff_users",
                type: "text[]",
                nullable: true);

            // Best-effort rollback: prefer an Active membership, otherwise the earliest one.
            migrationBuilder.Sql(
                """
                UPDATE identity.staff_users u
                SET facility_id = chosen.facility_id,
                    roles = chosen.roles
                FROM (
                    SELECT DISTINCT ON (staff_user_id)
                        staff_user_id,
                        facility_id,
                        roles
                    FROM identity.staff_facility_memberships
                    ORDER BY staff_user_id, (status = 'Active') DESC, created_at, id
                ) chosen
                WHERE chosen.staff_user_id = u.id;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "facility_id",
                schema: "identity",
                table: "staff_users",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<List<string>>(
                name: "roles",
                schema: "identity",
                table: "staff_users",
                type: "text[]",
                nullable: false,
                oldClrType: typeof(List<string>),
                oldType: "text[]",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_staff_users_facility_id",
                schema: "identity",
                table: "staff_users",
                column: "facility_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_staff_users_roles_valid",
                schema: "identity",
                table: "staff_users",
                sql: "cardinality(roles) > 0 AND array_position(roles, NULL) IS NULL AND roles <@ ARRAY['Receptionist','Doctor','Nurse','LabTechnician','Pharmacist','FacilityAdmin','Admin']::text[]");

            migrationBuilder.DropTable(
                name: "staff_facility_memberships",
                schema: "identity");

            migrationBuilder.DropIndex(
                name: "ux_staff_users_license_number",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropIndex(
                name: "ix_staff_refresh_tokens_facility_id_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens");

            migrationBuilder.DropIndex(
                name: "ix_staff_refresh_tokens_membership_id_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens");

            migrationBuilder.DropColumn(
                name: "contact_email",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropColumn(
                name: "invite_code_hash",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropColumn(
                name: "invite_consumed_at",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropColumn(
                name: "invite_expires_at",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropColumn(
                name: "license_number",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropColumn(
                name: "must_change_password",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropColumn(
                name: "specialty",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropColumn(
                name: "temporary_password_expires_at",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropColumn(
                name: "membership_id_snapshot",
                schema: "identity",
                table: "staff_refresh_tokens");
        }
    }
}
