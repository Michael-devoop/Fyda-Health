using FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public interface IPatientIdentityResolver
{
    Task<Guid> ResolvePatientIdAsync(FaydaIdentity identity, CancellationToken cancellationToken = default);
}
