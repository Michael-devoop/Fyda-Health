namespace FydaHealth.Api.Modules.ClinicalRecords.Models;

public enum EncounterStatus
{
    Open,
    InQueue,
    AwaitingDoctor,
    Closed
}

/// <summary>A patient visit (canonical API name: "visit"; legacy code name: encounter).
/// Findings, vitals, lab orders/results and attachments hang off the visit. Once
/// Closed (sealed), no new findings, orders, results or attachments are accepted;
/// corrections still arrive as addenda linked to the original entry (FR-403/FR-404).</summary>
public sealed class Encounter
{
    public Guid EncounterId { get; init; } = Guid.NewGuid();
    public Guid VisitId => EncounterId;
    public Guid PatientId { get; init; }
    public string DoctorId { get; set; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string IntakeBy { get; init; } = string.Empty;
    public Guid? FacilityHistoryId { get; init; }
    public bool FaydaVerified { get; init; }
    public bool OtpVerified { get; init; }
    public bool ConsentVerified { get; init; }
    public EncounterStatus Status { get; set; } = EncounterStatus.Open;
    public DateTimeOffset? RoutedAt { get; set; }
    public string RoutedBy { get; set; } = string.Empty;
    public DateTimeOffset? SealedAt { get; set; }
    public string SealedBy { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
