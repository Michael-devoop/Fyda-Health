namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class StaffFacilityChoiceDTO
{
    public required Guid FacilityId { get; init; }
    public required string FacilityName { get; init; }
    public required string FacilityType { get; init; }
}
