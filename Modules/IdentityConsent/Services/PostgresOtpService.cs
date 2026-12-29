using System.Security.Cryptography;
using System.Text;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Shared.Notifications;
using Microsoft.EntityFrameworkCore;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

/// <summary>
/// OTP issuance and verification backed by PostgreSQL. Challenges and per-phone send
/// windows are row-locked inside transactions so attempts, replay protection and the
/// rolling send limit remain correct across concurrent requests and process restarts.
/// </summary>
public sealed class PostgresOtpService(
    IdentityDbContext db,
    INotificationSender notificationSender,
    TimeProvider timeProvider) : IOtpService
{
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan SendWindow = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);
    private const int MaxAttempts = 3;
    private const int MaxSendsPerWindow = 5;

    public async Task<OtpIssueResult> IssueAsync(
        string phoneNumber,
        OtpPurpose purpose,
        Guid subjectId,
        CancellationToken cancellationToken = default)
    {
        var normalizedPhone = IdentityNormalization.NormalizePhone(phoneNumber);
        if (normalizedPhone.Length < 7)
        {
            return new OtpIssueResult(OtpIssueStatus.InvalidRecipient);
        }

        var now = timeProvider.GetUtcNow();
        Guid challengeId;
        string code;
        DateTimeOffset expiresAt;

        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO identity.otp_send_windows (phone_number, window_started_at, send_count)
                VALUES ({normalizedPhone}, {now}, 0)
                ON CONFLICT (phone_number) DO NOTHING
                """,
                cancellationToken);

            var windows = await db.OtpSendWindows
                .FromSqlInterpolated(
                    $"SELECT * FROM identity.otp_send_windows WHERE phone_number = {normalizedPhone} FOR UPDATE")
                .ToListAsync(cancellationToken);
            var window = windows.Single();

            if (now - window.WindowStartedAt < SendWindow)
            {
                if (window.SendCount >= MaxSendsPerWindow)
                {
                    return new OtpIssueResult(OtpIssueStatus.RateLimited);
                }

                window.SendCount += 1;
            }
            else
            {
                window.WindowStartedAt = now;
                window.SendCount = 1;
            }

            challengeId = Guid.NewGuid();
            code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            expiresAt = now.Add(CodeLifetime);
            db.OtpChallenges.Add(new OtpChallenge
            {
                Id = challengeId,
                PhoneNumber = normalizedPhone,
                Purpose = purpose,
                SubjectId = subjectId,
                CodeHash = HashCode(code),
                ExpiresAt = expiresAt,
                Attempts = 0,
                Consumed = false,
                LockedUntil = null,
                CreatedAt = now
            });

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        await notificationSender.SendOtpAsync(phoneNumber, code, purpose.ToString(), cancellationToken);
        return new OtpIssueResult(OtpIssueStatus.Success, challengeId, expiresAt);
    }

    public async Task<OtpVerificationResult> VerifyAsync(
        Guid challengeId,
        string code,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var rows = await db.OtpChallenges
            .FromSqlInterpolated($"SELECT * FROM identity.otp_challenges WHERE id = {challengeId} FOR UPDATE")
            .ToListAsync(cancellationToken);
        var challenge = rows.SingleOrDefault();

        if (challenge is null)
        {
            return new OtpVerificationResult(OtpVerificationStatus.NotFound);
        }

        if (challenge.Consumed)
        {
            return new OtpVerificationResult(OtpVerificationStatus.AlreadyUsed, challenge.Purpose, challenge.SubjectId, challenge.PhoneNumber);
        }

        if (challenge.ExpiresAt <= now)
        {
            return new OtpVerificationResult(OtpVerificationStatus.Expired, challenge.Purpose, challenge.SubjectId, challenge.PhoneNumber);
        }

        if (challenge.LockedUntil is not null && challenge.LockedUntil > now)
        {
            return new OtpVerificationResult(OtpVerificationStatus.TooManyAttempts, challenge.Purpose, challenge.SubjectId, challenge.PhoneNumber);
        }

        if (string.IsNullOrWhiteSpace(code) || !FixedTimeEquals(challenge.CodeHash, HashCode(code)))
        {
            challenge.Attempts += 1;
            challenge.LockedUntil = challenge.Attempts >= MaxAttempts ? now.Add(LockDuration) : null;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var status = challenge.LockedUntil is null
                ? OtpVerificationStatus.InvalidCode
                : OtpVerificationStatus.TooManyAttempts;
            return new OtpVerificationResult(status, challenge.Purpose, challenge.SubjectId, challenge.PhoneNumber);
        }

        challenge.Consumed = true;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new OtpVerificationResult(OtpVerificationStatus.Success, challenge.Purpose, challenge.SubjectId, challenge.PhoneNumber);
    }

    private static string HashCode(string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)));

    private static bool FixedTimeEquals(string expected, string actual) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(actual));
}
