namespace FydaHealth.Api.Modules.Intake.Models;

public sealed class Patient
{
    public Guid PatientId { get; init; } = Guid.NewGuid();
    public string FaydaId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string Sex { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
