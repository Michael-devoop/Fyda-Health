using FydaHealth.Api.Data;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using Microsoft.EntityFrameworkCore;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

/// <summary>
/// Owns the `identity` schema in the shared fydahealth database: staff logins, patients,
/// OTP challenges and send windows, consent requests/grants and the Fayda identity map.
/// Migrations have their own history table inside the schema.
/// </summary>
public class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{
    public const string Schema = "identity";

    public DbSet<StaffUser> StaffUsers => Set<StaffUser>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<ConsentRequest> ConsentRequests => Set<ConsentRequest>();
    public DbSet<ConsentGrant> ConsentGrants => Set<ConsentGrant>();
    public DbSet<OtpChallenge> OtpChallenges => Set<OtpChallenge>();
    public DbSet<OtpSendWindow> OtpSendWindows => Set<OtpSendWindow>();
    public DbSet<PatientIdentity> PatientIdentities => Set<PatientIdentity>();
    public DbSet<StaffFacilityMembership> StaffFacilityMemberships => Set<StaffFacilityMembership>();
    public DbSet<StaffRefreshToken> StaffRefreshTokens => Set<StaffRefreshToken>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema(Schema);
        model.UseSnakeCaseNames();

        model.Entity<StaffUser>(entity =>
        {
            entity.ToTable("staff_users", table =>
            {
                table.HasCheckConstraint("ck_staff_users_normalized_phone_digits", "normalized_phone ~ '^[0-9]{7,}$'");
            });
            entity.HasKey(u => u.Id).HasName("pk_staff_users");
            entity.Property(u => u.NormalizedPhone).IsRequired();
            entity.Property(u => u.PasswordHash).IsRequired();
            entity.HasIndex(u => u.NormalizedPhone)
                .IsUnique()
                .HasDatabaseName("ux_staff_users_normalized_phone");
            entity.HasIndex(u => u.LicenseNumber)
                .IsUnique()
                .HasFilter("license_number IS NOT NULL")
                .HasDatabaseName("ux_staff_users_license_number");
        });

        model.Entity<StaffFacilityMembership>(entity =>
        {
            entity.ToTable("staff_facility_memberships", table =>
            {
                table.HasCheckConstraint(
                    "ck_staff_facility_memberships_roles_valid",
                    "cardinality(roles) > 0 AND array_position(roles, NULL) IS NULL AND roles <@ ARRAY['Receptionist','Doctor','Nurse','LabTechnician','Pharmacist','FacilityAdmin','Admin']::text[]");
                table.HasCheckConstraint(
                    "ck_staff_facility_memberships_status_valid",
                    "status IN ('PendingVerification','Active','Rejected','Suspended')");
                table.HasCheckConstraint(
                    "ck_staff_facility_memberships_facility_not_empty",
                    "facility_id <> '00000000-0000-0000-0000-000000000000'::uuid");
            });
            entity.HasKey(m => m.Id).HasName("pk_staff_facility_memberships");
            entity.Property(m => m.Roles).IsRequired().HasColumnType("text[]");
            entity.Property(m => m.Status).IsRequired();
            entity.HasOne(m => m.StaffUser)
                .WithMany(u => u.Memberships)
                .HasForeignKey(m => m.StaffUserId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_staff_facility_memberships_staff_user_id");
            entity.HasIndex(m => new { m.StaffUserId, m.FacilityId })
                .IsUnique()
                .HasDatabaseName("ux_staff_facility_memberships_staff_user_facility");
            entity.HasIndex(m => new { m.FacilityId, m.Status })
                .HasDatabaseName("ix_staff_facility_memberships_facility_id_status");
            entity.HasIndex(m => m.StaffUserId)
                .HasDatabaseName("ix_staff_facility_memberships_staff_user_id");
        });

        model.Entity<Patient>(entity =>
        {
            entity.ToTable("patients", table =>
            {
                table.HasCheckConstraint("ck_patients_normalized_fayda_id_digits", "normalized_fayda_id ~ '^[0-9]+$'");
            });
            entity.HasKey(p => p.Id).HasName("pk_patients");
            entity.Property(p => p.NormalizedFaydaId).IsRequired();
            entity.HasIndex(p => p.NormalizedFaydaId)
                .IsUnique()
                .HasDatabaseName("ux_patients_normalized_fayda_id");
        });

        model.Entity<ConsentRequest>(entity =>
        {
            entity.ToTable("consent_requests", table =>
            {
                table.HasCheckConstraint("ck_consent_requests_scope_valid", "scope IN ('FullHistory', 'Prescriptions', 'Encounter')");
                table.HasCheckConstraint("ck_consent_requests_status_valid", "status IN ('PendingFayda', 'Completing', 'AwaitingPatientApproval', 'Approving', 'PendingOtp', 'VerifyingOtp', 'Approved', 'Declined', 'Failed')");
                table.HasCheckConstraint("ck_consent_requests_purpose_not_blank", "btrim(purpose) <> ''");
                table.HasCheckConstraint("ck_consent_requests_expires_after_created", "expires_at > created_at");
            });
            entity.HasKey(r => r.Id).HasName("pk_consent_requests");
            entity.Property(r => r.Scope).HasConversion<string>();
            entity.Property(r => r.Status).HasConversion<string>();

            entity.HasIndex(r => new { r.Status, r.ExpiresAt })
                .HasDatabaseName("ix_consent_requests_status_expires_at");
            entity.HasIndex(r => r.PatientId)
                .HasDatabaseName("ix_consent_requests_patient_id");
        });

        model.Entity<ConsentGrant>(entity =>
        {
            entity.ToTable("consent_grants", table =>
            {
                table.HasCheckConstraint("ck_consent_grants_scope_valid", "scope IN ('FullHistory', 'Prescriptions', 'Encounter')");
                table.HasCheckConstraint("ck_consent_grants_status_valid", "status IN ('Pending', 'Active', 'Expired', 'Revoked')");
                table.HasCheckConstraint("ck_consent_grants_purpose_not_blank", "btrim(purpose) <> ''");
                table.HasCheckConstraint("ck_consent_grants_expires_after_created", "expires_at > created_at");
            });
            entity.HasKey(g => g.Id).HasName("pk_consent_grants");
            entity.Property(g => g.Scope).HasConversion<string>();
            entity.Property(g => g.Status).HasConversion<string>();

            entity.HasIndex(g => new { g.PatientId, g.FacilityId, g.Status, g.ExpiresAt })
                .HasDatabaseName("ix_consent_grants_patient_facility_status_expires_at");
            entity.HasIndex(g => new { g.PatientId, g.CreatedAt })
                .HasDatabaseName("ix_consent_grants_patient_id_created_at");
        });

        model.Entity<OtpChallenge>(entity =>
        {
            entity.ToTable("otp_challenges", table =>
            {
                table.HasCheckConstraint("ck_otp_challenges_phone_digits", "phone_number ~ '^[0-9]{7,}$'");
                table.HasCheckConstraint("ck_otp_challenges_purpose_valid", "purpose IN ('StaffMfa', 'PasswordReset', 'Consent', 'PatientLogin')");
                table.HasCheckConstraint("ck_otp_challenges_attempts_non_negative", "attempts >= 0");
                table.HasCheckConstraint("ck_otp_challenges_expires_after_created", "expires_at > created_at");
                table.HasCheckConstraint("ck_otp_challenges_code_hash_not_blank", "btrim(code_hash) <> ''");
            });
            entity.HasKey(c => c.Id).HasName("pk_otp_challenges");
            entity.Property(c => c.Purpose).HasConversion<string>();
            entity.HasIndex(c => new { c.PhoneNumber, c.CreatedAt })
                .HasDatabaseName("ix_otp_challenges_phone_number_created_at");
            entity.HasIndex(c => c.ExpiresAt)
                .HasDatabaseName("ix_otp_challenges_expires_at");
        });

        model.Entity<OtpSendWindow>(entity =>
        {
            entity.ToTable("otp_send_windows", table =>
            {
                table.HasCheckConstraint("ck_otp_send_windows_phone_digits", "phone_number ~ '^[0-9]{7,}$'");
                table.HasCheckConstraint("ck_otp_send_windows_send_count_range", "send_count >= 0 AND send_count <= 5");
            });
            entity.HasKey(w => w.PhoneNumber).HasName("pk_otp_send_windows");
            entity.Property(w => w.PhoneNumber).ValueGeneratedNever();
        });

        model.Entity<PatientIdentity>(entity =>
        {
            entity.ToTable("patient_identities", table =>
            {
                table.HasCheckConstraint("ck_patient_identities_subject_not_blank", "btrim(subject) <> ''");
            });
            entity.HasKey(i => i.Subject).HasName("pk_patient_identities");
            entity.Property(i => i.Subject).ValueGeneratedNever();
            entity.HasIndex(i => i.PatientId)
                .HasDatabaseName("ix_patient_identities_patient_id");
        });

        model.Entity<StaffRefreshToken>(entity =>
        {
            entity.ToTable("staff_refresh_tokens", table =>
            {
                table.HasCheckConstraint("ck_staff_refresh_tokens_token_hash_not_blank", "btrim(token_hash) <> ''");
                table.HasCheckConstraint("ck_staff_refresh_tokens_expires_after_created", "expires_at > created_at");
                table.HasCheckConstraint("ck_staff_refresh_tokens_roles_snapshot_valid", "cardinality(roles_snapshot) > 0");
            });
            entity.HasKey(t => t.Id).HasName("pk_staff_refresh_tokens");
            entity.Property(t => t.TokenHash).IsRequired();
            entity.Property(t => t.RolesSnapshot).IsRequired().HasColumnType("text[]");
            entity.HasIndex(t => t.TokenHash)
                .IsUnique()
                .HasDatabaseName("ux_staff_refresh_tokens_token_hash");
            entity.HasIndex(t => new { t.StaffUserId, t.CreatedAt })
                .HasDatabaseName("ix_staff_refresh_tokens_staff_user_id_created_at");
            entity.HasIndex(t => t.MembershipIdSnapshot)
                .HasDatabaseName("ix_staff_refresh_tokens_membership_id_snapshot");
            entity.HasIndex(t => t.FacilityIdSnapshot)
                .HasDatabaseName("ix_staff_refresh_tokens_facility_id_snapshot");
            entity.HasIndex(t => t.FamilyId)
                .HasDatabaseName("ix_staff_refresh_tokens_family_id");
            entity.HasIndex(t => t.ExpiresAt)
                .HasDatabaseName("ix_staff_refresh_tokens_expires_at");
            entity.HasIndex(t => t.ReplacedByTokenId)
                .HasDatabaseName("ix_staff_refresh_tokens_replaced_by_token_id");
        });
    }
}
