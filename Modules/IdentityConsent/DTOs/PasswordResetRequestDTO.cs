using System.ComponentModel.DataAnnotations;

namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class PasswordResetRequestDTO
{
    [Required]
    [Phone]
    public required string PhoneNumber { get; init; }
}
