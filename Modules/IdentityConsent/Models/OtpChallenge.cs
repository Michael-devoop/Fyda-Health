using FaydHealth.Api.Modules.IdentityConsent.Services;

namespace FaydHealth.Api.Modules.IdentityConsent.Models;

public sealed class OtpChallenge
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string PhoneNumber { get; set; } = string.Empty;
    public OtpPurpose Purpose { get; set; }
    public Guid SubjectId { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public int Attempts { get; set; }
    public bool Consumed { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class OtpSendWindow
{
    public string PhoneNumber { get; set; } = string.Empty;
    public DateTimeOffset WindowStartedAt { get; set; }
    public int SendCount { get; set; }
}

public sealed class PatientIdentity
{
    public string Subject { get; set; } = string.Empty;
    public Guid PatientId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
