using Microsoft.EntityFrameworkCore;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// Read-only medication snapshots consumed by the FHIR integration in the clinical
/// records module. Consent, role and audit checks happen in the consuming request
/// before this store is queried; this seam only projects persisted prescription and
/// dispensation rows without changing them.
/// </summary>
public sealed record MedicationRequestSnapshot(
    Guid PrescriptionId,
    Guid ItemId,
    Guid PatientId,
    Guid VisitId,
    Guid DoctorId,
    string DrugName,
    string Strength,
    string Dose,
    string Frequency,
    int DurationDays,
    int Quantity,
    string? Instructions,
    string Status,
    DateTime IssuedAtUtc);

public sealed record MedicationDispenseSnapshot(
    Guid DispensationItemId,
    Guid PrescriptionId,
    Guid PrescriptionItemId,
    Guid PatientId,
    Guid VisitId,
    string DrugName,
    string Strength,
    int Quantity,
    string BatchNumber,
    bool IsSubstitution,
    Guid PharmacistId,
    DateTime DispensedAtUtc,
    string PrescriptionStatus);

public interface IMedicationReadService
{
    Task<IReadOnlyList<MedicationRequestSnapshot>> GetRequestsAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MedicationDispenseSnapshot>> GetDispensesAsync(Guid patientId, CancellationToken cancellationToken = default);
}

public sealed class MedicationReadService(PrescriptionDbContext db) : IMedicationReadService
{
    public async Task<IReadOnlyList<MedicationRequestSnapshot>> GetRequestsAsync(
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        var prescriptions = await db.Prescriptions
            .AsNoTracking()
            .Where(prescription => prescription.PatientId == patientId)
            .Include(prescription => prescription.Items)
            .OrderByDescending(prescription => prescription.IssuedAtUtc)
            .ToListAsync(cancellationToken);

        return prescriptions
            .SelectMany(prescription => prescription.Items.Select(item => new MedicationRequestSnapshot(
                prescription.Id,
                item.Id,
                prescription.PatientId,
                prescription.VisitId,
                prescription.DoctorId,
                item.DrugName,
                item.Strength,
                item.Dose,
                item.Frequency,
                item.DurationDays,
                item.Quantity,
                item.Instructions,
                prescription.Status.ToString(),
                prescription.IssuedAtUtc)))
            .ToList();
    }

    public async Task<IReadOnlyList<MedicationDispenseSnapshot>> GetDispensesAsync(
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        var dispensations = await db.Dispensations
            .AsNoTracking()
            .Where(dispensation => dispensation.Prescription!.PatientId == patientId)
            .Include(dispensation => dispensation.Prescription)
            .Include(dispensation => dispensation.DispensationItems)
            .OrderByDescending(dispensation => dispensation.DispensedAtUtc)
            .ToListAsync(cancellationToken);

        return dispensations
            .SelectMany(dispensation => dispensation.DispensationItems.Select(item => new MedicationDispenseSnapshot(
                item.Id,
                dispensation.PrescriptionId,
                item.PrescriptionItemId,
                patientId,
                dispensation.Prescription!.VisitId,
                item.DispensedDrugName,
                item.DispensedStrength,
                item.Quantity,
                item.BatchNumber,
                item.IsSubstitution,
                dispensation.PharmacistId,
                item.DispensedAtUtc,
                dispensation.Prescription.Status.ToString())))
            .ToList();
    }
}
