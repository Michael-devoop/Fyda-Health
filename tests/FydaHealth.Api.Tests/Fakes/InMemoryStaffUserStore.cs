using System.Collections.Concurrent;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Shared.Authorization;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public sealed class InMemoryStaffUserStore : IStaffUserStore
{
    private readonly ConcurrentDictionary<Guid, StaffUser> _users = new();

    public Task<StaffUser?> FindByPhoneAsync(string phoneNumber, CancellationToken cancellationToken = default)
    {
        var normalized = IdentityNormalization.NormalizePhone(phoneNumber);
        return Task.FromResult(_users.Values.FirstOrDefault(
            user => string.Equals(user.NormalizedPhone, normalized, StringComparison.Ordinal)));
    }

    public Task<StaffUser?> GetAsync(Guid staffId, CancellationToken cancellationToken = default)
    {
        _users.TryGetValue(staffId, out var user);
        return Task.FromResult(user);
    }

    public Task AddAsync(StaffUser user, CancellationToken cancellationToken = default)
    {
        Normalize(user);
        _users[user.Id] = user;
        return Task.CompletedTask;
    }

    public Task UpdateAsync(StaffUser user, CancellationToken cancellationToken = default)
    {
        Normalize(user);
        _users[user.Id] = user;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<StaffUser>> ListAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<StaffUser>>(_users.Values.ToList());

    private static void Normalize(StaffUser user)
    {
        user.NormalizedPhone = IdentityNormalization.NormalizePhone(user.PhoneNumber);
        foreach (var membership in user.Memberships)
        {
            membership.StaffUserId = user.Id;
            if (membership.Id == Guid.Empty)
            {
                membership.Id = Guid.NewGuid();
            }

            membership.Roles = AuthorizationRoles.NormalizeStaffRoles(membership.Roles).ToList();
            if (!StaffMembershipStatuses.All.Contains(membership.Status, StringComparer.Ordinal))
            {
                membership.Status = StaffMembershipStatuses.PendingVerification;
            }
        }
    }
}
