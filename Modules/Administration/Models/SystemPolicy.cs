namespace FydaHealth.Api.Modules.Administration.Models;

public class SystemPolicy
{
    public Guid PolicyId { get; set; } = Guid.NewGuid();
    public string PolicyName { get; set; } = string.Empty; // e.g., "OtpExpiryMinutes", "ConsentDurationMinutes"
    public string PolicyValue { get; set; } = string.Empty; // e.g., "5", "15"
    public string Description { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string UpdatedBy { get; set; } = string.Empty; // Track who changed it
}