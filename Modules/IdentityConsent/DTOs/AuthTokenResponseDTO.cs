namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class AuthTokenResponseDTO
{
    public required string AccessToken { get; init; }
    public required string TokenType { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
    public required string Role { get; init; }
    public Guid? FacilityId { get; init; }
}
