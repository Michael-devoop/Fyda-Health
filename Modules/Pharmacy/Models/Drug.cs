namespace FaydaHealth.Pharmacy.Models;

/// <summary>
/// The pharmacy's catalog — FR-505 (super-admin managed: name, strength, form, codes),
/// FR-506 (refill limit and maximum quantity per prescription line), FR-608 (expired or
/// recalled drugs cannot be dispensed) and FR-803 (every catalog change is versioned —
/// see DrugVersion). Stock is decremented on dispense, never allowed negative.
/// </summary>
public class Drug
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Strength { get; set; } = "";        // e.g. "500 mg"
    public string Form { get; set; } = "tablet";      // tablet / capsule / syrup
    public string AtcCode { get; set; } = "";         // FR-505 "codes": WHO ATC code (NFR-13)

    public DrugStatus Status { get; set; } = DrugStatus.Active;
    public decimal PriceEtb { get; set; }             // money is decimal, never double

    public int StockQuantity { get; set; }
    public int LowStockThreshold { get; set; } = 10;

    public int RefillLimit { get; set; }              // FR-506: max refills a prescription of this drug may carry
    public int MaxQuantityPerLine { get; set; } = 500; // FR-506: max units per prescription line

    public int Version { get; set; } = 1;             // FR-803: bumped on every catalog change
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
