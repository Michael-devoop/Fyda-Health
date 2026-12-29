using FydaHealth.Api.Data;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.EntityFrameworkCore;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public sealed class PostgresStaffUserStore(
    IdentityDbContext db,
    TimeProvider? timeProvider = null) : IStaffUserStore
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public async Task<StaffUser?> FindByPhoneAsync(string phoneNumber, CancellationToken cancellationToken = default)
    {
        var normalized = IdentityNormalization.NormalizePhone(phoneNumber);
        return await db.StaffUsers
            .AsNoTracking()
            .Include(user => user.Memberships)
            .FirstOrDefaultAsync(user => user.NormalizedPhone == normalized, cancellationToken);
    }

    public async Task<StaffUser?> GetAsync(Guid staffId, CancellationToken cancellationToken = default)
    {
        return await db.StaffUsers
            .AsNoTracking()
            .Include(user => user.Memberships)
            .FirstOrDefaultAsync(user => user.Id == staffId, cancellationToken);
    }

    public async Task AddAsync(StaffUser user, CancellationToken cancellationToken = default)
    {
        Normalize(user);
        db.StaffUsers.Add(user);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            db.Entry(user).State = EntityState.Detached;
            foreach (var membership in user.Memberships)
            {
                db.Entry(membership).State = EntityState.Detached;
            }
        }
    }

    public async Task UpdateAsync(StaffUser user, CancellationToken cancellationToken = default)
    {
        var existing = await db.StaffUsers
            .Include(candidate => candidate.Memberships)
            .FirstOrDefaultAsync(candidate => candidate.Id == user.Id, cancellationToken);

        if (existing is null)
        {
            await AddAsync(user, cancellationToken);
            return;
        }

        Normalize(user);
        var normalizedPhone = user.NormalizedPhone;
        var phoneChanged = !string.Equals(existing.NormalizedPhone, normalizedPhone, StringComparison.Ordinal);
        var passwordChanged = !string.Equals(existing.PasswordHash, user.PasswordHash, StringComparison.Ordinal);
        var revokeAllStaffTokens = !user.IsActive || phoneChanged || passwordChanged;

        existing.FullName = user.FullName;
        existing.PhoneNumber = user.PhoneNumber;
        existing.NormalizedPhone = normalizedPhone;
        existing.PasswordHash = user.PasswordHash;
        existing.IsActive = user.IsActive;
        existing.LicenseNumber = user.LicenseNumber;
        existing.Specialty = user.Specialty;
        existing.ContactEmail = user.ContactEmail;
        existing.MustChangePassword = user.MustChangePassword;
        existing.TemporaryPasswordExpiresAt = user.TemporaryPasswordExpiresAt;
        existing.InviteCodeHash = user.InviteCodeHash;
        existing.InviteExpiresAt = user.InviteExpiresAt;
        existing.InviteConsumedAt = user.InviteConsumedAt;

        var existingById = existing.Memberships.ToDictionary(membership => membership.Id);
        var membershipIdsToRevoke = new HashSet<Guid>();

        foreach (var incoming in user.Memberships)
        {
            var incomingRoles = AuthorizationRoles.NormalizeStaffRoles(incoming.Roles);
            if (incoming.Id == Guid.Empty)
            {
                incoming.Id = Guid.NewGuid();
            }

            if (!existingById.TryGetValue(incoming.Id, out var current))
            {
                current = new StaffFacilityMembership
                {
                    Id = incoming.Id,
                    StaffUserId = existing.Id
                };
                existing.Memberships.Add(current);
            }
            else
            {
                var currentRoles = AuthorizationRoles.NormalizeStaffRoles(current.Roles);
                var accessContextChanged =
                    current.FacilityId != incoming.FacilityId ||
                    !currentRoles.SequenceEqual(incomingRoles, StringComparer.Ordinal) ||
                    !string.Equals(current.Status, incoming.Status, StringComparison.Ordinal);
                if (accessContextChanged)
                {
                    membershipIdsToRevoke.Add(current.Id);
                }
            }

            current.FacilityId = incoming.FacilityId;
            current.Roles = incomingRoles.ToList();
            current.Status = incoming.Status;
            current.CreatedAt = incoming.CreatedAt == default ? current.CreatedAt : incoming.CreatedAt;
            current.VerifiedAt = incoming.VerifiedAt;
            current.VerifiedBy = incoming.VerifiedBy;
            current.RejectedAt = incoming.RejectedAt;
            current.RejectionReason = incoming.RejectionReason;
        }

        var now = _timeProvider.GetUtcNow();
        if (revokeAllStaffTokens)
        {
            var tokens = await db.StaffRefreshTokens
                .Where(token => token.StaffUserId == user.Id && token.RevokedAt == null)
                .ToListAsync(cancellationToken);
            foreach (var token in tokens)
            {
                token.RevokedAt = now;
            }
        }
        else if (membershipIdsToRevoke.Count > 0)
        {
            var tokens = await db.StaffRefreshTokens
                .Where(token => membershipIdsToRevoke.Contains(token.MembershipIdSnapshot) && token.RevokedAt == null)
                .ToListAsync(cancellationToken);
            foreach (var token in tokens)
            {
                token.RevokedAt = now;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StaffUser>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await db.StaffUsers
            .AsNoTracking()
            .Include(user => user.Memberships)
            .ToListAsync(cancellationToken);
    }

    private static void Normalize(StaffUser user)
    {
        user.NormalizedPhone = IdentityNormalization.NormalizePhone(user.PhoneNumber);
        foreach (var membership in user.Memberships)
        {
            membership.StaffUserId = user.Id;
            if (membership.Id == Guid.Empty)
            {
                membership.Id = Guid.NewGuid();
            }

            membership.Roles = AuthorizationRoles.NormalizeStaffRoles(membership.Roles).ToList();
            if (!StaffMembershipStatuses.All.Contains(membership.Status, StringComparer.Ordinal))
            {
                membership.Status = StaffMembershipStatuses.PendingVerification;
            }
        }
    }
}
