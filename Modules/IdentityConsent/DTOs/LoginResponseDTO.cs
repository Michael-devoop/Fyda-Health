namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public class LoginResponseDTO
{
    public required string ChallengeId { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
}
