using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Notifications;
using Xunit;

namespace FaydHealth.Api.Tests;

public sealed class OtpServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task CodeIsSingleUse()
    {
        var time = new MutableTimeProvider(Now);
        var service = new InMemoryOtpService(new NullNotificationSender(), time, () => "123456");
        var issued = await service.IssueAsync("0911223344", OtpPurpose.Consent, Guid.NewGuid());

        var first = await service.VerifyAsync(issued.ChallengeId!.Value, "123456");
        var replay = await service.VerifyAsync(issued.ChallengeId.Value, "123456");

        Assert.Equal(OtpVerificationStatus.Success, first.Status);
        Assert.Equal(OtpVerificationStatus.AlreadyUsed, replay.Status);
    }

    [Fact]
    public async Task CodeExpiresAfterFiveMinutes()
    {
        var time = new MutableTimeProvider(Now);
        var service = new InMemoryOtpService(new NullNotificationSender(), time, () => "123456");
        var issued = await service.IssueAsync("0911223344", OtpPurpose.StaffMfa, Guid.NewGuid());

        time.Advance(TimeSpan.FromMinutes(6));

        var result = await service.VerifyAsync(issued.ChallengeId!.Value, "123456");
        Assert.Equal(OtpVerificationStatus.Expired, result.Status);
    }

    [Fact]
    public async Task ThreeWrongCodesLockTheChallenge()
    {
        var time = new MutableTimeProvider(Now);
        var service = new InMemoryOtpService(new NullNotificationSender(), time, () => "123456");
        var issued = await service.IssueAsync("0911223344", OtpPurpose.StaffMfa, Guid.NewGuid());

        var first = await service.VerifyAsync(issued.ChallengeId!.Value, "000000");
        var second = await service.VerifyAsync(issued.ChallengeId.Value, "000000");
        var third = await service.VerifyAsync(issued.ChallengeId.Value, "000000");
        var correctAfterLock = await service.VerifyAsync(issued.ChallengeId.Value, "123456");

        Assert.Equal(OtpVerificationStatus.InvalidCode, first.Status);
        Assert.Equal(OtpVerificationStatus.InvalidCode, second.Status);
        Assert.Equal(OtpVerificationStatus.TooManyAttempts, third.Status);
        Assert.Equal(OtpVerificationStatus.TooManyAttempts, correctAfterLock.Status);
    }

    [Fact]
    public async Task SendingMoreThanFiveCodesPerWindowIsRateLimited()
    {
        var time = new MutableTimeProvider(Now);
        var service = new InMemoryOtpService(new NullNotificationSender(), time, () => "123456");
        var subjectId = Guid.NewGuid();

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var issued = await service.IssueAsync("0911223344", OtpPurpose.PatientLogin, subjectId);
            Assert.Equal(OtpIssueStatus.Success, issued.Status);
        }

        var limited = await service.IssueAsync("0911223344", OtpPurpose.PatientLogin, subjectId);
        Assert.Equal(OtpIssueStatus.RateLimited, limited.Status);

        time.Advance(TimeSpan.FromMinutes(16));
        var allowedAgain = await service.IssueAsync("0911223344", OtpPurpose.PatientLogin, subjectId);
        Assert.Equal(OtpIssueStatus.Success, allowedAgain.Status);
    }

    private sealed class NullNotificationSender : INotificationSender
    {
        public Task SendOtpAsync(string phoneNumber, string code, string purpose, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendStaffInviteAsync(string phoneNumber, string inviteCode, DateTimeOffset expiresAt, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendConsentReceiptAsync(Guid patientId, Guid facilityId, string purpose, DateTimeOffset expiresAt, bool revoked, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendEmergencyAccessNoticeAsync(Guid patientId, Guid facilityId, string reason, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class MutableTimeProvider(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan duration) => _now = _now.Add(duration);
    }
}
