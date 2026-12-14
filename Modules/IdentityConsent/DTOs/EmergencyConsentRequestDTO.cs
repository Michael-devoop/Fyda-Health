using System.ComponentModel.DataAnnotations;
using FaydHealth.Api.Shared.Authorization.Consent;

namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class EmergencyConsentRequestDTO
{
    [Required]
    [RegularExpression(@"^\d{12,19}$", ErrorMessage = "Fayda ID must be 12 to 19 digits.")]
    public required string FaydaId { get; init; }

    [Required]
    [StringLength(200)]
    public required string Purpose { get; init; }

    [EnumDataType(typeof(ConsentScope))]
    public required ConsentScope Scope { get; init; }

    [Required]
    [StringLength(500, MinimumLength = 10)]
    public required string Reason { get; init; }
}
