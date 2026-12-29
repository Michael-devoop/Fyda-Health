namespace FaydaHealth.Pharmacy.Models;

/// <summary>
/// FR-803: the drug list is maintained AND versioned. One row is appended for every
/// catalog change (creation, edit, recall). Rows are immutable — the history answers
/// GET /api/v1/drugs/{drugId}/versions and lets auditors reconstruct what a doctor saw
/// when a prescription was written.
/// </summary>
public class DrugVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DrugId { get; set; }
    public int VersionNumber { get; set; }

    public string Name { get; set; } = "";
    public string Strength { get; set; } = "";
    public string Form { get; set; } = "";
    public string AtcCode { get; set; } = "";
    public string Status { get; set; } = "Active";
    public decimal PriceEtb { get; set; }
    public int RefillLimit { get; set; }
    public int MaxQuantityPerLine { get; set; }

    public string ChangeReason { get; set; } = "";    // required on every change (PUT body / recall)
    public Guid ChangedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
