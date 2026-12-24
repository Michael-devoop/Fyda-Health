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
            entity.ToTable("prescriptions");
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
            entity.ToTable("prescription_items");
            entity.HasKey(i => i.Id).HasName("pk_prescription_items");

            entity.HasIndex(i => i.PrescriptionId)
                .HasDatabaseName("ix_prescription_items_prescription_id");
        });

        model.Entity<Dispensation>(entity =>
        {
            entity.ToTable("dispensations");
            entity.HasKey(d => d.Id).HasName("pk_dispensations");

            entity.HasIndex(d => d.PrescriptionId)
                .HasDatabaseName("ix_dispensations_prescription_id");
        });

        model.Entity<DispensationItem>(entity =>
        {
            entity.ToTable("dispensation_items");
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
            entity.ToTable("medication_schedules");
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
            entity.ToTable("audit_outbox");
            entity.HasKey(e => e.Id).HasName("pk_audit_outbox");

            entity.HasIndex(e => e.OccurredAtUtc)
                .HasDatabaseName("ix_audit_outbox_occurred_at_utc");
        });
    }
}
