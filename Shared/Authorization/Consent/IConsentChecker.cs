namespace FaydHealth.Api.Shared.Authorization.Consent;

public interface IConsentChecker
{
    Task<bool> HasActiveConsentAsync(
        Guid patientId,
        Guid facilityId,
        string purpose,
        CancellationToken cancellationToken = default);

    /// <summary>True when any grant record (active, expired, or revoked) exists for the patient.</summary>
    Task<bool> HasAnyConsentRecordAsync(Guid patientId, CancellationToken cancellationToken = default)
        => Task.FromResult(false);

    /// <summary>True when any grant record exists for this patient/facility pair.</summary>
    Task<bool> HasAnyConsentRecordForFacilityAsync(Guid patientId, Guid facilityId, CancellationToken cancellationToken = default)
        => Task.FromResult(false);

    /// <summary>True when the patient has an active grant for this facility covering <paramref name="scope"/>.</summary>
    Task<bool> HasActiveConsentForScopeAsync(
        Guid patientId,
        Guid facilityId,
        ConsentScope scope,
        CancellationToken cancellationToken = default)
        => Task.FromResult(false);

    /// <summary>True when at least one currently active grant exists for this patient/facility.</summary>
    Task<bool> HasActiveConsentForFacilityAsync(Guid patientId, Guid facilityId, CancellationToken cancellationToken = default)
        => HasActiveConsentAsync(patientId, facilityId, string.Empty, cancellationToken);

    /// <summary>Facilities for which the patient currently has an active grant.</summary>
    Task<IReadOnlyList<Guid>> ListActiveFacilityIdsAsync(Guid patientId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Guid>>([]);
}
