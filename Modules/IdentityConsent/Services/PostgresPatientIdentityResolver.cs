using FydaHealth.Api.Data;
using FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using Microsoft.EntityFrameworkCore;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

/// <summary>
/// Maps a verified Fayda subject to a stable internal patient id. Persisted in
/// identity.patient_identities so the same subject resolves to the same patient after
/// a restart or across concurrent approval requests.
/// </summary>
public sealed class PostgresPatientIdentityResolver(
    IdentityDbContext db,
    IPatientStore patientStore,
    TimeProvider timeProvider) : IPatientIdentityResolver
{
    public async Task<Guid> ResolvePatientIdAsync(FaydaIdentity identity, CancellationToken cancellationToken = default)
    {
        var existing = await db.PatientIdentities
            .AsNoTracking()
            .FirstOrDefaultAsync(link => link.Subject == identity.Subject, cancellationToken);
        if (existing is not null)
        {
            return existing.PatientId;
        }

        var seeded = await patientStore.FindByFaydaIdAsync(identity.Subject, cancellationToken);
        var created = new PatientIdentity
        {
            Subject = identity.Subject,
            PatientId = seeded?.Id ?? Guid.NewGuid(),
            CreatedAt = timeProvider.GetUtcNow()
        };
        db.PatientIdentities.Add(created);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return created.PatientId;
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            db.Entry(created).State = EntityState.Detached;
            var winner = await db.PatientIdentities
                .AsNoTracking()
                .FirstAsync(link => link.Subject == identity.Subject, cancellationToken);
            return winner.PatientId;
        }
    }
}
