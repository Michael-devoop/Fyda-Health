using System.Security.Cryptography;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public sealed class InMemoryStaffRefreshTokenService(
    TimeProvider timeProvider,
    TimeSpan? lifetime = null,
    TimeSpan? graceWindow = null) : IStaffRefreshTokenService
{
    private static readonly TimeSpan DefaultLifetime = TimeSpan.FromDays(7);
    private static readonly TimeSpan DefaultGraceWindow = TimeSpan.FromSeconds(15);
    private readonly TimeSpan _lifetime = lifetime ?? DefaultLifetime;
    private readonly TimeSpan _graceWindow = graceWindow ?? DefaultGraceWindow;
    private readonly Dictionary<string, TokenRecord> _tokens = new(StringComparer.Ordinal);
    private readonly object _sync = new();

    public IReadOnlyCollection<TokenRecord> Tokens
    {
        get
        {
            lock (_sync)
            {
                return _tokens.Values.ToArray();
            }
        }
    }

    public Task<IssuedRefreshToken> IssueAsync(
        Guid staffId,
        Guid membershipIdSnapshot,
        IReadOnlyList<string> rolesSnapshot,
        Guid facilityIdSnapshot,
        string facilityNameSnapshot,
        string facilityTypeSnapshot,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            var issued = Create(
                staffId,
                membershipIdSnapshot,
                Guid.NewGuid(),
                rolesSnapshot,
                facilityIdSnapshot,
                facilityNameSnapshot,
                facilityTypeSnapshot,
                timeProvider.GetUtcNow());
            _tokens[issued.Record.RawToken] = issued.Record;
            return Task.FromResult(new IssuedRefreshToken(
                issued.Record.RawToken,
                issued.Record.ExpiresAt,
                issued.Record.CreatedAt));
        }
    }

    public Task<StaffRefreshRotationResult> RotateAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (string.IsNullOrWhiteSpace(refreshToken) || !_tokens.TryGetValue(refreshToken, out var existing))
            {
                return Task.FromResult(new StaffRefreshRotationResult(
                    StaffRefreshRotationStatus.Invalid,
                    null,
                    null));
            }

            var now = timeProvider.GetUtcNow();
            if (existing.UsedAt is not null)
            {
                if (now >= existing.UsedAt.Value &&
                    now - existing.UsedAt.Value <= _graceWindow &&
                    existing.ReplacedByTokenId is Guid replacementId)
                {
                    var replacement = _tokens.Values.FirstOrDefault(token => token.Id == replacementId);
                    if (replacement is not null &&
                        replacement.FamilyId == existing.FamilyId &&
                        replacement.StaffUserId == existing.StaffUserId &&
                        replacement.MembershipIdSnapshot == existing.MembershipIdSnapshot &&
                        replacement.UsedAt is null &&
                        replacement.RevokedAt is null &&
                        replacement.ExpiresAt > now)
                    {
                        return Task.FromResult(new StaffRefreshRotationResult(
                            StaffRefreshRotationStatus.Success,
                            existing.StaffUserId,
                            new IssuedRefreshToken(
                                replacement.RawToken,
                                replacement.ExpiresAt,
                                replacement.CreatedAt),
                            existing.RolesSnapshot,
                            existing.FacilityIdSnapshot,
                            IsGraceReplay: true,
                            existing.FacilityNameSnapshot,
                            existing.FacilityTypeSnapshot,
                            existing.MembershipIdSnapshot));
                    }
                }

                RevokeFamily(existing.FamilyId, now);
                return Task.FromResult(new StaffRefreshRotationResult(
                    StaffRefreshRotationStatus.Reused,
                    existing.StaffUserId,
                    null,
                    existing.RolesSnapshot,
                    existing.FacilityIdSnapshot,
                    FacilityNameSnapshot: existing.FacilityNameSnapshot,
                    FacilityTypeSnapshot: existing.FacilityTypeSnapshot,
                    MembershipIdSnapshot: existing.MembershipIdSnapshot));
            }

            if (existing.RevokedAt is not null)
            {
                return Task.FromResult(new StaffRefreshRotationResult(
                    StaffRefreshRotationStatus.Invalid,
                    existing.StaffUserId,
                    null,
                    existing.RolesSnapshot,
                    existing.FacilityIdSnapshot,
                    FacilityNameSnapshot: existing.FacilityNameSnapshot,
                    FacilityTypeSnapshot: existing.FacilityTypeSnapshot,
                    MembershipIdSnapshot: existing.MembershipIdSnapshot));
            }

            if (existing.ExpiresAt <= now)
            {
                existing.RevokedAt = now;
                return Task.FromResult(new StaffRefreshRotationResult(
                    StaffRefreshRotationStatus.Expired,
                    existing.StaffUserId,
                    null,
                    existing.RolesSnapshot,
                    existing.FacilityIdSnapshot,
                    FacilityNameSnapshot: existing.FacilityNameSnapshot,
                    FacilityTypeSnapshot: existing.FacilityTypeSnapshot,
                    MembershipIdSnapshot: existing.MembershipIdSnapshot));
            }

            existing.UsedAt = now;
            var replacementToken = Create(
                existing.StaffUserId,
                existing.MembershipIdSnapshot,
                existing.FamilyId,
                existing.RolesSnapshot,
                existing.FacilityIdSnapshot,
                existing.FacilityNameSnapshot,
                existing.FacilityTypeSnapshot,
                now);
            existing.ReplacedByTokenId = replacementToken.Record.Id;
            _tokens[replacementToken.Record.RawToken] = replacementToken.Record;
            return Task.FromResult(new StaffRefreshRotationResult(
                StaffRefreshRotationStatus.Success,
                existing.StaffUserId,
                new IssuedRefreshToken(
                    replacementToken.Record.RawToken,
                    replacementToken.Record.ExpiresAt,
                    replacementToken.Record.CreatedAt),
                existing.RolesSnapshot,
                existing.FacilityIdSnapshot,
                FacilityNameSnapshot: existing.FacilityNameSnapshot,
                FacilityTypeSnapshot: existing.FacilityTypeSnapshot,
                MembershipIdSnapshot: existing.MembershipIdSnapshot));
        }
    }

    public Task<RevokedRefreshSession?> RevokeSessionAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (string.IsNullOrWhiteSpace(refreshToken) || !_tokens.TryGetValue(refreshToken, out var existing))
            {
                return Task.FromResult<RevokedRefreshSession?>(null);
            }

            RevokeFamily(existing.FamilyId, timeProvider.GetUtcNow());
            return Task.FromResult<RevokedRefreshSession?>(new RevokedRefreshSession(
                existing.StaffUserId,
                existing.RolesSnapshot,
                existing.FacilityIdSnapshot,
                existing.MembershipIdSnapshot));
        }
    }

    public Task RevokeAllForStaffAsync(Guid staffId, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            var now = timeProvider.GetUtcNow();
            foreach (var token in _tokens.Values.Where(token => token.StaffUserId == staffId))
            {
                token.RevokedAt ??= now;
            }

            return Task.CompletedTask;
        }
    }

    public Task RevokeAllForMembershipAsync(Guid membershipId, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            var now = timeProvider.GetUtcNow();
            foreach (var token in _tokens.Values.Where(token => token.MembershipIdSnapshot == membershipId))
            {
                token.RevokedAt ??= now;
            }

            return Task.CompletedTask;
        }
    }

    public Task RevokeAllForFacilityAsync(Guid facilityId, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            var now = timeProvider.GetUtcNow();
            foreach (var token in _tokens.Values.Where(token => token.FacilityIdSnapshot == facilityId))
            {
                token.RevokedAt ??= now;
            }

            return Task.CompletedTask;
        }
    }

    private void RevokeFamily(Guid familyId, DateTimeOffset now)
    {
        foreach (var token in _tokens.Values.Where(token => token.FamilyId == familyId))
        {
            token.RevokedAt ??= now;
        }
    }

    private (TokenRecord Record, bool Created) Create(
        Guid staffId,
        Guid membershipIdSnapshot,
        Guid familyId,
        IReadOnlyList<string> rolesSnapshot,
        Guid facilityIdSnapshot,
        string facilityNameSnapshot,
        string facilityTypeSnapshot,
        DateTimeOffset now)
    {
        var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var record = new TokenRecord(
            Guid.NewGuid(),
            staffId,
            membershipIdSnapshot,
            familyId,
            rawToken,
            rolesSnapshot,
            facilityIdSnapshot,
            facilityNameSnapshot,
            facilityTypeSnapshot,
            now,
            now.Add(_lifetime));
        return (record, true);
    }

    public sealed class TokenRecord(
        Guid id,
        Guid staffUserId,
        Guid membershipIdSnapshot,
        Guid familyId,
        string rawToken,
        IReadOnlyList<string> rolesSnapshot,
        Guid facilityIdSnapshot,
        string facilityNameSnapshot,
        string facilityTypeSnapshot,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt)
    {
        public Guid Id { get; } = id;
        public Guid StaffUserId { get; } = staffUserId;
        public Guid MembershipIdSnapshot { get; } = membershipIdSnapshot;
        public Guid FamilyId { get; } = familyId;
        public string RawToken { get; } = rawToken;
        public IReadOnlyList<string> RolesSnapshot { get; } = rolesSnapshot.ToArray();
        public Guid FacilityIdSnapshot { get; } = facilityIdSnapshot;
        public string FacilityNameSnapshot { get; } = facilityNameSnapshot;
        public string FacilityTypeSnapshot { get; } = facilityTypeSnapshot;
        public DateTimeOffset CreatedAt { get; } = createdAt;
        public DateTimeOffset ExpiresAt { get; } = expiresAt;
        public DateTimeOffset? UsedAt { get; set; }
        public DateTimeOffset? RevokedAt { get; set; }
        public Guid? ReplacedByTokenId { get; set; }
    }
}
