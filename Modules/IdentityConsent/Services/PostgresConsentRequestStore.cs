using System.Security.Cryptography;
using System.Text;
using FydaHealth.Api.Data;
using FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using Microsoft.EntityFrameworkCore;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

/// <summary>
/// Consent request state machine persisted in PostgreSQL. Every transition locks the
/// request row (SELECT ... FOR UPDATE) inside a transaction so concurrent complete,
/// approve or verify-Otp calls cannot both advance the same request.
/// </summary>
public sealed class PostgresConsentRequestStore(IdentityDbContext db) : IConsentRequestStore
{
    public async Task<bool> CreateAsync(ConsentRequest request, CancellationToken cancellationToken = default)
    {
        db.ConsentRequests.Add(request);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            db.Entry(request).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<ConsentRequest?> GetAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        return await db.ConsentRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(request => request.Id == requestId, cancellationToken);
    }

    public async Task<ConsentRequest?> TryBeginCompletionAsync(
        Guid requestId,
        string state,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var request = await LockAsync(requestId, cancellationToken);
        if (request is null ||
            request.Status != ConsentRequestStatus.PendingFayda ||
            request.ExpiresAt <= now ||
            !FixedTimeEquals(request.State, state))
        {
            return null;
        }

        var original = Snapshot(request);
        request.State = string.Empty;
        request.Status = ConsentRequestStatus.Completing;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return original;
    }

    public async Task<bool> CompleteFaydaAsync(
        Guid requestId,
        FaydaIdentity identity,
        string approvalTokenHash,
        DateTimeOffset approvalExpiresAt,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var request = await LockAsync(requestId, cancellationToken);
        if (request is null || request.Status != ConsentRequestStatus.Completing)
        {
            return false;
        }

        request.Nonce = string.Empty;
        request.Identity = identity;
        request.ApprovalTokenHash = approvalTokenHash;
        request.ApprovalExpiresAt = approvalExpiresAt;
        request.Status = ConsentRequestStatus.AwaitingPatientApproval;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task FailCompletionAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var request = await LockAsync(requestId, cancellationToken);
        if (request is null || request.Status != ConsentRequestStatus.Completing)
        {
            return;
        }

        request.Nonce = string.Empty;
        request.Status = ConsentRequestStatus.Failed;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<ConsentRequest?> TryBeginApprovalAsync(
        Guid requestId,
        string approvalTokenHash,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var request = await LockAsync(requestId, cancellationToken);
        if (request is null ||
            request.Status != ConsentRequestStatus.AwaitingPatientApproval ||
            request.ApprovalExpiresAt <= now ||
            request.ApprovalTokenHash is null ||
            !FixedTimeEquals(request.ApprovalTokenHash, approvalTokenHash))
        {
            return null;
        }

        var original = Snapshot(request);
        request.ApprovalTokenHash = null;
        request.Status = ConsentRequestStatus.Approving;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return original;
    }

    public async Task<ConsentRequest?> TryBeginOtpVerificationAsync(
        Guid requestId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var request = await LockAsync(requestId, cancellationToken);
        if (request is null ||
            request.Status != ConsentRequestStatus.PendingOtp ||
            request.ExpiresAt <= now ||
            request.PatientId is null ||
            request.OtpChallengeId is null)
        {
            return null;
        }

        var original = Snapshot(request);
        request.Status = ConsentRequestStatus.VerifyingOtp;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return original;
    }

    public async Task<bool> FinishOtpAsync(Guid requestId, bool approved, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var request = await LockAsync(requestId, cancellationToken);
        if (request is null || request.Status != ConsentRequestStatus.VerifyingOtp)
        {
            return false;
        }

        request.Status = approved ? ConsentRequestStatus.Approved : ConsentRequestStatus.Failed;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> FinishApprovalAsync(
        Guid requestId,
        ConsentRequestStatus status,
        CancellationToken cancellationToken = default)
    {
        if (status is not (ConsentRequestStatus.Approved or ConsentRequestStatus.Declined))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var request = await LockAsync(requestId, cancellationToken);
        if (request is null || request.Status != ConsentRequestStatus.Approving)
        {
            return false;
        }

        request.Status = status;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private async Task<ConsentRequest?> LockAsync(Guid requestId, CancellationToken cancellationToken)
    {
        // ToListAsync avoids EF composing a subquery around the FOR UPDATE clause.
        var rows = await db.ConsentRequests
            .FromSqlInterpolated($"SELECT * FROM identity.consent_requests WHERE id = {requestId} FOR UPDATE")
            .ToListAsync(cancellationToken);
        return rows.SingleOrDefault();
    }

    private static ConsentRequest Snapshot(ConsentRequest source) => new()
    {
        Id = source.Id,
        StaffId = source.StaffId,
        FacilityId = source.FacilityId,
        Scope = source.Scope,
        Purpose = source.Purpose,
        ExpiresAt = source.ExpiresAt,
        State = source.State,
        Nonce = source.Nonce,
        Status = source.Status,
        IdentitySubject = source.IdentitySubject,
        IdentityFullName = source.IdentityFullName,
        IdentityPhone = source.IdentityPhone,
        ApprovalTokenHash = source.ApprovalTokenHash,
        ApprovalExpiresAt = source.ApprovalExpiresAt,
        PatientId = source.PatientId,
        OtpChallengeId = source.OtpChallengeId,
        Standing = source.Standing,
        CreatedAt = source.CreatedAt
    };

    private static bool FixedTimeEquals(string expected, string actual)
    {
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(actual));
    }
}
