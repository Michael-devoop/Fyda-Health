namespace FaydHealth.Api.Shared.Authorization.Consent;

public interface IConsentChecker
{
    Task<bool> HasActiveConsentAsync(
        Guid patientId,
        Guid facilityId,
        string purpose,
        CancellationToken cancellationToken = default);
}
