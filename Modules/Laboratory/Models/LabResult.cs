namespace FydaHealth.Api.Modules.Laboratory.Models;

public sealed record LabResult
{
    public Guid LabId { get; init; } = Guid.NewGuid();
    public Guid OrderId { get; init; }
    public Guid EncounterId { get; init; }
    public string DoctorId { get; init; } = string.Empty;
    public string TechnicianId { get; init; } = string.Empty;
    public string Test { get; init; } = string.Empty;
    public string Value { get; init; } = string.Empty;
    public string Unit { get; init; } = string.Empty;
    public string RefRange { get; init; } = string.Empty;
    public string Status { get; init; } = "Final";
    public string? ReportUri { get; init; }
    public Guid? CorrectionOfResultId { get; init; }
    public string CorrectionReason { get; init; } = string.Empty;
    public string Hash { get; init; } = string.Empty;
    public DateTimeOffset RecordedAt { get; init; } = DateTimeOffset.UtcNow;
}
