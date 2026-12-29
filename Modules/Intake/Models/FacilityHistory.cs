namespace FydaHealth.Api.Modules.Intake.Models;

/// <summary>One history per patient per facility (FR-415, FR-420). Created by intake
/// only when none exists for that (patient, facility); never by a read.</summary>
public sealed class FacilityHistory
{
    public Guid HistoryId { get; init; } = Guid.NewGuid();
    public Guid PatientId { get; init; }
    public string FacilityId { get; init; } = string.Empty;
    public string NormalizedFacilityId { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset LastVisitAt { get; set; } = DateTimeOffset.UtcNow;
}
