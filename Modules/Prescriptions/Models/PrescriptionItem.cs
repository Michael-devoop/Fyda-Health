namespace FaydaHealth.Prescriptions.Models;

/// <summary>
/// FR-501: one drug line on a prescription — drug, strength, form, dose, frequency,
/// duration, quantity and instructions. Name/strength/form/ATC are SNAPSHOTS taken from
/// the Pharmacy module's catalog (via its API) at prescribing time so the clinical
/// record never changes when the drug list is versioned (FR-803) — this module holds NO
/// Drug entity and NO FK into the pharmacy tables. DispensedQuantity accumulates across
/// partial dispenses (FR-603); prescribed fields never change. FR-506: MaxRefills
/// defaults from the drug's refill limit and RefillsUsed is informational for the
/// portal and follow-up scripts.
/// </summary>
public class PrescriptionItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PrescriptionId { get; set; }

    public Guid DrugId { get; set; }                  // reference into the Pharmacy module's catalog (API only)
    public string DrugName { get; set; } = "";        // FR-501 snapshot
    public string Strength { get; set; } = "";
    public string Form { get; set; } = "";
    public string AtcCode { get; set; } = "";         // FR-505 codes, snapshotted for the history view

    public string Dose { get; set; } = "";            // e.g. "1 tablet"
    public string Frequency { get; set; } = "";       // e.g. "3 times a day"
    public int DurationDays { get; set; }
    public int Quantity { get; set; }
    public int DispensedQuantity { get; set; }
    public string? Instructions { get; set; }

    public int MaxRefills { get; set; }               // FR-506 (default from the drug's RefillLimit)
    public int RefillsUsed { get; set; }              // informational — see README, refill interpretation

    public List<DispensationItem> DispensationItems { get; set; } = [];
    public List<MedicationSchedule> Schedules { get; set; } = [];
}
