using System.Security.Cryptography;
using System.Text;
using FaydHealth.Api.Shared.Notifications;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public sealed class InMemoryOtpService : IOtpService
{
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan SendWindow = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);
    private const int MaxAttempts = 3;
    private const int MaxSendsPerWindow = 5;

    private readonly INotificationSender _notificationSender;
    private readonly TimeProvider _timeProvider;
    private readonly Func<string> _codeFactory;
    private readonly object _sync = new();
    private readonly Dictionary<Guid, Challenge> _challenges = [];
    private readonly Dictionary<string, SendWindowState> _sendWindows = new(StringComparer.Ordinal);

    public InMemoryOtpService(INotificationSender notificationSender, TimeProvider timeProvider)
        : this(notificationSender, timeProvider, null)
    {
    }

    public InMemoryOtpService(
        INotificationSender notificationSender,
        TimeProvider timeProvider,
        Func<string>? codeFactory)
    {
        _notificationSender = notificationSender;
        _timeProvider = timeProvider;
        _codeFactory = codeFactory ?? (() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6"));
    }

    public async Task<OtpIssueResult> IssueAsync(
        string phoneNumber,
        OtpPurpose purpose,
        Guid subjectId,
        CancellationToken cancellationToken = default)
    {
        var normalizedPhone = NormalizePhone(phoneNumber);
        if (normalizedPhone.Length < 7)
        {
            return new OtpIssueResult(OtpIssueStatus.InvalidRecipient);
        }

        var now = _timeProvider.GetUtcNow();
        Guid challengeId;
        string code;
        DateTimeOffset expiresAt;

        lock (_sync)
        {
            if (_sendWindows.TryGetValue(normalizedPhone, out var window) && now - window.StartedAt < SendWindow)
            {
                if (window.Count >= MaxSendsPerWindow)
                {
                    return new OtpIssueResult(OtpIssueStatus.RateLimited);
                }

                _sendWindows[normalizedPhone] = window with { Count = window.Count + 1 };
            }
            else
            {
                _sendWindows[normalizedPhone] = new SendWindowState(now, 1);
            }

            challengeId = Guid.NewGuid();
            code = _codeFactory();
            expiresAt = now.Add(CodeLifetime);
            _challenges[challengeId] = new Challenge(
                challengeId,
                normalizedPhone,
                purpose,
                subjectId,
                HashCode(code),
                expiresAt,
                0,
                false,
                null);
        }

        await _notificationSender.SendOtpAsync(phoneNumber, code, purpose.ToString(), cancellationToken);
        return new OtpIssueResult(OtpIssueStatus.Success, challengeId, expiresAt);
    }

    public Task<OtpVerificationResult> VerifyAsync(
        Guid challengeId,
        string code,
        CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();

        lock (_sync)
        {
            if (!_challenges.TryGetValue(challengeId, out var challenge))
            {
                return Task.FromResult(new OtpVerificationResult(OtpVerificationStatus.NotFound));
            }

            if (challenge.Consumed)
            {
                return Task.FromResult(new OtpVerificationResult(OtpVerificationStatus.AlreadyUsed, challenge.Purpose, challenge.SubjectId, challenge.PhoneNumber));
            }

            if (challenge.ExpiresAt <= now)
            {
                return Task.FromResult(new OtpVerificationResult(OtpVerificationStatus.Expired, challenge.Purpose, challenge.SubjectId, challenge.PhoneNumber));
            }

            if (challenge.LockedUntil is not null && challenge.LockedUntil > now)
            {
                return Task.FromResult(new OtpVerificationResult(OtpVerificationStatus.TooManyAttempts, challenge.Purpose, challenge.SubjectId, challenge.PhoneNumber));
            }

            if (string.IsNullOrWhiteSpace(code) || !FixedTimeEquals(challenge.CodeHash, HashCode(code)))
            {
                var attempts = challenge.Attempts + 1;
                DateTimeOffset? lockedUntil = attempts >= MaxAttempts ? now.Add(LockDuration) : null;
                _challenges[challengeId] = challenge with { Attempts = attempts, LockedUntil = lockedUntil };

                var status = lockedUntil is null
                    ? OtpVerificationStatus.InvalidCode
                    : OtpVerificationStatus.TooManyAttempts;
                return Task.FromResult(new OtpVerificationResult(status, challenge.Purpose, challenge.SubjectId, challenge.PhoneNumber));
            }

            _challenges[challengeId] = challenge with { Consumed = true };
            return Task.FromResult(new OtpVerificationResult(OtpVerificationStatus.Success, challenge.Purpose, challenge.SubjectId, challenge.PhoneNumber));
        }
    }

    private static string NormalizePhone(string phoneNumber) =>
        new(phoneNumber.Where(char.IsAsciiDigit).ToArray());

    private static string HashCode(string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)));

    private static bool FixedTimeEquals(string expected, string actual) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(actual));

    private sealed record Challenge(
        Guid Id,
        string PhoneNumber,
        OtpPurpose Purpose,
        Guid SubjectId,
        string CodeHash,
        DateTimeOffset ExpiresAt,
        int Attempts,
        bool Consumed,
        DateTimeOffset? LockedUntil);

    private sealed record SendWindowState(DateTimeOffset StartedAt, int Count);
}
