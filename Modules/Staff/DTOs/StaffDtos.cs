namespace FydaHealth.Api.Modules.Staff.DTOs;

public class CreateStaffRequest
{
    public string FullName { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    /// <summary>Primary canonical staff role. Retained for single-role clients.</summary>
    public string Role { get; set; } = string.Empty;
    /// <summary>Optional complete canonical role set for multi-role staff.</summary>
    public IReadOnlyList<string>? Roles { get; set; }
    public string? Specialty { get; set; }
    public string ContactPhone { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
}

public class StaffDto
{
    public Guid StaffId { get; set; }
    public Guid MembershipId { get; set; }
    public Guid FacilityId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public IReadOnlyList<string> Roles { get; set; } = [];
    public string LicenseNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Specialty { get; set; }
    public string ContactPhone { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    /// <summary>Approved, but has not set a password yet.</summary>
    public bool InvitationPending { get; set; }
    /// <summary>The change was saved but the invitation SMS could not be sent.</summary>
    public bool InvitationSmsFailed { get; set; }
}

public class VerifyStaffRequest
{
    public bool IsApproved { get; set; }
    public string? RejectionReason { get; set; }
    /// <summary>Required when the StaffUser has pending memberships at more than one facility.</summary>
    public Guid? FacilityId { get; set; }
}

public class UpdateStaffRequest
{
    public string FullName { get; set; } = string.Empty;
    public string? Specialty { get; set; }
    public string ContactPhone { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    public Guid? FacilityId { get; set; }
}

public class UpdateStaffRolesRequest
{
    /// <summary>Primary canonical staff role. Retained for single-role clients.</summary>
    public string Role { get; set; } = string.Empty;
    public IReadOnlyList<string>? Roles { get; set; }
    public Guid? FacilityId { get; set; }
}
