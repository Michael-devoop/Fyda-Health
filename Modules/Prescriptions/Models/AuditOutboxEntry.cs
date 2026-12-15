namespace FaydaHealth.Prescriptions.Models;

/// <summary>
/// FR-606 durability net: when the audit API (Dev 5) cannot be reached, the audit event
/// is parked here by AuditApiClient and flushed by AuditOutboxFlusher until the API
/// accepts it. Nothing that must be permanently logged is ever dropped.
/// </summary>
public class AuditOutboxEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? ActorId { get; set; }
    public string? ActorRole { get; set; }
    public string Action { get; set; } = "";
    public Guid? PatientUserId { get; set; }
    public string? Detail { get; set; }
    public string? IpAddress { get; set; }
    public string Source { get; set; } = "prescriptions";
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;

    public int AttemptCount { get; set; }
    public DateTime? LastAttemptAtUtc { get; set; }
    public string? LastError { get; set; }
}
