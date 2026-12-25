using FaydHealth.Api.Shared.Authorization.Consent;

namespace FaydHealth.Api.Modules.IdentityConsent.Models;

public class ConsentGrant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required Guid PatientId { get; set; }
    public required Guid FacilityId { get; set; }
    public required ConsentScope Scope { get; set; }
    public required string Purpose { get; set; }
    public required string FaydaSubject { get; set; }
    public required DateTimeOffset IdentityVerifiedAt { get; set; }
    public required DateTimeOffset ExpiresAt { get; set; }
    public required ConsentStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? RevokedAt { get; set; }
    public bool IsStanding { get; set; }
    public bool IsEmergency { get; set; }
    public string? EmergencyReason { get; set; }
}
