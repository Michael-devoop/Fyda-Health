using FaydaHealth.Prescriptions.Models;
using FaydaHealth.Prescriptions.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// THIS module's own DbContext — it owns exactly these six tables and queries no other
/// module's data (cross-module access is API-only: consent, visits, audit, notifications
/// and the Pharmacy module's drug catalog/stock). There are deliberately NO foreign keys
/// to users, visits or drugs — patient, doctor, pharmacist, facility and drug identity
/// are plain Guid columns with display-name snapshots. In the standalone API the
/// database is a private SQLite file; when merged into the host app, register this
/// context (or add the DbSets + pairings to the host context) with the host's provider.
/// </summary>
public class PrescriptionDbContext(DbContextOptions<PrescriptionDbContext> options) : DbContext(options)
{
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();
    public DbSet<Dispensation> Dispensations => Set<Dispensation>();
    public DbSet<DispensationItem> DispensationItems => Set<DispensationItem>();
    public DbSet<MedicationSchedule> MedicationSchedules => Set<MedicationSchedule>();
    public DbSet<AuditOutboxEntry> AuditOutbox => Set<AuditOutboxEntry>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Intra-module relationships only.
        model.Entity<Prescription>()
            .HasMany(p => p.Items).WithOne()               // no back-navigation — items are decoupled
            .HasForeignKey(i => i.PrescriptionId)
            .OnDelete(DeleteBehavior.Cascade);

        model.Entity<Prescription>()
            .HasMany(p => p.Dispensations).WithOne(d => d.Prescription!).HasForeignKey(d => d.PrescriptionId)
            .OnDelete(DeleteBehavior.Restrict);           // dispensations are immutable — never cascade away

        model.Entity<Prescription>()
            .HasMany(p => p.Schedules).WithOne(s => s.Prescription!).HasForeignKey(s => s.PrescriptionId)
            .OnDelete(DeleteBehavior.Cascade);

        model.Entity<Dispensation>()
            .HasMany(d => d.DispensationItems).WithOne(di => di.Dispensation!).HasForeignKey(di => di.DispensationId)
            .OnDelete(DeleteBehavior.Cascade);

        model.Entity<DispensationItem>()
            .HasOne(di => di.PrescriptionItem).WithMany(pi => pi.DispensationItems)
            .HasForeignKey(di => di.PrescriptionItemId)
            .OnDelete(DeleteBehavior.Restrict);

        model.Entity<MedicationSchedule>()
            .HasOne(s => s.PrescriptionItem).WithMany(pi => pi.Schedules)
            .HasForeignKey(s => s.PrescriptionItemId)
            .OnDelete(DeleteBehavior.Restrict);

        // Helpful indexes (work-list and history queries).
        model.Entity<Prescription>().HasIndex(p => new { p.PatientId, p.Status });
        model.Entity<Prescription>().HasIndex(p => p.VisitId);
        model.Entity<PrescriptionItem>().HasIndex(i => i.PrescriptionId);
        model.Entity<DispensationItem>().HasIndex(di => di.PrescriptionItemId);
        model.Entity<MedicationSchedule>().HasIndex(s => new { s.PatientId, s.SupersededAtUtc });
        model.Entity<AuditOutboxEntry>().HasIndex(e => e.OccurredAtUtc);

        // Status enums are stored as strings so history stays readable (FR-503).
        model.Entity<Prescription>().Property(p => p.Status).HasConversion<string>();
    }
}
