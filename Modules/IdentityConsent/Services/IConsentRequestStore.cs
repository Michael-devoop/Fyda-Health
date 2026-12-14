using FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;
using FaydHealth.Api.Modules.IdentityConsent.Models;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public interface IConsentRequestStore
{
    Task<bool> CreateAsync(ConsentRequest request, CancellationToken cancellationToken = default);
    Task<ConsentRequest?> GetAsync(Guid requestId, CancellationToken cancellationToken = default);
    Task<ConsentRequest?> TryBeginCompletionAsync(Guid requestId, string state, DateTimeOffset now, CancellationToken cancellationToken = default);
    Task<bool> CompleteFaydaAsync(Guid requestId, FaydaIdentity identity, string approvalTokenHash, DateTimeOffset approvalExpiresAt, CancellationToken cancellationToken = default);
    Task FailCompletionAsync(Guid requestId, CancellationToken cancellationToken = default);
    Task<ConsentRequest?> TryBeginApprovalAsync(Guid requestId, string approvalTokenHash, DateTimeOffset now, CancellationToken cancellationToken = default);
    Task<ConsentRequest?> TryBeginOtpVerificationAsync(Guid requestId, DateTimeOffset now, CancellationToken cancellationToken = default);
    Task<bool> FinishOtpAsync(Guid requestId, bool approved, CancellationToken cancellationToken = default);
    Task<bool> FinishApprovalAsync(Guid requestId, ConsentRequestStatus status, CancellationToken cancellationToken = default);
}
