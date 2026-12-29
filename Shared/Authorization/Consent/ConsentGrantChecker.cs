using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;

namespace FaydHealth.Api.Shared.Authorization.Consent;

public sealed class ConsentGrantChecker(
    IConsentGrantStore grantStore,
    TimeProvider timeProvider) : IConsentChecker
{
    public async Task<bool> HasActiveConsentAsync(
        Guid patientId,
        Guid facilityId,
        string purpose,
        CancellationToken cancellationToken = default)
    {
        if (patientId == Guid.Empty || facilityId == Guid.Empty || string.IsNullOrWhiteSpace(purpose))
        {
            return false;
        }

        var grant = await grantStore.FindActiveAsync(
            patientId,
            facilityId,
            purpose.Trim(),
            timeProvider.GetUtcNow(),
            cancellationToken);

        return grant is not null;
    }

    public async Task<bool> HasAnyConsentRecordAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        if (patientId == Guid.Empty) return false;
        var grants = await grantStore.ListByPatientAsync(patientId, timeProvider.GetUtcNow(), cancellationToken);
        return grants.Count > 0;
    }

    public async Task<bool> HasAnyConsentRecordForFacilityAsync(
        Guid patientId,
        Guid facilityId,
        CancellationToken cancellationToken = default)
    {
        if (patientId == Guid.Empty || facilityId == Guid.Empty) return false;
        var grants = await grantStore.ListByPatientAsync(patientId, timeProvider.GetUtcNow(), cancellationToken);
        return grants.Any(grant => grant.FacilityId == facilityId);
    }

    public async Task<bool> HasActiveConsentForFacilityAsync(
        Guid patientId,
        Guid facilityId,
        CancellationToken cancellationToken = default)
    {
        if (patientId == Guid.Empty || facilityId == Guid.Empty) return false;
        var now = timeProvider.GetUtcNow();
        var grants = await grantStore.ListByPatientAsync(patientId, now, cancellationToken);
        return grants.Any(grant => grant.FacilityId == facilityId && IsActive(grant, now));
    }

    public async Task<bool> HasActiveConsentForScopeAsync(
        Guid patientId,
        Guid facilityId,
        ConsentScope scope,
        CancellationToken cancellationToken = default)
    {
        if (patientId == Guid.Empty || facilityId == Guid.Empty) return false;
        var now = timeProvider.GetUtcNow();
        var grants = await grantStore.ListActiveForPatientAsync(patientId, now, cancellationToken);
        return grants.Any(grant => grant.FacilityId == facilityId && grant.Scope == scope && IsActive(grant, now));
    }

    public async Task<IReadOnlyList<Guid>> ListActiveFacilityIdsAsync(
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        if (patientId == Guid.Empty) return [];
        var now = timeProvider.GetUtcNow();
        var grants = await grantStore.ListByPatientAsync(patientId, now, cancellationToken);
        return grants
            .Where(grant => IsActive(grant, now))
            .Select(grant => grant.FacilityId)
            .Distinct()
            .ToList();
    }

    private static bool IsActive(ConsentGrant grant, DateTimeOffset now) =>
        grant.Status == ConsentStatus.Active && grant.CreatedAt <= now && grant.ExpiresAt > now;
}
