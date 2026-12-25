using FydaHealth.Api.Data;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using Microsoft.EntityFrameworkCore;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public sealed class PostgresPatientStore(IdentityDbContext db) : IPatientStore
{
    public async Task<Patient?> FindByFaydaIdAsync(string faydaId, CancellationToken cancellationToken = default)
    {
        var normalized = IdentityNormalization.NormalizeFaydaId(faydaId);
        return await db.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(patient => patient.NormalizedFaydaId == normalized, cancellationToken);
    }

    public async Task<Patient?> GetAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        return await db.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(patient => patient.Id == patientId, cancellationToken);
    }

    public async Task AddAsync(Patient patient, CancellationToken cancellationToken = default)
    {
        await AddIfMissingAsync(patient, cancellationToken);
    }

    public async Task<bool> AddIfMissingAsync(Patient patient, CancellationToken cancellationToken = default)
    {
        patient.NormalizedFaydaId = IdentityNormalization.NormalizeFaydaId(patient.FaydaId);
        db.Patients.Add(patient);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            db.Entry(patient).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<bool> UpdatePhoneAfterVerificationAsync(
        Guid patientId,
        string phone,
        CancellationToken cancellationToken = default)
    {
        var updated = await db.Patients
            .Where(patient => patient.Id == patientId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(patient => patient.Phone, phone), cancellationToken);
        return updated > 0;
    }
}
