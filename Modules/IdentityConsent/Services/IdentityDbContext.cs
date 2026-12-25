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

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema(Schema);
        model.UseSnakeCaseNames();

        model.Entity<StaffUser>(entity =>
        {
            entity.ToTable("staff_users");
            entity.HasKey(u => u.Id).HasName("pk_staff_users");
            entity.Property(u => u.NormalizedPhone).IsRequired();
            entity.HasIndex(u => u.NormalizedPhone)
                .IsUnique()
                .HasDatabaseName("ux_staff_users_normalized_phone");
            entity.HasIndex(u => u.FacilityId)
                .HasDatabaseName("ix_staff_users_facility_id");
        });

        model.Entity<Patient>(entity =>
        {
            entity.ToTable("patients");
            entity.HasKey(p => p.Id).HasName("pk_patients");
            entity.Property(p => p.NormalizedFaydaId).IsRequired();
            entity.HasIndex(p => p.NormalizedFaydaId)
                .IsUnique()
                .HasDatabaseName("ux_patients_normalized_fayda_id");
        });

        model.Entity<ConsentRequest>(entity =>
        {
            entity.ToTable("consent_requests");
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
            entity.ToTable("consent_grants");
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
            entity.ToTable("otp_challenges");
            entity.HasKey(c => c.Id).HasName("pk_otp_challenges");
            entity.Property(c => c.Purpose).HasConversion<string>();
            entity.HasIndex(c => new { c.PhoneNumber, c.CreatedAt })
                .HasDatabaseName("ix_otp_challenges_phone_number_created_at");
            entity.HasIndex(c => c.ExpiresAt)
                .HasDatabaseName("ix_otp_challenges_expires_at");
        });

        model.Entity<OtpSendWindow>(entity =>
        {
            entity.ToTable("otp_send_windows");
            entity.HasKey(w => w.PhoneNumber).HasName("pk_otp_send_windows");
            entity.Property(w => w.PhoneNumber).ValueGeneratedNever();
        });

        model.Entity<PatientIdentity>(entity =>
        {
            entity.ToTable("patient_identities");
            entity.HasKey(i => i.Subject).HasName("pk_patient_identities");
            entity.Property(i => i.Subject).ValueGeneratedNever();
            entity.HasIndex(i => i.PatientId)
                .HasDatabaseName("ix_patient_identities_patient_id");
        });
    }
}
