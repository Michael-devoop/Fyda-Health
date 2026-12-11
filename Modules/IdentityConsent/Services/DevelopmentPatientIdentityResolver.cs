using System.Collections.Concurrent;
using FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public sealed class DevelopmentPatientIdentityResolver : IPatientIdentityResolver
{
    private readonly ConcurrentDictionary<string, Guid> _patientIds = new(StringComparer.Ordinal);

    public Task<Guid> ResolvePatientIdAsync(FaydaIdentity identity, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_patientIds.GetOrAdd(identity.Subject, static _ => Guid.NewGuid()));
    }
}
