using FydaHealth.Api.Data;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using Microsoft.EntityFrameworkCore;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public sealed class PostgresStaffUserStore(IdentityDbContext db) : IStaffUserStore
{
    public async Task<StaffUser?> FindByPhoneAsync(string phoneNumber, CancellationToken cancellationToken = default)
    {
        var normalized = IdentityNormalization.NormalizePhone(phoneNumber);
        return await db.StaffUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(user => user.NormalizedPhone == normalized, cancellationToken);
    }

    public async Task<StaffUser?> GetAsync(Guid staffId, CancellationToken cancellationToken = default)
    {
        return await db.StaffUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(user => user.Id == staffId, cancellationToken);
    }

    public async Task AddAsync(StaffUser user, CancellationToken cancellationToken = default)
    {
        user.NormalizedPhone = IdentityNormalization.NormalizePhone(user.PhoneNumber);
        db.StaffUsers.Add(user);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            db.Entry(user).State = EntityState.Detached;
        }
    }

    public async Task UpdateAsync(StaffUser user, CancellationToken cancellationToken = default)
    {
        var normalizedPhone = IdentityNormalization.NormalizePhone(user.PhoneNumber);
        var updated = await db.StaffUsers
            .Where(existing => existing.Id == user.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(existing => existing.FullName, user.FullName)
                .SetProperty(existing => existing.PhoneNumber, user.PhoneNumber)
                .SetProperty(existing => existing.NormalizedPhone, normalizedPhone)
                .SetProperty(existing => existing.PasswordHash, user.PasswordHash)
                .SetProperty(existing => existing.Role, user.Role)
                .SetProperty(existing => existing.FacilityId, user.FacilityId)
                .SetProperty(existing => existing.IsActive, user.IsActive), cancellationToken);

        if (updated == 0)
        {
            await AddAsync(user, cancellationToken);
        }
    }

    public async Task<IReadOnlyList<StaffUser>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await db.StaffUsers.AsNoTracking().ToListAsync(cancellationToken);
    }
}
