using FydaHealth.Api.Data;
using FydaHealth.Api.Modules.Audit.Models;
using Microsoft.EntityFrameworkCore;

namespace FydaHealth.Api.Modules.Audit.Services;

/// <summary>
/// Owns the `audit` schema in the shared fydahealth database. Audit events are append-only;
/// migrations keep their history table inside the schema.
/// </summary>
public class AuditDbContext(DbContextOptions<AuditDbContext> options) : DbContext(options)
{
    public const string Schema = "audit";

    public DbSet<AuditEventRecord> AuditEvents => Set<AuditEventRecord>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema(Schema);
        model.UseSnakeCaseNames();

        model.Entity<AuditEventRecord>(entity =>
        {
            entity.ToTable("audit_events");
            entity.HasKey(e => e.Id).HasName("pk_audit_events");

            entity.HasIndex(e => e.OccurredAtUtc)
                .HasDatabaseName("ix_audit_events_occurred_at_utc");
            entity.HasIndex(e => new { e.PatientId, e.OccurredAtUtc })
                .HasDatabaseName("ix_audit_events_patient_id_occurred_at_utc");
            entity.HasIndex(e => new { e.ActorId, e.OccurredAtUtc })
                .HasDatabaseName("ix_audit_events_actor_id_occurred_at_utc");
            entity.HasIndex(e => new { e.Source, e.OccurredAtUtc })
                .HasDatabaseName("ix_audit_events_source_occurred_at_utc");
            entity.HasIndex(e => e.Action)
                .HasDatabaseName("ix_audit_events_action");
        });
    }
}
