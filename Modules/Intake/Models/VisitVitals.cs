namespace FydaHealth.Api.Modules.Intake.Models;

/// <summary>Nurse-recorded observations for a visit (FR-417). Append-only.</summary>
public sealed record VisitVitals
{
    public Guid VitalsId { get; init; } = Guid.NewGuid();
    public Guid VisitId { get; init; }
    public Guid EncounterId => VisitId;
    public string FacilityId { get; init; } = string.Empty;
    public string RecordedBy { get; init; } = string.Empty;
    public decimal? WeightKg { get; init; }
    public decimal? HeightCm { get; init; }
    public int? SystolicMmHg { get; init; }
    public int? DiastolicMmHg { get; init; }
    public decimal? TemperatureC { get; init; }
    public int? PulseBpm { get; init; }
    public decimal? OxygenSaturationPct { get; init; }
    public DateTimeOffset RecordedAt { get; init; } = DateTimeOffset.UtcNow;
    public string Hash { get; init; } = string.Empty;
}
