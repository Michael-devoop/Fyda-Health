using System.ComponentModel.DataAnnotations;

namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class PasswordResetCompleteDTO
{
    [Required]
    public required Guid ChallengeId { get; init; }

    [Required]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "The verification code must be 6 digits.")]
    public required string Code { get; init; }

    [Required]
    [MinLength(12)]
    [MaxLength(128)]
    public required string NewPassword { get; init; }
}
