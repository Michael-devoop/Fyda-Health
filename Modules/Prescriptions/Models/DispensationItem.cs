namespace FaydaHealth.Prescriptions.Models;

/// <summary>
/// FR-602/FR-603/FR-607: one per-item dispense record — quantity, batch, pharmacist and
/// time WITHOUT changing the prescription. FR-607: a generic substitute is recorded with
/// its reason while the original drug stays on the prescription item. The handed-out
/// drug's name/strength are SNAPSHOTS here (this module does not join the Pharmacy
/// module's tables), so every record stays readable forever.
/// </summary>
public class DispensationItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DispensationId { get; set; }
    public Guid PrescriptionItemId { get; set; }

    public Guid DispensedDrugId { get; set; }         // equals PrescriptionItem.DrugId unless substituted
    public string DispensedDrugName { get; set; } = "";   // snapshot of the drug actually handed out
    public string DispensedStrength { get; set; } = "";
    public int Quantity { get; set; }
    public string BatchNumber { get; set; } = "";
    public bool IsSubstitution { get; set; }
    public string? SubstitutionReason { get; set; }
    public DateTime DispensedAtUtc { get; set; } = DateTime.UtcNow;

    public Dispensation? Dispensation { get; set; }
    public PrescriptionItem? PrescriptionItem { get; set; }
}
