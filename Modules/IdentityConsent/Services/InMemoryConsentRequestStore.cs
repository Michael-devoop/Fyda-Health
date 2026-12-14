using System.Security.Cryptography;
using System.Text;
using FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;
using FaydHealth.Api.Modules.IdentityConsent.Models;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public sealed class InMemoryConsentRequestStore : IConsentRequestStore
{
    private readonly object _sync = new();
    private readonly Dictionary<Guid, ConsentRequest> _requests = [];

    public Task<bool> CreateAsync(ConsentRequest request, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            return Task.FromResult(_requests.TryAdd(request.Id, request));
        }
    }

    public Task<ConsentRequest?> GetAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            _requests.TryGetValue(requestId, out var request);
            return Task.FromResult(request);
        }
    }

    public Task<ConsentRequest?> TryBeginCompletionAsync(Guid requestId, string state, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (!_requests.TryGetValue(requestId, out var request) ||
                request.Status != ConsentRequestStatus.PendingFayda ||
                request.ExpiresAt <= now ||
                !FixedTimeEquals(request.State, state))
            {
                return Task.FromResult<ConsentRequest?>(null);
            }

            _requests[requestId] = request with { State = string.Empty, Status = ConsentRequestStatus.Completing };
            return Task.FromResult<ConsentRequest?>(request);
        }
    }

    public Task<bool> CompleteFaydaAsync(Guid requestId, FaydaIdentity identity, string approvalTokenHash, DateTimeOffset approvalExpiresAt, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (!_requests.TryGetValue(requestId, out var request) || request.Status != ConsentRequestStatus.Completing)
            {
                return Task.FromResult(false);
            }

            _requests[requestId] = request with
            {
                Nonce = string.Empty,
                Identity = identity,
                ApprovalTokenHash = approvalTokenHash,
                ApprovalExpiresAt = approvalExpiresAt,
                Status = ConsentRequestStatus.AwaitingPatientApproval
            };
            return Task.FromResult(true);
        }
    }

    public Task FailCompletionAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (_requests.TryGetValue(requestId, out var request) && request.Status == ConsentRequestStatus.Completing)
            {
                _requests[requestId] = request with { Nonce = string.Empty, Status = ConsentRequestStatus.Failed };
            }

            return Task.CompletedTask;
        }
    }

    public Task<ConsentRequest?> TryBeginApprovalAsync(Guid requestId, string approvalTokenHash, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (!_requests.TryGetValue(requestId, out var request) ||
                request.Status != ConsentRequestStatus.AwaitingPatientApproval ||
                request.ApprovalExpiresAt <= now ||
                request.ApprovalTokenHash is null ||
                !FixedTimeEquals(request.ApprovalTokenHash, approvalTokenHash))
            {
                return Task.FromResult<ConsentRequest?>(null);
            }

            _requests[requestId] = request with
            {
                ApprovalTokenHash = null,
                Status = ConsentRequestStatus.Approving
            };
            return Task.FromResult<ConsentRequest?>(request);
        }
    }

    public Task<ConsentRequest?> TryBeginOtpVerificationAsync(Guid requestId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (!_requests.TryGetValue(requestId, out var request) ||
                request.Status != ConsentRequestStatus.PendingOtp ||
                request.ExpiresAt <= now ||
                request.PatientId is null ||
                request.OtpChallengeId is null)
            {
                return Task.FromResult<ConsentRequest?>(null);
            }

            _requests[requestId] = request with { Status = ConsentRequestStatus.VerifyingOtp };
            return Task.FromResult<ConsentRequest?>(request);
        }
    }

    public Task<bool> FinishOtpAsync(Guid requestId, bool approved, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (!_requests.TryGetValue(requestId, out var request) || request.Status != ConsentRequestStatus.VerifyingOtp)
            {
                return Task.FromResult(false);
            }

            _requests[requestId] = request with
            {
                Status = approved ? ConsentRequestStatus.Approved : ConsentRequestStatus.Failed
            };
            return Task.FromResult(true);
        }
    }

    public Task<bool> FinishApprovalAsync(Guid requestId, ConsentRequestStatus status, CancellationToken cancellationToken = default)
    {
        if (status is not (ConsentRequestStatus.Approved or ConsentRequestStatus.Declined))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        lock (_sync)
        {
            if (!_requests.TryGetValue(requestId, out var request) || request.Status != ConsentRequestStatus.Approving)
            {
                return Task.FromResult(false);
            }

            _requests[requestId] = request with { Status = status };
            return Task.FromResult(true);
        }
    }

    private static bool FixedTimeEquals(string expected, string actual)
    {
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(actual));
    }
}
