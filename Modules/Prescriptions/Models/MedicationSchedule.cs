namespace FaydaHealth.Prescriptions.Models;

/// <summary>
/// FR-605 + FR-703: pharmacist/doctor-registered dose schedule (times per day, gap
/// between doses, duration, food instructions) forming part of the patient's
/// centralized drug-taking history. PUT semantics: the previously active schedule for an
/// item is superseded (SupersededAtUtc stamped, never deleted) and a new row is written —
/// the drug-taking history is append-only.
/// </summary>
public class MedicationSchedule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PrescriptionId { get; set; }
    public Guid PrescriptionItemId { get; set; }
    public Guid PatientId { get; set; }

    public int TimesPerDay { get; set; }
    public int GapHours { get; set; }
    public int DurationDays { get; set; }
    public DateTime StartDateUtc { get; set; }
    public DateTime EndDateUtc { get; set; }
    public string FoodInstructions { get; set; } = "";   // e.g. "After meals"
    public string? Notes { get; set; }

    public Guid CreatedById { get; set; }                // pharmacist or doctor (token identity)
    public string? CreatedByName { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SupersededAtUtc { get; set; }       // stamped when a newer schedule replaces this one

    public Prescription? Prescription { get; set; }
    public PrescriptionItem? PrescriptionItem { get; set; }
}
