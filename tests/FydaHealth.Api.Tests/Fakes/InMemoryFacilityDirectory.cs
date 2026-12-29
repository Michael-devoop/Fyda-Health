using FydaHealth.Api.Modules.Facilities.Services;

namespace FydaHealth.Api.Tests;

public sealed class InMemoryFacilityDirectory : IFacilityDirectory
{
    private readonly Dictionary<Guid, FacilitySummary> _facilities;

    public InMemoryFacilityDirectory(params FacilitySummary[] facilities)
    {
        _facilities = facilities.ToDictionary(facility => facility.FacilityId);
    }

    public Task<FacilitySummary?> GetAsync(
        Guid facilityId,
        CancellationToken cancellationToken = default)
    {
        _facilities.TryGetValue(facilityId, out var facility);
        return Task.FromResult(facility);
    }

    public void Update(Guid facilityId, string name, string type)
    {
        _facilities[facilityId] = new FacilitySummary(facilityId, name, type, "Verified");
    }

    public void SetStatus(Guid facilityId, string status)
    {
        var existing = _facilities[facilityId];
        _facilities[facilityId] = new FacilitySummary(existing.FacilityId, existing.Name, existing.Type, status);
    }
}
