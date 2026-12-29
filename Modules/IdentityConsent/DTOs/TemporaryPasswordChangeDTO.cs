using System.ComponentModel.DataAnnotations;

namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class TemporaryPasswordChangeDTO
{
    [Required]
    [Phone]
    public required string PhoneNumber { get; init; }

    [Required]
    public required string TemporaryPassword { get; init; }

    [Required]
    [MinLength(12)]
    [MaxLength(128)]
    public required string NewPassword { get; init; }
}
