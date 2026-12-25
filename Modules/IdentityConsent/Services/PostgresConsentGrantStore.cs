using FydaHealth.Api.Data;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using Microsoft.EntityFrameworkCore;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public sealed class PostgresConsentGrantStore(IdentityDbContext db) : IConsentGrantStore
{
    public async Task<bool> AddAsync(ConsentGrant grant, CancellationToken cancellationToken = default)
    {
        db.ConsentGrants.Add(grant);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            db.Entry(grant).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<ConsentGrant?> GetAsync(Guid grantId, CancellationToken cancellationToken = default)
    {
        return await db.ConsentGrants
            .AsNoTracking()
            .FirstOrDefaultAsync(grant => grant.Id == grantId, cancellationToken);
    }

    public async Task<ConsentGrant?> FindActiveAsync(
        Guid patientId,
        Guid facilityId,
        string purpose,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        var normalizedPurpose = purpose.Trim().ToLowerInvariant();
        return await db.ConsentGrants
            .AsNoTracking()
            .Where(grant =>
                grant.PatientId == patientId &&
                grant.FacilityId == facilityId &&
                grant.Status == ConsentStatus.Active &&
                grant.ExpiresAt > now &&
                grant.Purpose.ToLower() == normalizedPurpose)
            .OrderByDescending(grant => grant.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ConsentGrant>> ListActiveForPatientAsync(
        Guid patientId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        return await db.ConsentGrants
            .AsNoTracking()
            .Where(grant => grant.PatientId == patientId && grant.Status == ConsentStatus.Active && grant.ExpiresAt > now)
            .OrderBy(grant => grant.ExpiresAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ConsentGrant>> ListByPatientAsync(
        Guid patientId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        return await db.ConsentGrants
            .AsNoTracking()
            .Where(grant => grant.PatientId == patientId)
            .OrderByDescending(grant => grant.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> RevokeAsync(
        Guid grantId,
        Guid patientId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        var updated = await db.ConsentGrants
            .Where(grant => grant.Id == grantId && grant.PatientId == patientId && grant.Status == ConsentStatus.Active)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(grant => grant.Status, ConsentStatus.Revoked)
                .SetProperty(grant => grant.RevokedAt, now), cancellationToken);
        return updated > 0;
    }
}
