namespace FydaHealth.Api.Modules.Intake.Models;

public enum ConsentStatus
{
    Active,
    Revoked,
    Expired
}

/// <summary>
/// Consent record owned by Dev 1 in the integrated system. Dev 3 only reads these
/// (per patient + facility, FR-420/FR-905): a record that exists but is not Active
/// for the target facility denies access on the very next request. Seeded by tests
/// or by Dev 1's module once merged; Dev 3 exposes no consent-granting endpoint.
/// </summary>
public sealed record PatientConsent
{
    public Guid ConsentId { get; init; } = Guid.NewGuid();
    public Guid PatientId { get; init; }
    public string FacilityId { get; init; } = string.Empty;
    public ConsentStatus Status { get; init; } = ConsentStatus.Active;
    public DateTimeOffset GrantedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ExpiresAt { get; init; }
    public DateTimeOffset? RevokedAt { get; init; }

    public bool IsActiveAt(DateTimeOffset now) =>
        Status == ConsentStatus.Active && GrantedAt <= now && (ExpiresAt is null || ExpiresAt > now);
}
