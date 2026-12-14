using FydaHealth.Api.Modules.Facilities.DTOs;

namespace FydaHealth.Api.Modules.Facilities.Services;

public interface IFacilityService
{
    Task<(FacilityDto? Facility, string? Error)> RegisterFacilityAsync(CreateFacilityRequest request, CancellationToken cancellationToken = default);
    Task<(FacilityDto? Facility, string? Error)> ApproveFacilityAsync(Guid facilityId, CancellationToken cancellationToken = default);
    Task<(FacilityDto? Facility, string? Error)> RejectFacilityAsync(Guid facilityId, string reason, CancellationToken cancellationToken = default);
    Task<(FacilityDto? Facility, string? Error)> ChangeFacilityStatusAsync(Guid facilityId, string newStatus, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FacilityDto>> GetAllFacilitiesAsync(CancellationToken cancellationToken = default);
    Task<(FacilityDto? Facility, string? Error)> SuspendFacilityAsync(Guid facilityId, CancellationToken cancellationToken = default);
    Task<(FacilityDto? Facility, string? Error)> ReinstateFacilityAsync(Guid facilityId, CancellationToken cancellationToken = default);
}