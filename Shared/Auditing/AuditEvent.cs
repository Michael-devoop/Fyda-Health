namespace FaydHealth.Api.Shared.Auditing;

public sealed record AuditEvent(
    Guid Id,
    DateTimeOffset OccurredAt,
    string Action,
    string Outcome,
    Guid? ActorId,
    string? ActorRole,
    Guid? PatientId,
    Guid? FacilityId,
    Guid? ConsentId,
    Guid? ConsentRequestId,
    string? Details)
{
    public static AuditEvent Create(
        DateTimeOffset occurredAt,
        string action,
        string outcome,
        Guid? actorId = null,
        string? actorRole = null,
        Guid? patientId = null,
        Guid? facilityId = null,
        Guid? consentId = null,
        Guid? consentRequestId = null,
        string? details = null) =>
        new(Guid.NewGuid(), occurredAt, action, outcome, actorId, actorRole, patientId, facilityId, consentId, consentRequestId, details);
}
