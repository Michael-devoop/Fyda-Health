using FaydaHealth.Pharmacy.Models;
using FaydaHealth.Pharmacy.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FaydaHealth.Pharmacy.Services;

/// <summary>
/// Demo data (no real patient data): six catalog entries — one below its low-stock
/// threshold (FR-606 alerts) and one recalled (FR-608 demo) — each with its version-1
/// row (FR-803). Runs only when the database is empty.
/// </summary>
public static class PharmacySeeder
{
    public static async Task SeedAsync(PharmacyDbContext db, Guid seedUserId)
    {
        if (await db.Drugs.AnyAsync()) return;

        var drugs = new List<Drug>
        {
            new() { Name = "Paracetamol", Strength = "500 mg",  Form = "tablet",  AtcCode = "N02BE01", PriceEtb = 5.00m,  StockQuantity = 120, LowStockThreshold = 20, RefillLimit = 2,  MaxQuantityPerLine = 90 },
            new() { Name = "Amoxicillin", Strength = "250 mg",  Form = "capsule", AtcCode = "J01CA04", PriceEtb = 12.50m, StockQuantity = 30,  LowStockThreshold = 10, RefillLimit = 1,  MaxQuantityPerLine = 60 },
            new() { Name = "Warfarin",    Strength = "5 mg",    Form = "tablet",  AtcCode = "B01AA03", PriceEtb = 8.00m,  StockQuantity = 50,  LowStockThreshold = 15, RefillLimit = 0,  MaxQuantityPerLine = 30 },
            new() { Name = "Metformin",   Strength = "500 mg",  Form = "tablet",  AtcCode = "A10BA02", PriceEtb = 6.50m,  StockQuantity = 45,  LowStockThreshold = 12, RefillLimit = 3,  MaxQuantityPerLine = 120 },
            new() { Name = "Ibuprofen",   Strength = "200 mg",  Form = "tablet",  AtcCode = "M01AE01", PriceEtb = 4.25m,  StockQuantity = 5,   LowStockThreshold = 10, RefillLimit = 1,  MaxQuantityPerLine = 60 },
            new() { Name = "Ampicillin",  Strength = "500 mg",  Form = "capsule", AtcCode = "J01CA01", PriceEtb = 9.00m,  Status = DrugStatus.Recalled, StockQuantity = 20, LowStockThreshold = 10, RefillLimit = 0, MaxQuantityPerLine = 60 }
        };

        db.Drugs.AddRange(drugs);
        await db.SaveChangesAsync();

        foreach (var drug in drugs)
        {
            db.DrugVersions.Add(new DrugVersion
            {
                DrugId = drug.Id,
                VersionNumber = 1,
                Name = drug.Name,
                Strength = drug.Strength,
                Form = drug.Form,
                AtcCode = drug.AtcCode,
                Status = drug.Status.ToString(),
                PriceEtb = drug.PriceEtb,
                RefillLimit = drug.RefillLimit,
                MaxQuantityPerLine = drug.MaxQuantityPerLine,
                ChangeReason = "Initial catalog entry",
                ChangedByUserId = seedUserId
            });
        }

        await db.SaveChangesAsync();
    }
}
