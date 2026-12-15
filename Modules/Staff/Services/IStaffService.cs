using FydaHealth.Api.Modules.Staff.DTOs;

namespace FydaHealth.Api.Modules.Staff.Services;

public interface IStaffService
{
    Task<(StaffDto? Staff, string? Error)> AddStaffAsync(Guid facilityId, CreateStaffRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StaffDto>> GetStaffByFacilityAsync(Guid facilityId, string? status, CancellationToken cancellationToken = default);
    Task<(StaffDto? Staff, string? Error)> VerifyStaffAsync(Guid staffId, VerifyStaffRequest request, CancellationToken cancellationToken = default);
    Task<StaffDto?> GetStaffByIdAsync(Guid staffId, CancellationToken cancellationToken = default);
    Task<(StaffDto? Staff, string? Error)> UpdateStaffAsync(Guid staffId, UpdateStaffRequest request, CancellationToken cancellationToken = default);
    Task<(StaffDto? Staff, string? Error)> UpdateStaffRolesAsync(Guid staffId, UpdateStaffRolesRequest request, CancellationToken cancellationToken = default);
    Task<(StaffDto? Staff, string? Error)> DeactivateStaffAsync(Guid staffId, CancellationToken cancellationToken = default);
}