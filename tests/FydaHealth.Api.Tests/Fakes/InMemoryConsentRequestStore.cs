using System.Security.Cryptography;
using System.Text;
using FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;
using FaydHealth.Api.Modules.IdentityConsent.Models;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

/// <summary>In-memory test double for the PostgreSQL consent request store.</summary>
public sealed class InMemoryConsentRequestStore : IConsentRequestStore
{
    private readonly object _sync = new();
    private readonly Dictionary<Guid, ConsentRequest> _requests = [];

    public IReadOnlyCollection<ConsentRequest> Requests
    {
        get
        {
            lock (_sync)
            {
                return _requests.Values.ToArray();
            }
        }
    }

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

            var original = Snapshot(request);
            request.State = string.Empty;
            request.Status = ConsentRequestStatus.Completing;
            return Task.FromResult<ConsentRequest?>(original);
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

            request.Nonce = string.Empty;
            request.Identity = identity;
            request.ApprovalTokenHash = approvalTokenHash;
            request.ApprovalExpiresAt = approvalExpiresAt;
            request.Status = ConsentRequestStatus.AwaitingPatientApproval;
            return Task.FromResult(true);
        }
    }

    public Task FailCompletionAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (_requests.TryGetValue(requestId, out var request) && request.Status == ConsentRequestStatus.Completing)
            {
                request.Nonce = string.Empty;
                request.Status = ConsentRequestStatus.Failed;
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

            var original = Snapshot(request);
            request.ApprovalTokenHash = null;
            request.Status = ConsentRequestStatus.Approving;
            return Task.FromResult<ConsentRequest?>(original);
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

            var original = Snapshot(request);
            request.Status = ConsentRequestStatus.VerifyingOtp;
            return Task.FromResult<ConsentRequest?>(original);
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

            request.Status = approved ? ConsentRequestStatus.Approved : ConsentRequestStatus.Failed;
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

            request.Status = status;
            return Task.FromResult(true);
        }
    }

    private static ConsentRequest Snapshot(ConsentRequest source) => new()
    {
        Id = source.Id,
        StaffId = source.StaffId,
        FacilityId = source.FacilityId,
        Scope = source.Scope,
        Purpose = source.Purpose,
        ExpiresAt = source.ExpiresAt,
        State = source.State,
        Nonce = source.Nonce,
        Status = source.Status,
        IdentitySubject = source.IdentitySubject,
        IdentityFullName = source.IdentityFullName,
        IdentityPhone = source.IdentityPhone,
        ApprovalTokenHash = source.ApprovalTokenHash,
        ApprovalExpiresAt = source.ApprovalExpiresAt,
        PatientId = source.PatientId,
        OtpChallengeId = source.OtpChallengeId,
        Standing = source.Standing,
        CreatedAt = source.CreatedAt
    };

    private static bool FixedTimeEquals(string expected, string actual)
    {
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(actual));
    }
}
