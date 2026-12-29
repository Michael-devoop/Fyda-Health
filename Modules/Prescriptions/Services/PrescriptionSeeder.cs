using FaydaHealth.Prescriptions.Models;
using Microsoft.EntityFrameworkCore;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// Development-only demo prescription data. Seeds a prescription referencing real
/// Pharmacy catalog drug ids and a real clinical patient so the pharmacist work list
/// and dispense flow have data in development. Skips if the patient already has a
/// prescription.
/// </summary>
public static class PrescriptionSeeder
{
    public sealed record DemoItem(
        Guid DrugId, string DrugName, string Strength, string Form, string AtcCode,
        string Dose, string Frequency, int DurationDays, int Quantity, int MaxRefills,
        string? Instructions);

    public static async Task SeedDemoAsync(
        PrescriptionDbContext db,
        Guid patientId, string patientName,
        Guid doctorId, string doctorName,
        Guid facilityId,
        IReadOnlyList<DemoItem> items)
    {
        if (items.Count == 0) return;
        if (await db.Prescriptions.AnyAsync(p => p.PatientId == patientId)) return;

        db.Prescriptions.Add(new Prescription
        {
            PatientId = patientId,
            PatientName = patientName,
            DoctorId = doctorId,
            DoctorName = doctorName,
            VisitId = Guid.NewGuid(),
            FacilityId = facilityId,
            Status = PrescriptionStatus.Open,
            IssuedAtUtc = DateTime.UtcNow.AddDays(-1),
            ExpiresAtUtc = DateTime.UtcNow.AddDays(6),
            Notes = "Pharmacy demo prescription",
            Items = items.Select(item => new PrescriptionItem
            {
                DrugId = item.DrugId,
                DrugName = item.DrugName,
                Strength = item.Strength,
                Form = item.Form,
                AtcCode = item.AtcCode,
                Dose = item.Dose,
                Frequency = item.Frequency,
                DurationDays = item.DurationDays,
                Quantity = item.Quantity,
                DispensedQuantity = 0,
                Instructions = item.Instructions,
                MaxRefills = item.MaxRefills
            }).ToList()
        });

        await db.SaveChangesAsync();
    }
}
