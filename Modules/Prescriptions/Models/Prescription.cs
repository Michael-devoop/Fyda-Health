namespace FaydaHealth.Prescriptions.Models;

/// <summary>
/// Rule 2 + FR-501..FR-504: a prescription supports full and partial dispensing across
/// items until every item reaches its prescribed quantity (Status → PartiallyDispensed →
/// Completed). Doctor-authored fields are immutable once created — corrections are new
/// entries, never edits. FR-502: always linked to a visit, patient, doctor and facility.
/// Patient/doctor display names are snapshots taken at issuing time; identity lives in
/// Dev 1's module and is never joined from here (cross-module access = API only).
/// The drug data on the items is snapshot too (name/strength/form/ATC) — the catalog
/// belongs to the Pharmacy module and is never joined from this module.
/// </summary>
public class Prescription
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid VisitId { get; set; }                 // FR-502: the visit this prescription belongs to (Dev 3)
    public Guid? FacilityId { get; set; }             // FR-502: inherited from the visit (or the doctor's token)

    public string? PatientName { get; set; }          // display snapshot — never re-joined from Users
    public string? DoctorName { get; set; }

    public PrescriptionStatus Status { get; set; } = PrescriptionStatus.Open;
    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; }

    public string? Notes { get; set; }                // FR-501
    public string? WarningsJson { get; set; }         // FR-410: allergy + interaction warnings captured at issue time

    public DateTime? CompletedAtUtc { get; set; }     // FR-604: stamped when fully dispensed
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancellationReason { get; set; }

    public List<PrescriptionItem> Items { get; set; } = [];
    public List<Dispensation> Dispensations { get; set; } = [];
    public List<MedicationSchedule> Schedules { get; set; } = [];
}
