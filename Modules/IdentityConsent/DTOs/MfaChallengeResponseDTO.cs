namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class MfaChallengeResponseDTO
{
    public required Guid ChallengeId { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
}
