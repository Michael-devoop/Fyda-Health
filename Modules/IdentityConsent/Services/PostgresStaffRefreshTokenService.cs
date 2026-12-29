using System.Security.Cryptography;
using System.Text;
using FaydHealth.Api.Configuration;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

/// <summary>
/// Opaque, single-use staff refresh tokens persisted in PostgreSQL. Rotation locks the
/// presented token row (SELECT ... FOR UPDATE) inside a transaction, marks it used and
/// issues a replacement in the same family. A short grace window replays the just-issued
/// replacement pair for duplicate refresh attempts; reuse after that window revokes the
/// family so a stolen or replayed token cannot extend a session.
/// </summary>
public sealed class PostgresStaffRefreshTokenService(
    IdentityDbContext db,
    IOptions<JwtOptions> options,
    TimeProvider timeProvider) : IStaffRefreshTokenService
{
    private readonly TimeSpan _lifetime = TimeSpan.FromDays(options.Value.RefreshTokenLifetimeDays);
    private readonly TimeSpan _graceWindow = TimeSpan.FromSeconds(options.Value.RefreshTokenGraceSeconds);
    private readonly byte[] _refreshTokenKey = SHA256.HashData(
        Encoding.UTF8.GetBytes($"fyda:staff-refresh:{options.Value.SigningKey}"));

    public async Task<IssuedRefreshToken> IssueAsync(
        Guid staffId,
        Guid membershipIdSnapshot,
        IReadOnlyList<string> rolesSnapshot,
        Guid facilityIdSnapshot,
        string facilityNameSnapshot,
        string facilityTypeSnapshot,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var issued = CreateToken(
            staffId,
            membershipIdSnapshot,
            Guid.NewGuid(),
            rolesSnapshot,
            facilityIdSnapshot,
            facilityNameSnapshot,
            facilityTypeSnapshot,
            now);
        db.StaffRefreshTokens.Add(issued.Entity);
        await db.SaveChangesAsync(cancellationToken);
        return new IssuedRefreshToken(issued.RawToken, issued.Entity.ExpiresAt, issued.Entity.CreatedAt);
    }

    public async Task<StaffRefreshRotationResult> RotateAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return new StaffRefreshRotationResult(StaffRefreshRotationStatus.Invalid, null, null);
        }

        var tokenHash = HashToken(refreshToken);
        var now = timeProvider.GetUtcNow();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var existing = await LockByTokenHashAsync(tokenHash, cancellationToken);

        if (existing is null)
        {
            return new StaffRefreshRotationResult(StaffRefreshRotationStatus.Invalid, null, null);
        }

        if (existing.UsedAt is not null)
        {
            if (IsWithinGraceWindow(existing.UsedAt.Value, now) &&
                existing.ReplacedByTokenId is Guid replacementId &&
                await TryReplayReplacementAsync(existing, replacementId, now, cancellationToken) is { } replacement)
            {
                await transaction.CommitAsync(cancellationToken);
                return new StaffRefreshRotationResult(
                    StaffRefreshRotationStatus.Success,
                    existing.StaffUserId,
                    replacement,
                    existing.RolesSnapshot,
                    existing.FacilityIdSnapshot,
                    IsGraceReplay: true,
                    existing.FacilityNameSnapshot,
                    existing.FacilityTypeSnapshot,
                    existing.MembershipIdSnapshot);
            }

            await RevokeFamilyAsync(existing.FamilyId, now, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new StaffRefreshRotationResult(
                StaffRefreshRotationStatus.Reused,
                existing.StaffUserId,
                null,
                existing.RolesSnapshot,
                existing.FacilityIdSnapshot,
                FacilityNameSnapshot: existing.FacilityNameSnapshot,
                FacilityTypeSnapshot: existing.FacilityTypeSnapshot,
                MembershipIdSnapshot: existing.MembershipIdSnapshot);
        }

        if (existing.RevokedAt is not null)
        {
            return new StaffRefreshRotationResult(
                StaffRefreshRotationStatus.Invalid,
                existing.StaffUserId,
                null,
                existing.RolesSnapshot,
                existing.FacilityIdSnapshot,
                FacilityNameSnapshot: existing.FacilityNameSnapshot,
                FacilityTypeSnapshot: existing.FacilityTypeSnapshot,
                MembershipIdSnapshot: existing.MembershipIdSnapshot);
        }

        if (existing.ExpiresAt <= now)
        {
            existing.RevokedAt = now;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new StaffRefreshRotationResult(
                StaffRefreshRotationStatus.Expired,
                existing.StaffUserId,
                null,
                existing.RolesSnapshot,
                existing.FacilityIdSnapshot,
                FacilityNameSnapshot: existing.FacilityNameSnapshot,
                FacilityTypeSnapshot: existing.FacilityTypeSnapshot,
                MembershipIdSnapshot: existing.MembershipIdSnapshot);
        }

        var replacementToken = CreateToken(
            existing.StaffUserId,
            existing.MembershipIdSnapshot,
            existing.FamilyId,
            existing.RolesSnapshot,
            existing.FacilityIdSnapshot,
            existing.FacilityNameSnapshot,
            existing.FacilityTypeSnapshot,
            now);
        existing.UsedAt = now;
        existing.ReplacedByTokenId = replacementToken.Entity.Id;
        db.StaffRefreshTokens.Add(replacementToken.Entity);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new StaffRefreshRotationResult(
            StaffRefreshRotationStatus.Success,
            existing.StaffUserId,
            new IssuedRefreshToken(
                replacementToken.RawToken,
                replacementToken.Entity.ExpiresAt,
                replacementToken.Entity.CreatedAt),
            existing.RolesSnapshot,
            existing.FacilityIdSnapshot,
            FacilityNameSnapshot: existing.FacilityNameSnapshot,
            FacilityTypeSnapshot: existing.FacilityTypeSnapshot,
            MembershipIdSnapshot: existing.MembershipIdSnapshot);
    }

    public async Task<RevokedRefreshSession?> RevokeSessionAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return null;
        }

        var tokenHash = HashToken(refreshToken);
        var now = timeProvider.GetUtcNow();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var existing = await LockByTokenHashAsync(tokenHash, cancellationToken);
        if (existing is null)
        {
            return null;
        }

        await RevokeFamilyAsync(existing.FamilyId, now, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new RevokedRefreshSession(
            existing.StaffUserId,
            existing.RolesSnapshot,
            existing.FacilityIdSnapshot,
            existing.MembershipIdSnapshot);
    }

    public async Task RevokeAllForStaffAsync(
        Guid staffId,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        await db.StaffRefreshTokens
            .Where(token => token.StaffUserId == staffId && token.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(token => token.RevokedAt, now),
                cancellationToken);
    }

    public async Task RevokeAllForMembershipAsync(
        Guid membershipId,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        await db.StaffRefreshTokens
            .Where(token => token.MembershipIdSnapshot == membershipId && token.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(token => token.RevokedAt, now),
                cancellationToken);
    }

    public async Task RevokeAllForFacilityAsync(
        Guid facilityId,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        await db.StaffRefreshTokens
            .Where(token => token.FacilityIdSnapshot == facilityId && token.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(token => token.RevokedAt, now),
                cancellationToken);
    }

    private async Task<StaffRefreshToken?> LockByTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken)
    {
        // ToListAsync avoids EF composing a subquery around the FOR UPDATE clause.
        var rows = await db.StaffRefreshTokens
            .FromSqlInterpolated(
                $"SELECT * FROM identity.staff_refresh_tokens WHERE token_hash = {tokenHash} FOR UPDATE")
            .ToListAsync(cancellationToken);
        return rows.SingleOrDefault();
    }

    private async Task<StaffRefreshToken?> LockByIdAsync(
        Guid tokenId,
        CancellationToken cancellationToken)
    {
        var rows = await db.StaffRefreshTokens
            .FromSqlInterpolated(
                $"SELECT * FROM identity.staff_refresh_tokens WHERE id = {tokenId} FOR UPDATE")
            .ToListAsync(cancellationToken);
        return rows.SingleOrDefault();
    }

    private async Task<IssuedRefreshToken?> TryReplayReplacementAsync(
        StaffRefreshToken rotatedToken,
        Guid replacementId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var replacement = await LockByIdAsync(replacementId, cancellationToken);
        if (replacement is null ||
            replacement.FamilyId != rotatedToken.FamilyId ||
            replacement.StaffUserId != rotatedToken.StaffUserId ||
            replacement.MembershipIdSnapshot != rotatedToken.MembershipIdSnapshot ||
            replacement.UsedAt is not null ||
            replacement.RevokedAt is not null ||
            replacement.ExpiresAt <= now)
        {
            return null;
        }

        var rawToken = DeriveRawToken(replacement.Id);
        if (!string.Equals(HashToken(rawToken), replacement.TokenHash, StringComparison.Ordinal))
        {
            return null;
        }

        return new IssuedRefreshToken(rawToken, replacement.ExpiresAt, replacement.CreatedAt);
    }

    private bool IsWithinGraceWindow(DateTimeOffset usedAt, DateTimeOffset now) =>
        now >= usedAt && now - usedAt <= _graceWindow;

    private async Task RevokeFamilyAsync(
        Guid familyId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await db.StaffRefreshTokens
            .Where(token => token.FamilyId == familyId && token.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(token => token.RevokedAt, now),
                cancellationToken);
    }

    private (StaffRefreshToken Entity, string RawToken) CreateToken(
        Guid staffId,
        Guid membershipIdSnapshot,
        Guid familyId,
        IReadOnlyList<string> rolesSnapshot,
        Guid facilityIdSnapshot,
        string facilityNameSnapshot,
        string facilityTypeSnapshot,
        DateTimeOffset now)
    {
        var id = Guid.NewGuid();
        var rawToken = DeriveRawToken(id);
        var entity = new StaffRefreshToken
        {
            Id = id,
            StaffUserId = staffId,
            MembershipIdSnapshot = membershipIdSnapshot,
            FamilyId = familyId,
            TokenHash = HashToken(rawToken),
            RolesSnapshot = rolesSnapshot.ToList(),
            FacilityIdSnapshot = facilityIdSnapshot,
            FacilityNameSnapshot = facilityNameSnapshot,
            FacilityTypeSnapshot = facilityTypeSnapshot,
            CreatedAt = now,
            ExpiresAt = now.Add(_lifetime)
        };
        return (entity, rawToken);
    }

    private string DeriveRawToken(Guid tokenId) =>
        Convert.ToHexString(HMACSHA256.HashData(
            _refreshTokenKey,
            Encoding.UTF8.GetBytes($"token:{tokenId:N}")));

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
