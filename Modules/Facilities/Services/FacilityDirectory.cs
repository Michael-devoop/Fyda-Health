using FydaHealth.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace FydaHealth.Api.Modules.Facilities.Services;

public sealed class FacilityDirectory(AppDbContext db) : IFacilityDirectory
{
    public async Task<FacilitySummary?> GetAsync(
        Guid facilityId,
        CancellationToken cancellationToken = default)
    {
        return await db.Facilities
            .AsNoTracking()
            .Where(facility => facility.FacilityId == facilityId)
            .Select(facility => new FacilitySummary(
                facility.FacilityId,
                facility.Name,
                facility.Type,
                facility.Status))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
