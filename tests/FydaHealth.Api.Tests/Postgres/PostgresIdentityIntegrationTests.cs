using System.Collections.Concurrent;
using FaydHealth.Api.Configuration;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Authorization;
using FaydHealth.Api.Shared.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Xunit;

namespace FydaHealth.Api.Tests;

[Collection(PostgresTestDatabase.CollectionName)]
public sealed class PostgresIdentityIntegrationTests(PostgresTestDatabase database)
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly JwtOptions TestJwtOptions = new()
    {
        Issuer = "FydaHealth.Api.Tests",
        Audience = "FydaHealth.Tests.Client",
        SigningKey = "fydahealth-tests-only-jwt-signing-key-2026-32-bytes-minimum",
        TokenLifetimeMinutes = 15,
        RefreshTokenLifetimeDays = 7,
        RefreshTokenGraceSeconds = 15
    };

    [PostgresFact]
    public async Task StaffStoreAndRefreshTokens_PersistMembershipsAndRevokeOnlyAffectedFacilityTokens()
    {
        await database.ResetAsync();
        var options = database.OptionsFor<IdentityDbContext>(IdentityDbContext.Schema);
        var clock = new TestTimeProvider(Now);
        var facilityA = Guid.NewGuid();
        var facilityB = Guid.NewGuid();
        var staff = new StaffUser
        {
            FullName = "Dr. Multi Facility",
            PhoneNumber = "0911223301",
            PasswordHash = "password-hash",
            IsActive = true,
            Memberships =
            [
                new StaffFacilityMembership
                {
                    FacilityId = facilityA,
                    Roles = [AuthorizationRoles.Doctor],
                    Status = StaffMembershipStatuses.Active,
                    CreatedAt = Now,
                    VerifiedAt = Now
                },
                new StaffFacilityMembership
                {
                    FacilityId = facilityB,
                    Roles = [AuthorizationRoles.Nurse, AuthorizationRoles.Pharmacist],
                    Status = StaffMembershipStatuses.PendingVerification,
                    CreatedAt = Now
                }
            ]
        };

        await using (var db = new IdentityDbContext(options))
        {
            var store = new PostgresStaffUserStore(db, clock);
            await store.AddAsync(staff);

            // Duplicate normalized phone must be ignored via PostgreSQL unique-violation handling.
            var duplicate = new StaffUser
            {
                FullName = "Duplicate",
                PhoneNumber = "0911 223 301",
                PasswordHash = "other-hash",
                IsActive = true,
                Memberships =
                [
                    new StaffFacilityMembership
                    {
                        FacilityId = Guid.NewGuid(),
                        Roles = [AuthorizationRoles.Nurse],
                        Status = StaffMembershipStatuses.Active
                    }
                ]
            };
            await store.AddAsync(duplicate);
        }

        Guid membershipAId;
        Guid membershipBId;
        await using (var db = new IdentityDbContext(options))
        {
            Assert.Equal(1, await db.StaffUsers.CountAsync());
            Assert.Equal(2, await db.StaffFacilityMemberships.CountAsync());

            var store = new PostgresStaffUserStore(db, clock);
            var loaded = await store.FindByPhoneAsync("0911 223 301");
            Assert.NotNull(loaded);
            Assert.Equal(staff.Id, loaded.Id);
            Assert.Equal(2, loaded.Memberships.Count);
            var membershipA = loaded.FindMembership(facilityA)!;
            var membershipB = loaded.FindMembership(facilityB)!;
            Assert.Equal([AuthorizationRoles.Doctor], membershipA.Roles);
            Assert.Equal(
                [AuthorizationRoles.Nurse, AuthorizationRoles.Pharmacist],
                membershipB.Roles);
            Assert.Equal(StaffMembershipStatuses.PendingVerification, membershipB.Status);
            membershipAId = membershipA.Id;
            membershipBId = membershipB.Id;
        }

        await using (var db = new IdentityDbContext(options))
        {
            var tokens = new PostgresStaffRefreshTokenService(db, Options.Create(TestJwtOptions), clock);
            await tokens.IssueAsync(
                staff.Id,
                membershipAId,
                [AuthorizationRoles.Doctor],
                facilityA,
                "Facility A",
                "Hospital");
            await tokens.IssueAsync(
                staff.Id,
                membershipBId,
                [AuthorizationRoles.Nurse, AuthorizationRoles.Pharmacist],
                facilityB,
                "Facility B",
                "Pharmacy");
        }

        await using (var db = new IdentityDbContext(options))
        {
            var store = new PostgresStaffUserStore(db, clock);
            var loaded = await store.GetAsync(staff.Id);
            Assert.NotNull(loaded);
            var membershipA = loaded.FindMembership(facilityA)!;
            membershipA.Roles = [AuthorizationRoles.Nurse];
            await store.UpdateAsync(loaded);
        }

        await using (var db = new IdentityDbContext(options))
        {
            var tokenRows = await db.StaffRefreshTokens.ToListAsync();
            Assert.Equal(2, tokenRows.Count);
            var tokenA = Assert.Single(tokenRows, token => token.MembershipIdSnapshot == membershipAId);
            var tokenB = Assert.Single(tokenRows, token => token.MembershipIdSnapshot == membershipBId);
            Assert.NotNull(tokenA.RevokedAt);
            Assert.Null(tokenB.RevokedAt);
            Assert.Equal([AuthorizationRoles.Doctor], tokenA.RolesSnapshot);
            Assert.Equal(
                [AuthorizationRoles.Nurse, AuthorizationRoles.Pharmacist],
                tokenB.RolesSnapshot);

            var membershipA = await db.StaffFacilityMemberships.SingleAsync(m => m.Id == membershipAId);
            Assert.Equal([AuthorizationRoles.Nurse], membershipA.Roles);
        }
    }

    [PostgresFact]
    public async Task StaffMembershipConstraint_RejectsEmptyRolesInPostgres()
    {
        await database.ResetAsync();
        var options = database.OptionsFor<IdentityDbContext>(IdentityDbContext.Schema);

        await using var db = new IdentityDbContext(options);
        var invalid = new StaffUser
        {
            FullName = "Invalid Membership",
            PhoneNumber = "0911223399",
            NormalizedPhone = "0911223399",
            PasswordHash = "hash",
            IsActive = true,
            Memberships =
            [
                new StaffFacilityMembership
                {
                    FacilityId = Guid.NewGuid(),
                    Roles = [],
                    Status = StaffMembershipStatuses.Active
                }
            ]
        };
        invalid.Memberships[0].StaffUserId = invalid.Id;
        db.StaffUsers.Add(invalid);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        var postgres = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal(PostgresErrorCodes.CheckViolation, postgres.SqlState);
        Assert.Equal("ck_staff_facility_memberships_roles_valid", postgres.ConstraintName);
    }

    [PostgresFact]
    public async Task RefreshTokenRotation_SerializesConcurrentCallsAndReusedTokenRevokesFamily()
    {
        await database.ResetAsync();
        var options = database.OptionsFor<IdentityDbContext>(IdentityDbContext.Schema);
        var clock = new TestTimeProvider(Now);
        var staffId = Guid.NewGuid();
        var membershipId = Guid.NewGuid();
        var facilityId = Guid.NewGuid();
        IssuedRefreshToken issued;

        await using (var db = new IdentityDbContext(options))
        {
            var tokens = new PostgresStaffRefreshTokenService(db, Options.Create(TestJwtOptions), clock);
            issued = await tokens.IssueAsync(
                staffId,
                membershipId,
                [AuthorizationRoles.Doctor],
                facilityId,
                "Concurrency Hospital",
                "Hospital");
        }

        async Task<StaffRefreshRotationResult> RotateOnceAsync()
        {
            await using var db = new IdentityDbContext(options);
            var tokens = new PostgresStaffRefreshTokenService(db, Options.Create(TestJwtOptions), clock);
            return await tokens.RotateAsync(issued.Token);
        }

        var results = await Task.WhenAll(RotateOnceAsync(), RotateOnceAsync());

        Assert.All(results, result => Assert.Equal(StaffRefreshRotationStatus.Success, result.Status));
        Assert.Equal(1, results.Count(result => result.IsGraceReplay));
        Assert.All(results, result => Assert.NotNull(result.RefreshToken));
        Assert.Equal(results[0].RefreshToken!.Token, results[1].RefreshToken!.Token);
        Assert.Equal(membershipId, results[0].MembershipIdSnapshot);
        Assert.Equal(facilityId, results[0].FacilityIdSnapshot);

        await using (var db = new IdentityDbContext(options))
        {
            var rows = await db.StaffRefreshTokens.ToListAsync();
            Assert.Equal(2, rows.Count);
            var used = Assert.Single(rows, row => row.UsedAt is not null);
            var replacement = Assert.Single(rows, row => row.UsedAt is null);
            Assert.Equal(replacement.Id, used.ReplacedByTokenId);
            Assert.All(rows, row => Assert.Null(row.RevokedAt));
        }

        clock.Advance(TimeSpan.FromSeconds(TestJwtOptions.RefreshTokenGraceSeconds + 1));

        await using (var db = new IdentityDbContext(options))
        {
            var tokens = new PostgresStaffRefreshTokenService(db, Options.Create(TestJwtOptions), clock);
            var replay = await tokens.RotateAsync(issued.Token);
            Assert.Equal(StaffRefreshRotationStatus.Reused, replay.Status);
        }

        await using (var db = new IdentityDbContext(options))
        {
            var rows = await db.StaffRefreshTokens.ToListAsync();
            Assert.Equal(2, rows.Count);
            Assert.All(rows, row => Assert.NotNull(row.RevokedAt));

            var tokens = new PostgresStaffRefreshTokenService(db, Options.Create(TestJwtOptions), clock);
            var rotatedAgain = await tokens.RotateAsync(results[0].RefreshToken!.Token);
            Assert.Equal(StaffRefreshRotationStatus.Invalid, rotatedAgain.Status);
        }
    }

    [PostgresFact]
    public async Task OtpService_UsesPostgresLocksForConcurrentRateLimitAndConsumesCodeOnce()
    {
        await database.ResetAsync();
        var options = database.OptionsFor<IdentityDbContext>(IdentityDbContext.Schema);
        var clock = new TestTimeProvider(Now);
        var sender = new RecordingNotificationSender();
        var subjectId = Guid.NewGuid();
        const string concurrentPhone = "0911223311";

        async Task<OtpIssueResult> IssueConcurrentlyAsync()
        {
            await using var db = new IdentityDbContext(options);
            var service = new PostgresOtpService(db, sender, clock);
            return await service.IssueAsync(concurrentPhone, OtpPurpose.StaffMfa, subjectId);
        }

        var concurrent = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(_ => IssueConcurrentlyAsync()));

        Assert.Equal(5, concurrent.Count(result => result.Status == OtpIssueStatus.Success));
        Assert.Equal(3, concurrent.Count(result => result.Status == OtpIssueStatus.RateLimited));
        Assert.Equal(5, sender.Otps.Count(otp => otp.PhoneNumber == concurrentPhone));

        sender.Otps.Clear();
        Guid challengeId;
        await using (var db = new IdentityDbContext(options))
        {
            var service = new PostgresOtpService(db, sender, clock);
            var issued = await service.IssueAsync("0911223322", OtpPurpose.StaffMfa, subjectId);
            Assert.Equal(OtpIssueStatus.Success, issued.Status);
            challengeId = issued.ChallengeId!.Value;
        }

        var sent = Assert.Single(sender.Otps);
        Assert.Equal("0911223322", sent.PhoneNumber);

        await using (var db = new IdentityDbContext(options))
        {
            var service = new PostgresOtpService(db, sender, clock);
            var verified = await service.VerifyAsync(challengeId, sent.Code);
            Assert.Equal(OtpVerificationStatus.Success, verified.Status);
        }

        await using (var db = new IdentityDbContext(options))
        {
            var service = new PostgresOtpService(db, sender, clock);
            var replay = await service.VerifyAsync(challengeId, sent.Code);
            Assert.Equal(OtpVerificationStatus.AlreadyUsed, replay.Status);
        }
    }

    private sealed class RecordingNotificationSender : INotificationSender
    {
        public ConcurrentBag<SentOtp> Otps { get; } = [];

        public Task SendOtpAsync(
            string phoneNumber,
            string code,
            string purpose,
            CancellationToken cancellationToken = default)
        {
            Otps.Add(new SentOtp(phoneNumber, code));
            return Task.CompletedTask;
        }

        public Task SendStaffInviteAsync(
            string phoneNumber,
            string inviteCode,
            DateTimeOffset expiresAt,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendConsentReceiptAsync(
            Guid patientId,
            Guid facilityId,
            string purpose,
            DateTimeOffset expiresAt,
            bool revoked,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendEmergencyAccessNoticeAsync(
            Guid patientId,
            Guid facilityId,
            string reason,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed record SentOtp(string PhoneNumber, string Code);
}
