using System.ComponentModel.DataAnnotations;

namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class ApproveConsentRequestDTO
{
    [Required]
    public required string ApprovalToken { get; init; }
    public required bool Approved { get; init; }
}
