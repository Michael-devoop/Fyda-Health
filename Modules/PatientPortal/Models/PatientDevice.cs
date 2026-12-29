namespace FydaHealth.Api.Modules.PatientPortal.Models;

public sealed class PatientDevice
{
    public Guid DeviceId { get; init; } = Guid.NewGuid();
    public Guid PatientId { get; init; }
    public string DeviceToken { get; init; } = string.Empty;
    public string Platform { get; init; } = "unknown";   // ios | android | web
    public string? Label { get; set; }
    public DateTimeOffset RegisteredAtUtc { get; init; } = DateTimeOffset.UtcNow;
}