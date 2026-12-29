using FydaHealth.Api.Modules.Staff.DTOs;
using FaydHealth.Api.Modules.IdentityConsent.DTOs;

namespace FydaHealth.Api.Modules.Staff.Services;

public interface IStaffService
{
    Task<(StaffDto? Staff, string? Error)> AddStaffAsync(Guid facilityId, CreateStaffRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StaffDto>> GetStaffByFacilityAsync(Guid facilityId, string? status, CancellationToken cancellationToken = default);
    Task<(StaffDto? Staff, string? Error)> VerifyStaffAsync(Guid staffId, VerifyStaffRequest request, Guid? verifiedBy = null, CancellationToken cancellationToken = default);
    Task<(StaffDto? Staff, string? Error)> ResendInvitationAsync(Guid staffId, Guid? facilityId, CancellationToken cancellationToken = default);
    Task<(StaffDto? Staff, string? Error)> GetStaffByIdAsync(Guid staffId, Guid? facilityId = null, CancellationToken cancellationToken = default);
    Task<(StaffDto? Staff, string? Error)> UpdateStaffAsync(Guid staffId, Guid? facilityId, UpdateStaffRequest request, CancellationToken cancellationToken = default);
    Task<(StaffDto? Staff, string? Error)> UpdateStaffRolesAsync(Guid staffId, Guid? facilityId, UpdateStaffRolesRequest request, bool callerIsAdmin, CancellationToken cancellationToken = default);
    Task<(StaffDto? Staff, string? Error)> DeactivateStaffAsync(Guid staffId, Guid? facilityId, CancellationToken cancellationToken = default);
    Task<(StaffDto? Staff, string? Error)> SuspendStaffAsync(Guid staffId, Guid? facilityId, CancellationToken cancellationToken = default);
    Task<(TemporaryPasswordResponseDTO? TemporaryPassword, string? Error)> IssueTemporaryPasswordAsync(Guid staffId, Guid? facilityId, CancellationToken cancellationToken = default);
}
