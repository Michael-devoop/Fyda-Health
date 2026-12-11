using FaydHealth.Api.Modules.IdentityConsent.Models;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public interface IConsentGrantStore
{
    Task<bool> AddAsync(ConsentGrant grant, CancellationToken cancellationToken = default);
}
