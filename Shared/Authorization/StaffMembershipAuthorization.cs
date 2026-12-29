using FaydHealth.Api.Modules.IdentityConsent.Models;

namespace FaydHealth.Api.Shared.Authorization;

/// <summary>
/// Canonical check for whether a staff account may act at a facility. Access tokens
/// are short-lived snapshots, so sensitive cross-module actions re-read the account
/// and require an active account plus an active membership with at least one role.
/// </summary>
public static class StaffMembershipAuthorization
{
    public static bool HasActiveMembership(StaffUser? staff, Guid facilityId)
    {
        if (staff is null || !staff.IsActive)
        {
            return false;
        }

        var membership = staff.FindMembership(facilityId);
        return membership is not null
            && string.Equals(
                membership.Status,
                StaffMembershipStatuses.Active,
                StringComparison.Ordinal)
            && AuthorizationRoles.NormalizeStaffRoles(membership.Roles).Length > 0;
    }
}
