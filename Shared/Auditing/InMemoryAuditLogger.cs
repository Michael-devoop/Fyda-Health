using System.Collections.Concurrent;

namespace FaydHealth.Api.Shared.Auditing;

public sealed class InMemoryAuditLogger(ILogger<InMemoryAuditLogger> logger) : IAuditLogger
{
    private readonly ConcurrentQueue<AuditEvent> _events = new();

    public IReadOnlyCollection<AuditEvent> Events => _events.ToArray();

    public Task RecordAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default)
    {
        _events.Enqueue(auditEvent);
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

        return Task.CompletedTask;
    }
}
