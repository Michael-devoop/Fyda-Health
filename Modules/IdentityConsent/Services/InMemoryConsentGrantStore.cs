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
}
