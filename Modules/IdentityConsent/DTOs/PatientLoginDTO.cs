using System.ComponentModel.DataAnnotations;

namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class PatientLoginDTO
{
    [Required]
    [RegularExpression(@"^\d{12,19}$", ErrorMessage = "Fayda ID must be 12 to 19 digits.")]
    public required string FaydaId { get; init; }
}
