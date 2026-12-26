using FydaHealth.Api.Data;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.Intake.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace FydaHealth.Api.Modules.ClinicalRecords.Services;

/// <summary>
/// Owns the `clinical` schema in the shared fydahealth database: per-facility intake
/// histories, visits/encounters, vitals, append-only clinical entries and addenda,
/// immutable attachments, clinical notifications, and the SHA-256 hash-chained clinical
/// audit log. The patient and consent records are canonical in the `identity` schema and
/// are reached through IPatientStore and IConsentChecker rather than duplicated here.
/// </summary>
public class ClinicalDbContext(DbContextOptions<ClinicalDbContext> options) : DbContext(options)
{
    public const string Schema = "clinical";

    public DbSet<FacilityHistory> FacilityHistories => Set<FacilityHistory>();
    public DbSet<Encounter> Encounters => Set<Encounter>();
    public DbSet<VisitVitals> Vitals => Set<VisitVitals>();
    public DbSet<ClinicalEntry> ClinicalEntries => Set<ClinicalEntry>();
    public DbSet<Addendum> Addenda => Set<Addendum>();
    public DbSet<VisitAttachment> Attachments => Set<VisitAttachment>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ClinicalNotification> ClinicalNotifications => Set<ClinicalNotification>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema(Schema);
        model.UseSnakeCaseNames();

        model.Entity<FacilityHistory>(entity =>
        {
            entity.ToTable("facility_histories", table =>
            {
                table.HasCheckConstraint("ck_facility_histories_patient_not_empty", "patient_id <> '00000000-0000-0000-0000-000000000000'");
                table.HasCheckConstraint("ck_facility_histories_facility_not_blank", "btrim(facility_id) <> '' AND btrim(normalized_facility_id) <> ''");
            });
            entity.HasKey(history => history.HistoryId).HasName("pk_facility_histories");
            entity.Property(history => history.FacilityId).IsRequired();
            entity.Property(history => history.NormalizedFacilityId).IsRequired();

            entity.HasIndex(history => new { history.PatientId, history.NormalizedFacilityId })
                .IsUnique()
                .HasDatabaseName("ux_facility_histories_patient_id_normalized_facility_id");
            entity.HasIndex(history => history.PatientId)
                .HasDatabaseName("ix_facility_histories_patient_id");
        });

        model.Entity<Encounter>(entity =>
        {
            entity.ToTable("encounters", table =>
            {
                table.HasCheckConstraint("ck_encounters_status_valid", "status IN ('Open', 'InQueue', 'AwaitingDoctor', 'Closed')");
                table.HasCheckConstraint("ck_encounters_patient_not_empty", "patient_id <> '00000000-0000-0000-0000-000000000000'");
                table.HasCheckConstraint("ck_encounters_facility_not_blank", "btrim(facility_id) <> ''");
            });
            entity.HasKey(encounter => encounter.EncounterId).HasName("pk_encounters");
            entity.Ignore(encounter => encounter.VisitId);
            entity.Property(encounter => encounter.Status).HasConversion<string>();

            entity.HasOne<FacilityHistory>()
                .WithMany()
                .HasForeignKey(encounter => encounter.FacilityHistoryId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_encounters_facility_histories_facility_history_id");

            entity.HasIndex(encounter => new { encounter.PatientId, encounter.CreatedAt })
                .HasDatabaseName("ix_encounters_patient_id_created_at");
            entity.HasIndex(encounter => new { encounter.DoctorId, encounter.Status })
                .HasDatabaseName("ix_encounters_doctor_id_status");
            entity.HasIndex(encounter => encounter.FacilityHistoryId)
                .HasDatabaseName("ix_encounters_facility_history_id");
            entity.HasIndex(encounter => new { encounter.PatientId, encounter.FacilityId })
                .HasDatabaseName("ix_encounters_patient_id_facility_id");
        });

        model.Entity<VisitVitals>(entity =>
        {
            entity.ToTable("visit_vitals", table =>
            {
                table.HasCheckConstraint("ck_visit_vitals_weight_range", "weight_kg IS NULL OR (weight_kg >= 0.1 AND weight_kg <= 500)");
                table.HasCheckConstraint("ck_visit_vitals_height_range", "height_cm IS NULL OR (height_cm >= 10 AND height_cm <= 300)");
                table.HasCheckConstraint("ck_visit_vitals_systolic_range", "systolic_mm_hg IS NULL OR (systolic_mm_hg >= 50 AND systolic_mm_hg <= 300)");
                table.HasCheckConstraint("ck_visit_vitals_diastolic_range", "diastolic_mm_hg IS NULL OR (diastolic_mm_hg >= 30 AND diastolic_mm_hg <= 200)");
                table.HasCheckConstraint("ck_visit_vitals_bp_relationship", "systolic_mm_hg IS NULL OR diastolic_mm_hg IS NULL OR systolic_mm_hg > diastolic_mm_hg");
                table.HasCheckConstraint("ck_visit_vitals_temperature_range", "temperature_c IS NULL OR (temperature_c >= 25 AND temperature_c <= 45)");
                table.HasCheckConstraint("ck_visit_vitals_pulse_range", "pulse_bpm IS NULL OR (pulse_bpm >= 20 AND pulse_bpm <= 250)");
                table.HasCheckConstraint("ck_visit_vitals_oxygen_range", "oxygen_saturation_pct IS NULL OR (oxygen_saturation_pct >= 50 AND oxygen_saturation_pct <= 100)");
            });
            entity.HasKey(vitals => vitals.VitalsId).HasName("pk_visit_vitals");
            entity.Ignore(vitals => vitals.EncounterId);

            entity.Property(vitals => vitals.WeightKg).HasPrecision(10, 2);
            entity.Property(vitals => vitals.HeightCm).HasPrecision(10, 2);
            entity.Property(vitals => vitals.TemperatureC).HasPrecision(10, 2);
            entity.Property(vitals => vitals.OxygenSaturationPct).HasPrecision(10, 2);

            entity.HasOne<Encounter>()
                .WithMany()
                .HasForeignKey(vitals => vitals.VisitId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_visit_vitals_encounters_visit_id");

            entity.HasIndex(vitals => new { vitals.VisitId, vitals.RecordedAt })
                .HasDatabaseName("ix_visit_vitals_visit_id_recorded_at");
        });

        model.Entity<ClinicalEntry>(entity =>
        {
            entity.ToTable("clinical_entries", table =>
            {
                table.HasCheckConstraint("ck_clinical_entries_sequence_positive", "sequence >= 1");
                table.HasCheckConstraint("ck_clinical_entries_required_text_not_blank", "btrim(type) <> '' AND btrim(author_id) <> '' AND btrim(facility_id) <> '' AND btrim(hash) <> ''");
            });
            entity.HasKey(entry => entry.EntryId).HasName("pk_clinical_entries");
            entity.Ignore(entry => entry.VisitId);

            entity.Property(entry => entry.Allergies)
                .HasColumnType("text[]")
                .Metadata.SetValueComparer(StringArrayComparer);
            entity.Property(entry => entry.Procedures)
                .HasColumnType("text[]")
                .Metadata.SetValueComparer(StringArrayComparer);
            entity.Property(entry => entry.Sequence).ValueGeneratedNever();

            entity.HasOne<Encounter>()
                .WithMany()
                .HasForeignKey(entry => entry.EncounterId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_clinical_entries_encounters_encounter_id");

            entity.HasIndex(entry => entry.Sequence)
                .IsUnique()
                .HasDatabaseName("ux_clinical_entries_sequence");
            entity.HasIndex(entry => new { entry.EncounterId, entry.CreatedAt })
                .HasDatabaseName("ix_clinical_entries_encounter_id_created_at");
            entity.HasIndex(entry => new { entry.FacilityId, entry.CreatedAt })
                .HasDatabaseName("ix_clinical_entries_facility_id_created_at");
        });

        model.Entity<Addendum>(entity =>
        {
            entity.ToTable("addenda", table =>
            {
                table.HasCheckConstraint("ck_addenda_required_text_not_blank", "btrim(content) <> '' AND btrim(author_id) <> '' AND btrim(facility_id) <> ''");
            });
            entity.HasKey(addendum => addendum.AddendumId).HasName("pk_addenda");

            entity.HasOne<ClinicalEntry>()
                .WithMany()
                .HasForeignKey(addendum => addendum.TargetEntryId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_addenda_clinical_entries_target_entry_id");

            entity.HasIndex(addendum => new { addendum.TargetEntryId, addendum.CreatedAt })
                .HasDatabaseName("ix_addenda_target_entry_id_created_at");
        });

        model.Entity<VisitAttachment>(entity =>
        {
            entity.ToTable("visit_attachments", table =>
            {
                table.HasCheckConstraint("ck_visit_attachments_file_not_blank", "btrim(file_name) <> '' AND btrim(sha256) <> '' AND btrim(uploaded_by) <> '' AND btrim(facility_id) <> ''");
                table.HasCheckConstraint("ck_visit_attachments_size_range", "size_bytes > 0 AND size_bytes <= 10485760");
                table.HasCheckConstraint("ck_visit_attachments_content_size_matches", "octet_length(content) = size_bytes");
            });
            entity.HasKey(attachment => attachment.AttachmentId).HasName("pk_visit_attachments");
            entity.Ignore(attachment => attachment.EncounterId);
            entity.Property(attachment => attachment.Content).HasColumnType("bytea");

            entity.HasOne<Encounter>()
                .WithMany()
                .HasForeignKey(attachment => attachment.VisitId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_visit_attachments_encounters_visit_id");

            entity.HasIndex(attachment => new { attachment.VisitId, attachment.UploadedAt })
                .HasDatabaseName("ix_visit_attachments_visit_id_uploaded_at");
        });

        model.Entity<AuditLog>(entity =>
        {
            entity.ToTable("clinical_audit_logs", table =>
            {
                table.HasCheckConstraint("ck_clinical_audit_logs_sequence_positive", "sequence >= 1");
                table.HasCheckConstraint("ck_clinical_audit_logs_required_text_not_blank", "btrim(action) <> '' AND btrim(resource) <> '' AND btrim(result) <> '' AND btrim(hash) <> ''");
            });
            entity.HasKey(audit => audit.AuditId).HasName("pk_clinical_audit_logs");
            entity.Property(audit => audit.Sequence).ValueGeneratedNever();

            entity.HasIndex(audit => audit.Sequence)
                .IsUnique()
                .HasDatabaseName("ux_clinical_audit_logs_sequence");
            entity.HasIndex(audit => audit.Timestamp)
                .HasDatabaseName("ix_clinical_audit_logs_timestamp");
            entity.HasIndex(audit => new { audit.Actor, audit.Timestamp })
                .HasDatabaseName("ix_clinical_audit_logs_actor_timestamp");
            entity.HasIndex(audit => new { audit.Action, audit.Timestamp })
                .HasDatabaseName("ix_clinical_audit_logs_action_timestamp");
            entity.HasIndex(audit => new { audit.Resource, audit.Timestamp })
                .HasDatabaseName("ix_clinical_audit_logs_resource_timestamp");
        });

        model.Entity<ClinicalNotification>(entity =>
        {
            entity.ToTable("clinical_notifications", table =>
            {
                table.HasCheckConstraint("ck_clinical_notifications_type_valid", "type IN ('DoctorQueue', 'LabResultReady', 'VisitRouted')");
                table.HasCheckConstraint("ck_clinical_notifications_recipient_and_message_not_blank", "btrim(recipient_id) <> '' AND btrim(message) <> ''");
            });
            entity.HasKey(notification => notification.NotificationId).HasName("pk_clinical_notifications");
            entity.Property(notification => notification.Type).HasConversion<string>();

            entity.HasOne<Encounter>()
                .WithMany()
                .HasForeignKey(notification => notification.VisitId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_clinical_notifications_encounters_visit_id");

            entity.HasIndex(notification => new { notification.RecipientId, notification.CreatedAt })
                .HasDatabaseName("ix_clinical_notifications_recipient_id_created_at");
            entity.HasIndex(notification => new { notification.PatientId, notification.CreatedAt })
                .HasDatabaseName("ix_clinical_notifications_patient_id_created_at");
            entity.HasIndex(notification => notification.VisitId)
                .HasDatabaseName("ix_clinical_notifications_visit_id");
        });
    }

    private static readonly ValueComparer<string[]> StringArrayComparer = new(
        (left, right) => left == null ? right == null : right != null && left.SequenceEqual(right),
        value => value.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),
        value => value.ToArray());
}
