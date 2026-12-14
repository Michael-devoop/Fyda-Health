using FaydHealth.Api.Modules.IdentityConsent.Models;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public interface IStaffUserStore
{
    Task<StaffUser?> FindByPhoneAsync(string phoneNumber, CancellationToken cancellationToken = default);
    Task<StaffUser?> GetAsync(Guid staffId, CancellationToken cancellationToken = default);
    Task AddAsync(StaffUser user, CancellationToken cancellationToken = default);
    Task UpdateAsync(StaffUser user, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StaffUser>> ListAsync(CancellationToken cancellationToken = default);
}
