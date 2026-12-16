namespace FydaHealth.Api.Modules.Audit.Models;

/// <summary>
/// An audit event ingested from another module (Dev 4's AuditApiClient POST).
/// Matches the payload shape from FaydaHealth.Prescriptions and FaydaHealth.Pharmacy.
/// </summary>
public sealed class AuditIngestEvent
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid? ActorId { get; init; }
    public string? ActorRole { get; init; }
    public string Action { get; init; } = string.Empty;
    public Guid? PatientUserId { get; init; }
    public string? Detail { get; init; }
    public string? IpAddress { get; init; }
    public string Source { get; init; } = string.Empty;
    public DateTimeOffset OccurredAtUtc { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ReceivedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}