using FaydHealth.Api.Modules.IdentityConsent.Services;

namespace FaydHealth.Api.Shared.Authorization.Consent;

public sealed class DevelopmentConsentChecker(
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
}
