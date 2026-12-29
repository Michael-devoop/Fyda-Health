namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class MfaChallengeResponseDTO
{
    public required Guid ChallengeId { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }

    /// <summary>
    /// Active facility memberships available to the staff account at this MFA step.
    /// Multi-facility accounts must submit the selected FacilityId with the MFA code.
    /// </summary>
    public IReadOnlyList<StaffFacilityChoiceDTO> Facilities { get; init; } = [];

    public bool RequiresFacilitySelection => Facilities.Count > 1;
}
