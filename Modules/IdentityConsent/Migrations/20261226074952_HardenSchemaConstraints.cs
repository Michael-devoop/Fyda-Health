using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FydaHealth.Api.Modules.IdentityConsent.Migrations
{
    /// <inheritdoc />
    public partial class HardenSchemaConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "ck_staff_users_normalized_phone_digits",
                schema: "identity",
                table: "staff_users",
                sql: "normalized_phone ~ '^[0-9]{7,}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_staff_users_role_not_blank",
                schema: "identity",
                table: "staff_users",
                sql: "btrim(role) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_patients_normalized_fayda_id_digits",
                schema: "identity",
                table: "patients",
                sql: "normalized_fayda_id ~ '^[0-9]+$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_patient_identities_subject_not_blank",
                schema: "identity",
                table: "patient_identities",
                sql: "btrim(subject) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_otp_send_windows_phone_digits",
                schema: "identity",
                table: "otp_send_windows",
                sql: "phone_number ~ '^[0-9]{7,}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_otp_send_windows_send_count_range",
                schema: "identity",
                table: "otp_send_windows",
                sql: "send_count >= 0 AND send_count <= 5");

            migrationBuilder.AddCheckConstraint(
                name: "ck_otp_challenges_attempts_non_negative",
                schema: "identity",
                table: "otp_challenges",
                sql: "attempts >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_otp_challenges_code_hash_not_blank",
                schema: "identity",
                table: "otp_challenges",
                sql: "btrim(code_hash) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_otp_challenges_expires_after_created",
                schema: "identity",
                table: "otp_challenges",
                sql: "expires_at > created_at");

            migrationBuilder.AddCheckConstraint(
                name: "ck_otp_challenges_phone_digits",
                schema: "identity",
                table: "otp_challenges",
                sql: "phone_number ~ '^[0-9]{7,}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_otp_challenges_purpose_valid",
                schema: "identity",
                table: "otp_challenges",
                sql: "purpose IN ('StaffMfa', 'PasswordReset', 'Consent', 'PatientLogin')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_consent_requests_expires_after_created",
                schema: "identity",
                table: "consent_requests",
                sql: "expires_at > created_at");

            migrationBuilder.AddCheckConstraint(
                name: "ck_consent_requests_purpose_not_blank",
                schema: "identity",
                table: "consent_requests",
                sql: "btrim(purpose) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_consent_requests_scope_valid",
                schema: "identity",
                table: "consent_requests",
                sql: "scope IN ('FullHistory', 'Prescriptions', 'Encounter')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_consent_requests_status_valid",
                schema: "identity",
                table: "consent_requests",
                sql: "status IN ('PendingFayda', 'Completing', 'AwaitingPatientApproval', 'Approving', 'PendingOtp', 'VerifyingOtp', 'Approved', 'Declined', 'Failed')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_consent_grants_expires_after_created",
                schema: "identity",
                table: "consent_grants",
                sql: "expires_at > created_at");

            migrationBuilder.AddCheckConstraint(
                name: "ck_consent_grants_purpose_not_blank",
                schema: "identity",
                table: "consent_grants",
                sql: "btrim(purpose) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_consent_grants_scope_valid",
                schema: "identity",
                table: "consent_grants",
                sql: "scope IN ('FullHistory', 'Prescriptions', 'Encounter')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_consent_grants_status_valid",
                schema: "identity",
                table: "consent_grants",
                sql: "status IN ('Pending', 'Active', 'Expired', 'Revoked')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_staff_users_normalized_phone_digits",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_staff_users_role_not_blank",
                schema: "identity",
                table: "staff_users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_patients_normalized_fayda_id_digits",
                schema: "identity",
                table: "patients");

            migrationBuilder.DropCheckConstraint(
                name: "ck_patient_identities_subject_not_blank",
                schema: "identity",
                table: "patient_identities");

            migrationBuilder.DropCheckConstraint(
                name: "ck_otp_send_windows_phone_digits",
                schema: "identity",
                table: "otp_send_windows");

            migrationBuilder.DropCheckConstraint(
                name: "ck_otp_send_windows_send_count_range",
                schema: "identity",
                table: "otp_send_windows");

            migrationBuilder.DropCheckConstraint(
                name: "ck_otp_challenges_attempts_non_negative",
                schema: "identity",
                table: "otp_challenges");

            migrationBuilder.DropCheckConstraint(
                name: "ck_otp_challenges_code_hash_not_blank",
                schema: "identity",
                table: "otp_challenges");

            migrationBuilder.DropCheckConstraint(
                name: "ck_otp_challenges_expires_after_created",
                schema: "identity",
                table: "otp_challenges");

            migrationBuilder.DropCheckConstraint(
                name: "ck_otp_challenges_phone_digits",
                schema: "identity",
                table: "otp_challenges");

            migrationBuilder.DropCheckConstraint(
                name: "ck_otp_challenges_purpose_valid",
                schema: "identity",
                table: "otp_challenges");

            migrationBuilder.DropCheckConstraint(
                name: "ck_consent_requests_expires_after_created",
                schema: "identity",
                table: "consent_requests");

            migrationBuilder.DropCheckConstraint(
                name: "ck_consent_requests_purpose_not_blank",
                schema: "identity",
                table: "consent_requests");

            migrationBuilder.DropCheckConstraint(
                name: "ck_consent_requests_scope_valid",
                schema: "identity",
                table: "consent_requests");

            migrationBuilder.DropCheckConstraint(
                name: "ck_consent_requests_status_valid",
                schema: "identity",
                table: "consent_requests");

            migrationBuilder.DropCheckConstraint(
                name: "ck_consent_grants_expires_after_created",
                schema: "identity",
                table: "consent_grants");

            migrationBuilder.DropCheckConstraint(
                name: "ck_consent_grants_purpose_not_blank",
                schema: "identity",
                table: "consent_grants");

            migrationBuilder.DropCheckConstraint(
                name: "ck_consent_grants_scope_valid",
                schema: "identity",
                table: "consent_grants");

            migrationBuilder.DropCheckConstraint(
                name: "ck_consent_grants_status_valid",
                schema: "identity",
                table: "consent_grants");
        }
    }
}
