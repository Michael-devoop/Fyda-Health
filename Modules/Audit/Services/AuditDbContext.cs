using FydaHealth.Api.Data;
using FydaHealth.Api.Modules.Audit.Models;
using Microsoft.EntityFrameworkCore;

namespace FydaHealth.Api.Modules.Audit.Services;

/// <summary>
/// Owns the `audit` schema in the shared fydahealth database. Audit events are append-only;
/// alerts reference their triggering event and exports record requested report metadata.
/// Migrations keep their history table inside the schema.
/// </summary>
public class AuditDbContext(DbContextOptions<AuditDbContext> options) : DbContext(options)
{
    public const string Schema = "audit";

    public DbSet<AuditEventRecord> AuditEvents => Set<AuditEventRecord>();
    public DbSet<AuditAlert> AuditAlerts => Set<AuditAlert>();
    public DbSet<AuditExportRecord> AuditExports => Set<AuditExportRecord>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema(Schema);
        model.UseSnakeCaseNames();

        model.Entity<AuditEventRecord>(entity =>
        {
            entity.ToTable("audit_events", table =>
            {
                table.HasCheckConstraint("ck_audit_events_action_not_blank", "btrim(action) <> ''");
            });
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

        model.Entity<AuditAlert>(entity =>
        {
            entity.ToTable("audit_alerts", table =>
            {
                table.HasCheckConstraint("ck_audit_alerts_severity_valid", "severity IN ('Low', 'Medium', 'High')");
                table.HasCheckConstraint("ck_audit_alerts_status_valid", "status IN ('Open', 'Acknowledged', 'Resolved')");
                table.HasCheckConstraint("ck_audit_alerts_title_not_blank", "btrim(title) <> ''");
            });
            entity.HasKey(alert => alert.AlertId).HasName("pk_audit_alerts");

            entity.HasOne<AuditEventRecord>()
                .WithMany()
                .HasForeignKey(alert => alert.RelatedEventId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_audit_alerts_audit_events_related_event_id");

            entity.HasIndex(alert => alert.CreatedAtUtc)
                .HasDatabaseName("ix_audit_alerts_created_at_utc");
            entity.HasIndex(alert => new { alert.Status, alert.CreatedAtUtc })
                .HasDatabaseName("ix_audit_alerts_status_created_at_utc");
            entity.HasIndex(alert => alert.RelatedEventId)
                .HasDatabaseName("ix_audit_alerts_related_event_id");
        });

        model.Entity<AuditExportRecord>(entity =>
        {
            entity.ToTable("audit_exports", table =>
            {
                table.HasCheckConstraint("ck_audit_exports_status_valid", "status IN ('Pending', 'Completed', 'Failed')");
                table.HasCheckConstraint("ck_audit_exports_event_count_non_negative", "event_count >= 0");
            });
            entity.HasKey(export => export.ExportId).HasName("pk_audit_exports");

            entity.HasIndex(export => export.RequestedAtUtc)
                .HasDatabaseName("ix_audit_exports_requested_at_utc");
        });
    }
}
