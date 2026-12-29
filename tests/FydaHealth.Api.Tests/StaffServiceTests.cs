using FydaHealth.Api.Modules.Facilities.Services;
using FydaHealth.Api.Modules.Staff.DTOs;
using FydaHealth.Api.Modules.Staff.Services;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Authorization;
using FaydHealth.Api.Shared.Notifications;
using Xunit;

namespace FydaHealth.Api.Tests;

public sealed class StaffServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid FacilityA = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid FacilityB = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task AddStaffCreatesCanonicalIdentityAccountAndPendingMembership()
    {
        var setup = CreateSetup();

        var (staff, error) = await setup.Service.AddStaffAsync(FacilityA, new CreateStaffRequest
        {
            FullName = "Dr. New Hire",
            LicenseNumber = "LIC-100",
            Role = AuthorizationRoles.Doctor,
            ContactPhone = "0911223344",
            ContactEmail = "new@example.test"
        });

        Assert.Null(error);
        Assert.NotNull(staff);
        Assert.Equal(FacilityA, staff!.FacilityId);
        Assert.Equal("Inactive", staff.Status);
        Assert.Equal(AuthorizationRoles.Doctor, staff.Role);

        var stored = await setup.StaffStore.GetAsync(staff.StaffId);
        Assert.NotNull(stored);
        Assert.Empty(stored!.PasswordHash);
        var membership = Assert.Single(stored.Memberships);
        Assert.Equal(staff.MembershipId, membership.Id);
        Assert.Equal(FacilityA, membership.FacilityId);
        Assert.Equal(StaffMembershipStatuses.PendingVerification, membership.Status);
    }

    [Fact]
    public async Task VerificationActivatesMembershipAndSendsOneTimeInviteOnlyForNewAccount()
    {
        var setup = CreateSetup();
        var (added, _) = await setup.Service.AddStaffAsync(FacilityA, new CreateStaffRequest
        {
            FullName = "Nurse New",
            LicenseNumber = "LIC-101",
            Role = AuthorizationRoles.Nurse,
            ContactPhone = "0911223345"
        });

        var (verified, error) = await setup.Service.VerifyStaffAsync(
            added!.StaffId,
            new VerifyStaffRequest { IsApproved = true },
            Guid.NewGuid());

        Assert.Null(error);
        Assert.Equal("Active", verified!.Status);
        var stored = await setup.StaffStore.GetAsync(added.StaffId);
        var membership = Assert.Single(stored!.Memberships);
        Assert.Equal(StaffMembershipStatuses.Active, membership.Status);
        Assert.NotNull(membership.VerifiedAt);
        Assert.NotNull(stored.InviteCodeHash);
        Assert.Equal(Now.Add(StaffOnboarding.InviteLifetime), stored.InviteExpiresAt);

        var sent = Assert.Single(setup.Notifications.Invites);
        Assert.Equal(stored.PhoneNumber, sent.PhoneNumber);
        Assert.Equal(Now.Add(StaffOnboarding.InviteLifetime), sent.ExpiresAt);
        Assert.True(StaffOnboarding.VerifySecret(sent.Code, stored.InviteCodeHash));

        // A second facility membership for an account that already set a password must not
        // reset the password or send another onboarding invite.
        await setup.StaffStore.UpdateAsync(new StaffUser
        {
            Id = stored.Id,
            FullName = stored.FullName,
            PhoneNumber = stored.PhoneNumber,
            NormalizedPhone = stored.NormalizedPhone,
            PasswordHash = setup.Passwords.Hash("ExistingPassw0rd!"),
            IsActive = true,
            LicenseNumber = stored.LicenseNumber,
            Memberships = stored.Memberships
        });
        setup.Notifications.Invites.Clear();

        var (secondMembership, secondError) = await setup.Service.AddStaffAsync(FacilityB, new CreateStaffRequest
        {
            FullName = "Nurse New",
            LicenseNumber = "LIC-101",
            Role = AuthorizationRoles.Pharmacist,
            ContactPhone = "0911223345"
        });
        Assert.Null(secondError);
        Assert.Equal(FacilityB, secondMembership!.FacilityId);

        var (secondVerified, verifyError) = await setup.Service.VerifyStaffAsync(
            added.StaffId,
            new VerifyStaffRequest { IsApproved = true, FacilityId = FacilityB },
            Guid.NewGuid());
        Assert.Null(verifyError);
        Assert.Equal("Active", secondVerified!.Status);
        Assert.Empty(setup.Notifications.Invites);
        var afterSecondVerification = await setup.StaffStore.GetAsync(added.StaffId);
        Assert.True(setup.Passwords.Verify("ExistingPassw0rd!", afterSecondVerification!.PasswordHash));
    }

    [Fact]
    public async Task RoleChangeRevokesOnlyThatMembershipRefreshTokens()
    {
        var setup = CreateSetup();
        var staff = await AddActiveStaffWithTwoMembershipsAsync(setup);
        var facilityAToken = await setup.RefreshTokens.IssueAsync(
            staff.Id, staff.Memberships[0].Id, staff.Memberships[0].Roles,
            FacilityA, "Facility A", "Hospital");
        var facilityBToken = await setup.RefreshTokens.IssueAsync(
            staff.Id, staff.Memberships[1].Id, staff.Memberships[1].Roles,
            FacilityB, "Facility B", "Pharmacy");

        var (updated, error) = await setup.Service.UpdateStaffRolesAsync(
            staff.Id,
            FacilityA,
            new UpdateStaffRolesRequest { Role = AuthorizationRoles.Nurse },
            callerIsAdmin: true);

        Assert.Null(error);
        Assert.Equal(new[] { AuthorizationRoles.Nurse }, updated!.Roles);
        Assert.NotNull(setup.RefreshTokens.Tokens.Single(token => token.RawToken == facilityAToken.Token).RevokedAt);
        Assert.Null(setup.RefreshTokens.Tokens.Single(token => token.RawToken == facilityBToken.Token).RevokedAt);
    }

    [Fact]
    public async Task FacilityAdminCannotAssignOrModifySuperAdminRole()
    {
        var setup = CreateSetup();
        var staff = await AddActiveStaffWithTwoMembershipsAsync(setup);

        var (_, error) = await setup.Service.UpdateStaffRolesAsync(
            staff.Id,
            FacilityA,
            new UpdateStaffRolesRequest { Role = AuthorizationRoles.Admin },
            callerIsAdmin: false);
        Assert.Equal("FORBIDDEN_ROLE", error);

        var adminAccount = new StaffUser
        {
            FullName = "Super Admin",
            PhoneNumber = "0911223399",
            PasswordHash = setup.Passwords.Hash("Passw0rd!"),
            IsActive = true,
            Memberships =
            [
                new StaffFacilityMembership
                {
                    FacilityId = FacilityA,
                    Roles = [AuthorizationRoles.Admin],
                    Status = StaffMembershipStatuses.Active,
                    CreatedAt = Now
                }
            ]
        };
        adminAccount.Memberships[0].StaffUserId = adminAccount.Id;
        await setup.StaffStore.AddAsync(adminAccount);
        var (_, adminError) = await setup.Service.UpdateStaffRolesAsync(
            adminAccount.Id,
            FacilityA,
            new UpdateStaffRolesRequest { Role = AuthorizationRoles.Doctor },
            callerIsAdmin: false);
        Assert.Equal("FORBIDDEN_ROLE", adminError);
    }

    [Fact]
    public async Task SuspendRevokesMembershipTokensAndDeactivateRevokesAccountTokens()
    {
        var setup = CreateSetup();
        var staff = await AddActiveStaffWithTwoMembershipsAsync(setup);
        var tokenA = await setup.RefreshTokens.IssueAsync(
            staff.Id, staff.Memberships[0].Id, staff.Memberships[0].Roles,
            FacilityA, "Facility A", "Hospital");
        var tokenB = await setup.RefreshTokens.IssueAsync(
            staff.Id, staff.Memberships[1].Id, staff.Memberships[1].Roles,
            FacilityB, "Facility B", "Pharmacy");

        var (suspended, error) = await setup.Service.SuspendStaffAsync(staff.Id, FacilityA);
        Assert.Null(error);
        Assert.Equal("Suspended", suspended!.Status);
        Assert.NotNull(setup.RefreshTokens.Tokens.Single(token => token.RawToken == tokenA.Token).RevokedAt);
        Assert.Null(setup.RefreshTokens.Tokens.Single(token => token.RawToken == tokenB.Token).RevokedAt);

        var (deactivated, deactivateError) = await setup.Service.DeactivateStaffAsync(staff.Id, FacilityB);
        Assert.Null(deactivateError);
        Assert.Equal("Suspended", deactivated!.Status);
        var stored = await setup.StaffStore.GetAsync(staff.Id);
        Assert.False(stored!.IsActive);
        Assert.NotNull(setup.RefreshTokens.Tokens.Single(token => token.RawToken == tokenB.Token).RevokedAt);
    }

    [Fact]
    public async Task TemporaryPasswordFallbackIsSingleUseTwentyFourHourAndRevokesTokens()
    {
        var setup = CreateSetup();
        var staff = await AddActiveStaffWithTwoMembershipsAsync(setup);
        var token = await setup.RefreshTokens.IssueAsync(
            staff.Id, staff.Memberships[0].Id, staff.Memberships[0].Roles,
            FacilityA, "Facility A", "Hospital");

        var (temporary, error) = await setup.Service.IssueTemporaryPasswordAsync(staff.Id, FacilityA);
        Assert.Null(error);
        Assert.NotNull(temporary);
        Assert.False(string.IsNullOrWhiteSpace(temporary!.TemporaryPassword));
        Assert.Equal(Now.Add(StaffOnboarding.TemporaryPasswordLifetime), temporary.ExpiresAt);

        var stored = await setup.StaffStore.GetAsync(staff.Id);
        Assert.True(stored!.MustChangePassword);
        Assert.Equal(Now.Add(StaffOnboarding.TemporaryPasswordLifetime), stored.TemporaryPasswordExpiresAt);
        Assert.True(setup.Passwords.Verify(temporary.TemporaryPassword, stored.PasswordHash));
        Assert.NotNull(setup.RefreshTokens.Tokens.Single(item => item.RawToken == token.Token).RevokedAt);
    }

    [Fact]
    public async Task FacilityScopedQueriesOnlyReturnMembershipsAtThatFacility()
    {
        var setup = CreateSetup();
        var staff = await AddActiveStaffWithTwoMembershipsAsync(setup);

        var facilityAStaff = await setup.Service.GetStaffByFacilityAsync(FacilityA, null);
        var facilityBStaff = await setup.Service.GetStaffByFacilityAsync(FacilityB, null);
        var single = Assert.Single(facilityAStaff);
        Assert.Single(facilityBStaff);
        Assert.Equal(FacilityA, single.FacilityId);
        Assert.Equal(staff.Id, single.StaffId);
        Assert.NotEqual(single.MembershipId, facilityBStaff[0].MembershipId);
    }

    private static async Task<StaffUser> AddActiveStaffWithTwoMembershipsAsync(Setup setup)
    {
        var staff = new StaffUser
        {
            FullName = "Dr. Multi Facility",
            PhoneNumber = "0911223388",
            PasswordHash = setup.Passwords.Hash("Passw0rd!"),
            IsActive = true,
            Memberships =
            [
                new StaffFacilityMembership
                {
                    FacilityId = FacilityA,
                    Roles = [AuthorizationRoles.Doctor],
                    Status = StaffMembershipStatuses.Active,
                    CreatedAt = Now
                },
                new StaffFacilityMembership
                {
                    FacilityId = FacilityB,
                    Roles = [AuthorizationRoles.Pharmacist],
                    Status = StaffMembershipStatuses.Active,
                    CreatedAt = Now
                }
            ]
        };
        foreach (var membership in staff.Memberships)
        {
            membership.StaffUserId = staff.Id;
        }

        await setup.StaffStore.AddAsync(staff);
        return staff;
    }

    [Fact]
    public async Task FailedInviteSmsKeepsTheApprovalAndCanBeResent()
    {
        var setup = CreateSetup();
        setup.Notifications.FailInvites = true;
        var (added, _) = await setup.Service.AddStaffAsync(FacilityA, new CreateStaffRequest
        {
            FullName = "New Nurse",
            ContactPhone = "0933000001",
            LicenseNumber = "LIC-SMS-1",
            Role = "Nurse"
        });

        var (approved, error) = await setup.Service.VerifyStaffAsync(
            added!.StaffId, new VerifyStaffRequest { IsApproved = true, FacilityId = FacilityA });

        Assert.Null(error);
        Assert.Equal("Active", approved!.Status);
        Assert.True(approved.InvitationSmsFailed);
        Assert.True(approved.InvitationPending);

        var (_, stillFailing) = await setup.Service.ResendInvitationAsync(added.StaffId, FacilityA);
        Assert.Equal("SMS_FAILED", stillFailing);

        setup.Notifications.FailInvites = false;
        var (_, resendError) = await setup.Service.ResendInvitationAsync(added.StaffId, FacilityA);

        Assert.Null(resendError);
        var sent = Assert.Single(setup.Notifications.Invites);
        var stored = await setup.StaffStore.GetAsync(added.StaffId);
        Assert.True(StaffOnboarding.VerifySecret(sent.Code, stored!.InviteCodeHash));
    }

    private static Setup CreateSetup()
    {
        var clock = new TestTimeProvider(Now);
        var staffStore = new InMemoryStaffUserStore();
        var refreshTokens = new InMemoryStaffRefreshTokenService(clock);
        var facilities = new InMemoryFacilityDirectory(
            new FacilitySummary(FacilityA, "Facility A", "Hospital", "Verified"),
            new FacilitySummary(FacilityB, "Facility B", "Pharmacy", "Verified"));
        var notifications = new CapturingNotificationSender();
        var passwords = new PasswordHasher();
        var service = new StaffService(
            staffStore,
            refreshTokens,
            facilities,
            notifications,
            passwords,
            clock);
        return new Setup(service, staffStore, refreshTokens, notifications, passwords);
    }

    private sealed record Setup(
        StaffService Service,
        InMemoryStaffUserStore StaffStore,
        InMemoryStaffRefreshTokenService RefreshTokens,
        CapturingNotificationSender Notifications,
        PasswordHasher Passwords);

    private sealed class TestTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class CapturingNotificationSender : INotificationSender
    {
        public List<(string PhoneNumber, string Code, DateTimeOffset ExpiresAt)> Invites { get; } = [];

        public Task SendOtpAsync(string phoneNumber, string code, string purpose, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public bool FailInvites { get; set; }

        public Task SendStaffInviteAsync(
            string phoneNumber,
            string inviteCode,
            DateTimeOffset expiresAt,
            CancellationToken cancellationToken = default)
        {
            if (FailInvites) return Task.FromException(new HttpRequestException("rejected"));
            Invites.Add((phoneNumber, inviteCode, expiresAt));
            return Task.CompletedTask;
        }

        public Task SendConsentReceiptAsync(
            Guid patientId,
            Guid facilityId,
            string purpose,
            DateTimeOffset expiresAt,
            bool revoked,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task SendEmergencyAccessNoticeAsync(
            Guid patientId,
            Guid facilityId,
            string reason,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
