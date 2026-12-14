using System.ComponentModel.DataAnnotations;

namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public class LoginDTO
{
    [Required]
    [Phone]
    public required string PhoneNumber { get; init; }

    [Required]
    public required string Password { get; init; }
}
