namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class TemporaryPasswordResponseDTO
{
    public required string TemporaryPassword { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
}
