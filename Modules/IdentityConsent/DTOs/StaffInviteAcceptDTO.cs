using System.ComponentModel.DataAnnotations;

namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class StaffInviteAcceptDTO
{
    [Required]
    [Phone]
    public required string PhoneNumber { get; init; }

    [Required]
    [StringLength(128, MinimumLength = 6)]
    public required string InviteCode { get; init; }

    [Required]
    [MinLength(12)]
    [MaxLength(128)]
    public required string NewPassword { get; init; }
}
