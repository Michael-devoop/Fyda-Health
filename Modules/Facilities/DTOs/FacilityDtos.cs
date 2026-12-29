namespace FydaHealth.Api.Modules.Facilities.DTOs;

public class CreateFacilityRequest
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // Hospital, Clinic, Pharmacy
    public string LicenseNumber { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
}

public class FacilityDto
{
    public Guid FacilityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
public class RejectFacilityRequest
{
    public string Reason { get; set; } = string.Empty;
}