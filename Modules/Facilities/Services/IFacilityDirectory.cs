namespace FydaHealth.Api.Modules.Facilities.Services;

/// <summary>
/// Read-only facility metadata used by auth and consent flows. Kept separate from
/// IFacilityService so narrow consumers do not depend on facility administration.
/// </summary>
public interface IFacilityDirectory
{
    Task<FacilitySummary?> GetAsync(Guid facilityId, CancellationToken cancellationToken = default);
}

public sealed record FacilitySummary(
    Guid FacilityId,
    string Name,
    string Type,
    string Status);
