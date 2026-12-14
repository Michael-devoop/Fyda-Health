using FaydHealth.Api.Shared.Authorization.Consent;

namespace FaydHealth.Api.Modules.IdentityConsent.Models;

public class ConsentGrant
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid PatientId { get; set; }
    public required Guid FacilityId { get; set; }
    public required ConsentScope Scope { get; set; }
    public required string Purpose { get; set; }
    public required string FaydaSubject { get; set; }
    public required DateTimeOffset IdentityVerifiedAt { get; set; }
    public required DateTimeOffset ExpiresAt { get; set; }
    public required ConsentStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? RevokedAt { get; set; }
    public bool IsStanding { get; init; }
    public bool IsEmergency { get; init; }
    public string? EmergencyReason { get; init; }
}
