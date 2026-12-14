namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class ConsentApprovalResponseDTO
{
    public required string Status { get; init; }
    public Guid? ConsentGrantId { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
    public string? PatientAccessToken { get; init; }
}
