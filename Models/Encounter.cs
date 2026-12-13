namespace FydaHealth.Api.Models;

public enum EncounterStatus
{
    Open,
    AwaitingDoctor,
    Closed
}

public sealed class Encounter
{
    public Guid EncounterId { get; init; } = Guid.NewGuid();
    public Guid PatientId { get; init; }
    public string DoctorId { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
    public EncounterStatus Status { get; set; } = EncounterStatus.Open;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
