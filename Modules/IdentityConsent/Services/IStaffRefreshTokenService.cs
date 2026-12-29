namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public interface IStaffRefreshTokenService
{
    Task<IssuedRefreshToken> IssueAsync(
        Guid staffId,
        Guid membershipIdSnapshot,
        IReadOnlyList<string> rolesSnapshot,
        Guid facilityIdSnapshot,
        string facilityNameSnapshot,
        string facilityTypeSnapshot,
        CancellationToken cancellationToken = default);

    Task<StaffRefreshRotationResult> RotateAsync(string refreshToken, CancellationToken cancellationToken = default);

    Task<RevokedRefreshSession?> RevokeSessionAsync(string refreshToken, CancellationToken cancellationToken = default);

    Task RevokeAllForStaffAsync(Guid staffId, CancellationToken cancellationToken = default);

    Task RevokeAllForMembershipAsync(Guid membershipId, CancellationToken cancellationToken = default);

    Task RevokeAllForFacilityAsync(Guid facilityId, CancellationToken cancellationToken = default);
}

public sealed record IssuedRefreshToken(
    string Token,
    DateTimeOffset ExpiresAt,
    DateTimeOffset IssuedAt);

public sealed record RevokedRefreshSession(
    Guid StaffUserId,
    IReadOnlyList<string> RolesSnapshot,
    Guid FacilityIdSnapshot,
    Guid? MembershipIdSnapshot = null);

public enum StaffRefreshRotationStatus
{
    Success,
    Invalid,
    Expired,
    Reused
}

public sealed record StaffRefreshRotationResult(
    StaffRefreshRotationStatus Status,
    Guid? StaffId,
    IssuedRefreshToken? RefreshToken,
    IReadOnlyList<string>? RolesSnapshot = null,
    Guid? FacilityIdSnapshot = null,
    bool IsGraceReplay = false,
    string? FacilityNameSnapshot = null,
    string? FacilityTypeSnapshot = null,
    Guid? MembershipIdSnapshot = null);
