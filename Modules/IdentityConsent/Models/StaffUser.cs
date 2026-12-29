using System.ComponentModel.DataAnnotations.Schema;

namespace FaydHealth.Api.Modules.IdentityConsent.Models;

public sealed class StaffUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string FullName { get; set; }
    public required string PhoneNumber { get; set; }
    /// <summary>Digits-only copy of PhoneNumber, used for indexed exact lookups.</summary>
    public string NormalizedPhone { get; set; } = string.Empty;
    /// <summary>
    /// PBKDF2 hash of the account password. Invitation-pending accounts have an empty hash
    /// and must accept their one-time SMS invite before a password can be used to sign in.
    /// </summary>
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public string? LicenseNumber { get; set; }
    public string? Specialty { get; set; }
    public string? ContactEmail { get; set; }

    /// <summary>Interim fallback only: a single-use temporary password must be changed before login.</summary>
    public bool MustChangePassword { get; set; }
    public DateTimeOffset? TemporaryPasswordExpiresAt { get; set; }

    /// <summary>SHA-256 hash of the one-time SMS invite code; the plaintext is never stored.</summary>
    public string? InviteCodeHash { get; set; }
    public DateTimeOffset? InviteExpiresAt { get; set; }
    public DateTimeOffset? InviteConsumedAt { get; set; }

    /// <summary>
    /// Facility-scoped assignments. Staff admin and authentication operate on these
    /// memberships; roles and status at one facility never grant access at another.
    /// </summary>
    public List<StaffFacilityMembership> Memberships { get; set; } = [];

    public StaffFacilityMembership? FindMembership(Guid facilityId) =>
        Memberships.FirstOrDefault(membership => membership.FacilityId == facilityId);

    [NotMapped]
    public IEnumerable<StaffFacilityMembership> ActiveMemberships =>
        Memberships.Where(membership => string.Equals(
            membership.Status,
            StaffMembershipStatuses.Active,
            StringComparison.Ordinal));
}
