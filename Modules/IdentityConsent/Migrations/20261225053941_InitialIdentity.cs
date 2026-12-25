using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.IdentityConsent.Migrations
{
    /// <inheritdoc />
    public partial class InitialIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "identity");

            migrationBuilder.CreateTable(
                name: "consent_grants",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                    scope = table.Column<string>(type: "text", nullable: false),
                    purpose = table.Column<string>(type: "text", nullable: false),
                    fayda_subject = table.Column<string>(type: "text", nullable: false),
                    identity_verified_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    is_standing = table.Column<bool>(type: "boolean", nullable: false),
                    is_emergency = table.Column<bool>(type: "boolean", nullable: false),
                    emergency_reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_consent_grants", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "consent_requests",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    staff_id = table.Column<Guid>(type: "uuid", nullable: false),
                    facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                    scope = table.Column<string>(type: "text", nullable: false),
                    purpose = table.Column<string>(type: "text", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    state = table.Column<string>(type: "text", nullable: false),
                    nonce = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    identity_subject = table.Column<string>(type: "text", nullable: true),
                    identity_full_name = table.Column<string>(type: "text", nullable: true),
                    identity_phone = table.Column<string>(type: "text", nullable: true),
                    approval_token_hash = table.Column<string>(type: "text", nullable: true),
                    approval_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: true),
                    otp_challenge_id = table.Column<Guid>(type: "uuid", nullable: true),
                    standing = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_consent_requests", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "otp_challenges",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    phone_number = table.Column<string>(type: "text", nullable: false),
                    purpose = table.Column<string>(type: "text", nullable: false),
                    subject_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code_hash = table.Column<string>(type: "text", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    consumed = table.Column<bool>(type: "boolean", nullable: false),
                    locked_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_otp_challenges", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "otp_send_windows",
                schema: "identity",
                columns: table => new
                {
                    phone_number = table.Column<string>(type: "text", nullable: false),
                    window_started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    send_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_otp_send_windows", x => x.phone_number);
                });

            migrationBuilder.CreateTable(
                name: "patient_identities",
                schema: "identity",
                columns: table => new
                {
                    subject = table.Column<string>(type: "text", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_patient_identities", x => x.subject);
                });

            migrationBuilder.CreateTable(
                name: "patients",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    fayda_id = table.Column<string>(type: "text", nullable: false),
                    normalized_fayda_id = table.Column<string>(type: "text", nullable: false),
                    full_name = table.Column<string>(type: "text", nullable: false),
                    date_of_birth = table.Column<DateOnly>(type: "date", nullable: false),
                    sex = table.Column<string>(type: "text", nullable: false),
                    phone = table.Column<string>(type: "text", nullable: false),
                    region = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_patients", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "staff_users",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    full_name = table.Column<string>(type: "text", nullable: false),
                    phone_number = table.Column<string>(type: "text", nullable: false),
                    normalized_phone = table.Column<string>(type: "text", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: false),
                    role = table.Column<string>(type: "text", nullable: false),
                    facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_staff_users", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_consent_grants_patient_facility_status_expires_at",
                schema: "identity",
                table: "consent_grants",
                columns: new[] { "patient_id", "facility_id", "status", "expires_at" });

            migrationBuilder.CreateIndex(
                name: "ix_consent_grants_patient_id_created_at",
                schema: "identity",
                table: "consent_grants",
                columns: new[] { "patient_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_consent_requests_patient_id",
                schema: "identity",
                table: "consent_requests",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "ix_consent_requests_status_expires_at",
                schema: "identity",
                table: "consent_requests",
                columns: new[] { "status", "expires_at" });

            migrationBuilder.CreateIndex(
                name: "ix_otp_challenges_expires_at",
                schema: "identity",
                table: "otp_challenges",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "ix_otp_challenges_phone_number_created_at",
                schema: "identity",
                table: "otp_challenges",
                columns: new[] { "phone_number", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_patient_identities_patient_id",
                schema: "identity",
                table: "patient_identities",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "ux_patients_normalized_fayda_id",
                schema: "identity",
                table: "patients",
                column: "normalized_fayda_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_staff_users_facility_id",
                schema: "identity",
                table: "staff_users",
                column: "facility_id");

            migrationBuilder.CreateIndex(
                name: "ux_staff_users_normalized_phone",
                schema: "identity",
                table: "staff_users",
                column: "normalized_phone",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "consent_grants",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "consent_requests",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "otp_challenges",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "otp_send_windows",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "patient_identities",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "patients",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "staff_users",
                schema: "identity");
        }
    }
}
