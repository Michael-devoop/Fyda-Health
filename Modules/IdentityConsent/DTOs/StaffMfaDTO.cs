using System.ComponentModel.DataAnnotations;

namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class StaffMfaDTO
{
    [Required]
    public required Guid ChallengeId { get; init; }

    [Required]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "The verification code must be 6 digits.")]
    public required string Code { get; init; }

    /// <summary>
    /// Selected facility membership. Required when the account has more than one active
    /// facility membership; optional when only one membership is active.
    /// </summary>
    public Guid? FacilityId { get; init; }
}
