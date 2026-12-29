namespace FaydHealth.Api.Modules.IdentityConsent.Models;

/// <summary>
/// Facility-scoped assignment of a staff account. Roles and membership status are always
/// evaluated at one facility; assignments from different facilities are never merged.
/// </summary>
public sealed class StaffFacilityMembership
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StaffUserId { get; set; }
    public Guid FacilityId { get; set; }
    public List<string> Roles { get; set; } = [];
    public string Status { get; set; } = StaffMembershipStatuses.PendingVerification;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? VerifiedAt { get; set; }
    public Guid? VerifiedBy { get; set; }
    public DateTimeOffset? RejectedAt { get; set; }
    public string? RejectionReason { get; set; }
    public StaffUser? StaffUser { get; set; }
}

public static class StaffMembershipStatuses
{
    public const string PendingVerification = "PendingVerification";
    public const string Active = "Active";
    public const string Rejected = "Rejected";
    public const string Suspended = "Suspended";

    public static readonly string[] All =
    [
        PendingVerification,
        Active,
        Rejected,
        Suspended
    ];
}
