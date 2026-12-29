namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public enum OtpPurpose
{
    StaffMfa,
    PasswordReset,
    Consent,
    PatientLogin
}

public enum OtpIssueStatus
{
    Success,
    RateLimited,
    InvalidRecipient
}

public enum OtpVerificationStatus
{
    Success,
    InvalidCode,
    Expired,
    TooManyAttempts,
    NotFound,
    AlreadyUsed,
    RateLimited
}

public sealed record OtpIssueResult(
    OtpIssueStatus Status,
    Guid? ChallengeId = null,
    DateTimeOffset? ExpiresAt = null);

public sealed record OtpVerificationResult(
    OtpVerificationStatus Status,
    OtpPurpose Purpose = default,
    Guid? SubjectId = null,
    string? PhoneNumber = null);

public interface IOtpService
{
    Task<OtpIssueResult> IssueAsync(
        string phoneNumber,
        OtpPurpose purpose,
        Guid subjectId,
        CancellationToken cancellationToken = default);

    Task<OtpVerificationResult> VerifyAsync(
        Guid challengeId,
        string code,
        CancellationToken cancellationToken = default);
}
