namespace FydaHealth.Api.Modules.Audit.Models;

/// <summary>
/// Persisted audit event in audit.audit_events. Both identity/consent events emitted via
/// IAuditLogger and events ingested from other modules through POST /api/v1/audit/events
/// land in this append-only table; `source` identifies the producing module.
/// </summary>
public sealed class AuditEventRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset OccurredAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ReceivedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public string Source { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;
    public Guid? ActorId { get; set; }
    public string? ActorRole { get; set; }
    public Guid? PatientId { get; set; }
    public Guid? FacilityId { get; set; }
    public Guid? ConsentId { get; set; }
    public Guid? ConsentRequestId { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
}
