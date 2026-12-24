using FaydaHealth.Prescriptions.Models;
using Microsoft.EntityFrameworkCore;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// Demo data (no real patient data). Seeds one OPEN prescription (warfarin, FR-603/604
/// demo) for the pharmacist work list — only when the Pharmacy module itself is stubbed
/// (PeerStubs:Drugs=true), because the item references the deterministic stub drug ids.
/// With the real Pharmacy module running, prescriptions are created through the API and
/// nothing is seeded. Idempotent: the demo prescription is identified by its
/// deterministic visit id and is never inserted twice.
/// </summary>
public static class PrescriptionSeeder
{
    // Same deterministic ids as Services/PeerStubs.cs StubDrugApi.
    public static readonly Guid WarfarinStubId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public const string DemoPatientId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    public static readonly Guid DemoVisitId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    public static async Task SeedAsync(PrescriptionDbContext db, bool stubDrugsEnabled)
    {
        if (!stubDrugsEnabled || await db.Prescriptions.AnyAsync(p => p.VisitId == DemoVisitId)) return;

        db.Prescriptions.Add(new Prescription
        {
            PatientId = Guid.Parse(DemoPatientId),
            DoctorId = Guid.Parse("00000000-0000-0000-0000-000000000002"),
            VisitId = DemoVisitId,
            FacilityId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            PatientName = "Abebe Kebede",
            DoctorName = "Dr. Sara Tesfaye",
            Status = PrescriptionStatus.Open,          // FR-503 lifecycle starts here
            IssuedAtUtc = DateTime.UtcNow.AddDays(-3),
            ExpiresAtUtc = DateTime.UtcNow.AddDays(4),
            Notes = "Anticoagulation maintenance",
            Items =
            {
                new PrescriptionItem
                {
                    DrugId = WarfarinStubId,
                    DrugName = "Warfarin",             // FR-501 snapshot
                    Strength = "5 mg",
                    Form = "tablet",
                    AtcCode = "B01AA03",
                    Dose = "5 mg",
                    Frequency = "once daily",
                    DurationDays = 7,
                    Quantity = 7,
                    DispensedQuantity = 0,
                    Instructions = "Take at the same time each evening; monitor INR.",
                    MaxRefills = 0
                }
            }
        });

        await db.SaveChangesAsync();
    }
}
