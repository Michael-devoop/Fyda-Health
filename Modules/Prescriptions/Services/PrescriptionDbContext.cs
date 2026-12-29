using FydaHealth.Api.Data;
using FaydaHealth.Prescriptions.Models;
using Microsoft.EntityFrameworkCore;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// THIS module's own DbContext — it owns exactly these six tables and queries no other
/// module's data (cross-module access is API-only: consent, visits, audit, notifications
/// and the Pharmacy module's drug catalog/stock). There are deliberately NO foreign keys
/// to users, visits or drugs — patient, doctor, pharmacist, facility and drug identity
/// are plain Guid columns with display-name snapshots. Tables live in the `prescriptions`
/// schema of the shared fydahealth PostgreSQL database; migrations are kept in this
/// context's own history table.
/// </summary>
public class PrescriptionDbContext(DbContextOptions<PrescriptionDbContext> options) : DbContext(options)
{
    public const string Schema = "prescriptions";

    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();
    public DbSet<Dispensation> Dispensations => Set<Dispensation>();
    public DbSet<DispensationItem> DispensationItems => Set<DispensationItem>();
    public DbSet<MedicationSchedule> MedicationSchedules => Set<MedicationSchedule>();
    public DbSet<AuditOutboxEntry> AuditOutbox => Set<AuditOutboxEntry>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema(Schema);
        model.UseSnakeCaseNames();

        model.Entity<Prescription>(entity =>
        {
            entity.ToTable("prescriptions", table =>
            {
                table.HasCheckConstraint("ck_prescriptions_status_valid", "status IN ('Open', 'PartiallyDispensed', 'Completed', 'Cancelled')");
                table.HasCheckConstraint("ck_prescriptions_dates_valid", "expires_at_utc > issued_at_utc");
                table.HasCheckConstraint("ck_prescriptions_patient_not_empty", "patient_id <> '00000000-0000-0000-0000-000000000000'");
            });
            entity.HasKey(p => p.Id).HasName("pk_prescriptions");

            // Intra-module relationships only.
            entity.HasMany(p => p.Items).WithOne()               // no back-navigation — items are decoupled
                .HasForeignKey(i => i.PrescriptionId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_prescription_items_prescription_id");

            entity.HasMany(p => p.Dispensations).WithOne(d => d.Prescription!)
                .HasForeignKey(d => d.PrescriptionId)
                .OnDelete(DeleteBehavior.Restrict)               // dispensations are immutable — never cascade away
                .HasConstraintName("fk_dispensations_prescription_id");

            entity.HasMany(p => p.Schedules).WithOne(s => s.Prescription!)
                .HasForeignKey(s => s.PrescriptionId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_medication_schedules_prescription_id");

            // Status enums are stored as strings so history stays readable (FR-503).
            entity.Property(p => p.Status).HasConversion<string>();

            // Work-list, visit-history and expiry-sweeper queries.
            entity.HasIndex(p => new { p.PatientId, p.Status })
                .HasDatabaseName("ix_prescriptions_patient_id_status");
            entity.HasIndex(p => p.VisitId)
                .HasDatabaseName("ix_prescriptions_visit_id");
            entity.HasIndex(p => new { p.Status, p.ExpiresAtUtc })
                .HasDatabaseName("ix_prescriptions_status_expires_at_utc");

            // Rule 2 / one OPEN prescription per visit, enforced by PostgreSQL so
            // concurrent create requests can never both win (Service maps 23505 -> 409).
            entity.HasIndex(p => p.VisitId)
                .IsUnique()
                .HasFilter("status IN ('Open', 'PartiallyDispensed')")
                .HasDatabaseName("ux_prescriptions_visit_id_active");
        });

        model.Entity<PrescriptionItem>(entity =>
        {
            entity.ToTable("prescription_items", table =>
            {
                table.HasCheckConstraint("ck_prescription_items_duration_range", "duration_days >= 1 AND duration_days <= 365");
                table.HasCheckConstraint("ck_prescription_items_quantity_range", "quantity >= 1 AND quantity <= 500");
                table.HasCheckConstraint("ck_prescription_items_dispensed_range", "dispensed_quantity >= 0 AND dispensed_quantity <= quantity");
                table.HasCheckConstraint("ck_prescription_items_refills_range", "max_refills >= 0 AND max_refills <= 12");
                table.HasCheckConstraint("ck_prescription_items_refills_used_range", "refills_used >= 0 AND refills_used <= max_refills");
            });
            entity.HasKey(i => i.Id).HasName("pk_prescription_items");

            entity.HasIndex(i => i.PrescriptionId)
                .HasDatabaseName("ix_prescription_items_prescription_id");
        });

        model.Entity<Dispensation>(entity =>
        {
            entity.ToTable("dispensations", table =>
            {
                table.HasCheckConstraint("ck_dispensations_batch_not_blank", "batch_number IS NULL OR btrim(batch_number) <> ''");
            });
            entity.HasKey(d => d.Id).HasName("pk_dispensations");

            entity.HasIndex(d => d.PrescriptionId)
                .HasDatabaseName("ix_dispensations_prescription_id");
        });

        model.Entity<DispensationItem>(entity =>
        {
            entity.ToTable("dispensation_items", table =>
            {
                table.HasCheckConstraint("ck_dispensation_items_quantity_range", "quantity >= 1 AND quantity <= 500");
                table.HasCheckConstraint("ck_dispensation_items_batch_not_blank", "btrim(batch_number) <> ''");
                table.HasCheckConstraint("ck_dispensation_items_substitution_reason", "is_substitution = false OR (substitution_reason IS NOT NULL AND btrim(substitution_reason) <> '')");
            });
            entity.HasKey(di => di.Id).HasName("pk_dispensation_items");

            entity.HasOne(di => di.Dispensation).WithMany(d => d.DispensationItems)
                .HasForeignKey(di => di.DispensationId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_dispensation_items_dispensation_id");

            entity.HasOne(di => di.PrescriptionItem).WithMany(pi => pi.DispensationItems)
                .HasForeignKey(di => di.PrescriptionItemId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_dispensation_items_prescription_item_id");

            entity.HasIndex(di => di.DispensationId)
                .HasDatabaseName("ix_dispensation_items_dispensation_id");
            entity.HasIndex(di => di.PrescriptionItemId)
                .HasDatabaseName("ix_dispensation_items_prescription_item_id");
        });

        model.Entity<MedicationSchedule>(entity =>
        {
            entity.ToTable("medication_schedules", table =>
            {
                table.HasCheckConstraint("ck_medication_schedules_times_per_day_range", "times_per_day >= 1 AND times_per_day <= 24");
                table.HasCheckConstraint("ck_medication_schedules_gap_hours_range", "gap_hours >= 1 AND gap_hours <= 72");
                table.HasCheckConstraint("ck_medication_schedules_duration_range", "duration_days >= 1 AND duration_days <= 365");
                table.HasCheckConstraint("ck_medication_schedules_dates_valid", "end_date_utc > start_date_utc");
            });
            entity.HasKey(s => s.Id).HasName("pk_medication_schedules");

            entity.HasOne(s => s.PrescriptionItem).WithMany(pi => pi.Schedules)
                .HasForeignKey(s => s.PrescriptionItemId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_medication_schedules_prescription_item_id");

            entity.HasIndex(s => new { s.PatientId, s.SupersededAtUtc })
                .HasDatabaseName("ix_medication_schedules_patient_id_superseded_at_utc");
            entity.HasIndex(s => s.PrescriptionItemId)
                .HasDatabaseName("ix_medication_schedules_prescription_item_id");
            entity.HasIndex(s => s.PrescriptionId)
                .HasDatabaseName("ix_medication_schedules_prescription_id");
        });

        model.Entity<AuditOutboxEntry>(entity =>
        {
            entity.ToTable("audit_outbox", table =>
            {
                table.HasCheckConstraint("ck_audit_outbox_attempt_count_non_negative", "attempt_count >= 0");
                table.HasCheckConstraint("ck_audit_outbox_action_not_blank", "btrim(action) <> ''");
            });
            entity.HasKey(e => e.Id).HasName("pk_audit_outbox");

            entity.HasIndex(e => e.OccurredAtUtc)
                .HasDatabaseName("ix_audit_outbox_occurred_at_utc");
        });
    }
}
