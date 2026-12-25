using FaydHealth.Api.Shared.Auditing;
using FydaHealth.Api.Modules.Audit.Models;
using Microsoft.EntityFrameworkCore;

namespace FydaHealth.Api.Modules.Audit.Services;

/// <summary>
/// PostgreSQL-backed IAuditLogger for identity/consent events plus a read seam used by
/// the patient portal access log. Uses a DbContext factory so singleton services can log
/// without holding a scoped DbContext.
/// </summary>
public sealed class AuditEventStore(
    IDbContextFactory<AuditDbContext> dbFactory,
    ILogger<AuditEventStore> logger,
    TimeProvider timeProvider) : IAuditLogger, IAuditLogReader
{
    public async Task RecordAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.AuditEvents.Add(ToRecord(auditEvent, timeProvider.GetUtcNow()));
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "audit {Action} {Outcome} actor={ActorId} patient={PatientId} facility={FacilityId} consent={ConsentId} request={RequestId} details={Details}",
            auditEvent.Action,
            auditEvent.Outcome,
            auditEvent.ActorId,
            auditEvent.PatientId,
            auditEvent.FacilityId,
            auditEvent.ConsentId,
            auditEvent.ConsentRequestId,
            auditEvent.Details);
    }

    public async Task<IReadOnlyList<AuditEvent>> GetByPatientAsync(
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var rows = await db.AuditEvents
            .AsNoTracking()
            .Where(e => e.PatientId == patientId && e.Source == AuditSources.IdentityConsent)
            .OrderByDescending(e => e.OccurredAtUtc)
            .ToListAsync(cancellationToken);
        return rows.Select(ToAuditEvent).ToList();
    }

    internal static AuditEventRecord ToRecord(AuditEvent auditEvent, DateTimeOffset receivedAtUtc) => new()
    {
        Id = auditEvent.Id,
        OccurredAtUtc = auditEvent.OccurredAt,
        ReceivedAtUtc = receivedAtUtc,
        Source = AuditSources.IdentityConsent,
        Action = auditEvent.Action,
        Outcome = auditEvent.Outcome,
        ActorId = auditEvent.ActorId,
        ActorRole = auditEvent.ActorRole,
        PatientId = auditEvent.PatientId,
        FacilityId = auditEvent.FacilityId,
        ConsentId = auditEvent.ConsentId,
        ConsentRequestId = auditEvent.ConsentRequestId,
        Details = auditEvent.Details
    };

    internal static AuditEvent ToAuditEvent(AuditEventRecord record) => new(
        record.Id,
        record.OccurredAtUtc,
        record.Action,
        record.Outcome,
        record.ActorId,
        record.ActorRole,
        record.PatientId,
        record.FacilityId,
        record.ConsentId,
        record.ConsentRequestId,
        record.Details);
}
