using FaydHealth.Api.Modules.IdentityConsent.Models;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public interface IConsentGrantStore
{
    Task<bool> AddAsync(ConsentGrant grant, CancellationToken cancellationToken = default);
    Task<ConsentGrant?> GetAsync(Guid grantId, CancellationToken cancellationToken = default);
    Task<ConsentGrant?> FindActiveAsync(Guid patientId, Guid facilityId, string purpose, DateTimeOffset now, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ConsentGrant>> ListActiveForPatientAsync(Guid patientId, DateTimeOffset now, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ConsentGrant>> ListByPatientAsync(Guid patientId, DateTimeOffset now, CancellationToken cancellationToken = default);
    Task<bool> RevokeAsync(Guid grantId, Guid patientId, DateTimeOffset now, CancellationToken cancellationToken = default);
}
