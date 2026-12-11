namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class CreateConsentRequestResponseDTO
{
    public required Guid RequestId { get; init; }
    public required Uri FaydaLoginUrl { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
}
