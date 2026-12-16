namespace FydaHealth.Api.Modules.PatientPortal.Models;

public sealed class PatientPreferences
{
    public Guid PatientId { get; init; }
    public string Language { get; set; } = "en";        // en | am
    public bool SmsNotifications { get; set; } = true;
    public bool EmailNotifications { get; set; } = true;
    public bool InAppNotifications { get; set; } = true;
    public string? Timezone { get; set; } = "Africa/Addis_Ababa";
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}