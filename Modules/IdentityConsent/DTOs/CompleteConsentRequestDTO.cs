using System.ComponentModel.DataAnnotations;

namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class CompleteConsentRequestDTO
{
    [Required]
    public required string Code { get; init; }

    [Required]
    public required string State { get; init; }
}
