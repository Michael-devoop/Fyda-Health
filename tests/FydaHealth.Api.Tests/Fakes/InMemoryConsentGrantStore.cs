using System.Collections.Concurrent;
using FaydHealth.Api.Modules.IdentityConsent.Models;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public sealed class InMemoryConsentGrantStore : IConsentGrantStore
{
    private readonly ConcurrentDictionary<Guid, ConsentGrant> _grants = new();

    public Task<bool> AddAsync(ConsentGrant grant, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_grants.TryAdd(grant.Id, grant));
    }

    public Task<ConsentGrant?> GetAsync(Guid grantId, CancellationToken cancellationToken = default)
    {
        _grants.TryGetValue(grantId, out var grant);
        return Task.FromResult(grant);
    }

    public Task<ConsentGrant?> FindActiveAsync(
        Guid patientId,
        Guid facilityId,
        string purpose,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        var grant = _grants.Values.FirstOrDefault(candidate =>
            candidate.PatientId == patientId &&
            candidate.FacilityId == facilityId &&
            candidate.Status == ConsentStatus.Active &&
            candidate.ExpiresAt > now &&
            string.Equals(candidate.Purpose, purpose, StringComparison.OrdinalIgnoreCase));

        return Task.FromResult(grant);
    }

    public Task<IReadOnlyList<ConsentGrant>> ListActiveForPatientAsync(
        Guid patientId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ConsentGrant> grants = _grants.Values
            .Where(grant => grant.PatientId == patientId && grant.Status == ConsentStatus.Active && grant.ExpiresAt > now)
            .OrderBy(grant => grant.ExpiresAt)
            .ToArray();

        return Task.FromResult(grants);
    }

    public Task<IReadOnlyList<ConsentGrant>> ListByPatientAsync(
        Guid patientId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ConsentGrant> grants = _grants.Values
            .Where(grant => grant.PatientId == patientId)
            .OrderByDescending(grant => grant.CreatedAt)
            .ToArray();

        return Task.FromResult(grants);
    }

    public Task<bool> RevokeAsync(Guid grantId, Guid patientId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        if (!_grants.TryGetValue(grantId, out var grant) ||
            grant.PatientId != patientId ||
            grant.Status != ConsentStatus.Active)
        {
            return Task.FromResult(false);
        }

        grant.Status = ConsentStatus.Revoked;
        grant.RevokedAt = now;
        return Task.FromResult(true);
    }
}
