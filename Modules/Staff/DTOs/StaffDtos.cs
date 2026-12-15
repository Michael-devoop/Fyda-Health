namespace FydaHealth.Api.Modules.Staff.DTOs;

public class CreateStaffRequest
{
    public string FullName { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty; // Doctor, Nurse, Pharmacist, LabTechnician
    public string? Specialty { get; set; }
    public string ContactPhone { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
}

public class StaffDto
{
    public Guid StaffId { get; set; }
    public Guid FacilityId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public class VerifyStaffRequest
{
    public bool IsApproved { get; set; }
    public string? RejectionReason { get; set; }
}

public class UpdateStaffRequest
{
    public string FullName { get; set; } = string.Empty;
    public string? Specialty { get; set; }
    public string ContactPhone { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
}

public class UpdateStaffRolesRequest
{
    public string Role { get; set; } = string.Empty;
}