namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class AuthTokenResponseDTO
{
    public required string AccessToken { get; init; }
    public required string TokenType { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
    public required string Role { get; init; }
    public IReadOnlyList<string> Roles { get; init; } = [];
    public Guid? FacilityId { get; init; }
    public string? FacilityName { get; init; }
    public string? FacilityType { get; init; }
    public string? FullName { get; init; }
    public string? PhoneNumber { get; init; }
    public string? RefreshToken { get; init; }
    public DateTimeOffset? RefreshTokenExpiresAt { get; init; }
}
