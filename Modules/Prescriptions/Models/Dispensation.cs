namespace FaydaHealth.Prescriptions.Models;

/// <summary>
/// FR-602 + FR-606: one dispensing act against a prescription — who, when, which batch,
/// which items. Rows are IMMUTABLE: there is no update or delete path anywhere in the
/// module. The prescription itself is never modified by dispensing (only its status and
/// the item DispensedQuantity counters move). Stock is NOT stored here — the decrement
/// happens in the Pharmacy module over its stock-issue API.
/// </summary>
public class Dispensation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PrescriptionId { get; set; }
    public Guid PharmacistId { get; set; }            // always the token identity
    public string? PharmacistName { get; set; }       // display snapshot
    public Guid? FacilityId { get; set; }             // dispensing facility (token claim when present)
    public string? BatchNumber { get; set; }          // header-level batch (per-item overrides allowed)
    public DateTime DispensedAtUtc { get; set; } = DateTime.UtcNow;

    public string ItemsJson { get; set; } = "[]";     // immutable human-readable snapshot of the lines
    public string? LowStockWarnings { get; set; }

    public Prescription? Prescription { get; set; }
    public List<DispensationItem> DispensationItems { get; set; } = [];
}
