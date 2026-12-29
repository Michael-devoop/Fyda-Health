namespace FydaHealth.Api.Modules.Staff.Models;

public class Staff
{
    public Guid StaffId { get; set; } = Guid.NewGuid();
    
    // Links the staff to a facility (FR-305)
    public Guid FacilityId { get; set; } 
    
    public string FullName { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    
    // Doctor, Nurse, Pharmacist, LabTechnician
    public string Role { get; set; } = string.Empty; 
    
    // Optional for doctors (FR-301)
    public string? Specialty { get; set; }
    
    public string ContactPhone { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;

    // FR-302: Must start as Inactive until verified
    public string Status { get; set; } = "Inactive"; // Inactive, Active, Suspended
    
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? VerifiedAt { get; set; }
    public string? RejectionReason { get; set; }
}