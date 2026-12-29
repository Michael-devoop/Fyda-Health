using FaydHealth.Api.Shared.Authorization.Consent;

namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class ConsentApprovalPromptDTO
{
    public required string ApprovalToken { get; init; }
    public required string PatientName { get; init; }
    public required Guid FacilityId { get; init; }
    public required string FacilityName { get; init; }
    public required string FacilityType { get; init; }
    public required ConsentScope Scope { get; init; }
    public required string Purpose { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
}
