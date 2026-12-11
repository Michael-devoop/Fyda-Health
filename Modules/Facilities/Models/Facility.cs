namespace FydaHealth.Api.Modules.Facilities.Models;

public class Facility
{
    public Guid FacilityId { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // Hospital, Clinic, Pharmacy
    public string LicenseNumber { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    
    // The crucial status for FR-203
    public string Status { get; set; } = "Pending"; // Pending, Verified, Rejected, Suspended
    public string? RejectionReason { get; set; }
    
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? VerifiedAt { get; set; }
}