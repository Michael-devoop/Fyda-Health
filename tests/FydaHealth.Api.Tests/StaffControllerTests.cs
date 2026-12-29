using System.Security.Claims;
using FydaHealth.Api.Modules.Facilities.Services;
using FydaHealth.Api.Modules.Staff.Controllers;
using FydaHealth.Api.Modules.Staff.DTOs;
using FydaHealth.Api.Modules.Staff.Services;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Authorization;
using FaydHealth.Api.Shared.Notifications;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace FydaHealth.Api.Tests;

public sealed class StaffControllerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid FacilityA = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid FacilityB = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task FacilityAdminCannotListOrAddStaffAtAnotherFacility()
    {
        var setup = CreateSetup();
        var controller = CreateController(setup.Service, AuthorizationRoles.FacilityAdmin, FacilityA);

        var addOther = await controller.AddStaff(FacilityB, NewStaffRequest("Other Facility"), CancellationToken.None);
        Assert.IsType<ForbidResult>(addOther.Result);

        var listOther = await controller.GetStaff(FacilityB, null, CancellationToken.None);
        Assert.IsType<ForbidResult>(listOther.Result);

        var addOwn = await controller.AddStaff(FacilityA, NewStaffRequest("Own Facility"), CancellationToken.None);
        var created = Assert.IsType<ObjectResult>(addOwn.Result);
        Assert.Equal(201, created.StatusCode);
        Assert.IsType<StaffDto>(created.Value);
    }

    [Fact]
    public async Task FacilityAdminCannotAccessOrModifyStaffMembershipAtAnotherFacility()
    {
        var setup = CreateSetup();
        var (otherStaff, error) = await setup.Service.AddStaffAsync(
            FacilityB,
            NewStaffRequest("Other Facility Staff"));
        Assert.Null(error);

        var facilityAdmin = CreateController(setup.Service, AuthorizationRoles.FacilityAdmin, FacilityA);
        var read = await facilityAdmin.GetStaffById(otherStaff!.StaffId, null, CancellationToken.None);
        Assert.IsType<ForbidResult>(read.Result);

        var update = await facilityAdmin.UpdateStaff(
            otherStaff.StaffId,
            new UpdateStaffRequest
            {
                FullName = "Hijacked",
                ContactPhone = "0911223344"
            },
            null,
            CancellationToken.None);
        Assert.IsType<ForbidResult>(update.Result);

        var roles = await facilityAdmin.UpdateStaffRoles(
            otherStaff.StaffId,
            new UpdateStaffRolesRequest { Role = AuthorizationRoles.Nurse },
            null,
            CancellationToken.None);
        Assert.IsType<ForbidResult>(roles.Result);

        var explicitOtherFacility = await facilityAdmin.GetStaffById(
            otherStaff.StaffId,
            FacilityB,
            CancellationToken.None);
        Assert.IsType<ForbidResult>(explicitOtherFacility.Result);

        var temporary = await facilityAdmin.IssueTemporaryPassword(
            otherStaff.StaffId,
            null,
            CancellationToken.None);
        Assert.IsType<ForbidResult>(temporary.Result);

        var admin = CreateController(setup.Service, AuthorizationRoles.Admin, FacilityA);
        var adminRead = await admin.GetStaffById(otherStaff.StaffId, FacilityB, CancellationToken.None);
        var ok = Assert.IsType<OkObjectResult>(adminRead.Result);
        Assert.Equal(FacilityB, Assert.IsType<StaffDto>(ok.Value).FacilityId);
    }

    [Fact]
    public async Task FacilityAdminCannotGrantAdminRoleAndCanUseTemporaryFallbackOnOwnFacility()
    {
        var setup = CreateSetup();
        var controller = CreateController(setup.Service, AuthorizationRoles.FacilityAdmin, FacilityA);

        var adminRoleRequest = NewStaffRequest("Would Be Admin");
        adminRoleRequest.Role = AuthorizationRoles.Admin;
        var forbidden = await controller.AddStaff(FacilityA, adminRoleRequest, CancellationToken.None);
        Assert.IsType<ForbidResult>(forbidden.Result);

        var (staff, error) = await setup.Service.AddStaffAsync(FacilityA, NewStaffRequest("Verified Nurse"));
        Assert.Null(error);
        var (_, verifyError) = await setup.Service.VerifyStaffAsync(
            staff!.StaffId,
            new VerifyStaffRequest { IsApproved = true, FacilityId = FacilityA },
            Guid.NewGuid());
        Assert.Null(verifyError);

        var elevate = await controller.UpdateStaffRoles(
            staff.StaffId,
            new UpdateStaffRolesRequest { Role = AuthorizationRoles.Admin },
            null,
            CancellationToken.None);
        Assert.IsType<ForbidResult>(elevate.Result);

        var temporary = await controller.IssueTemporaryPassword(staff.StaffId, null, CancellationToken.None);
        var ok = Assert.IsType<OkObjectResult>(temporary.Result);
        var response = Assert.IsType<FaydHealth.Api.Modules.IdentityConsent.DTOs.TemporaryPasswordResponseDTO>(ok.Value);
        Assert.Equal(Now.Add(StaffOnboarding.TemporaryPasswordLifetime), response.ExpiresAt);
    }

    private static CreateStaffRequest NewStaffRequest(string fullName) => new()
    {
        FullName = fullName,
        LicenseNumber = $"LIC-{Guid.NewGuid():N}"[..20],
        Role = AuthorizationRoles.Doctor,
        ContactPhone = "0911223344",
        ContactEmail = "staff@example.test"
    };

    private static StaffController CreateController(IStaffService service, string role, Guid facilityId)
    {
        var claims = new List<Claim>
        {
            new("sub", Guid.NewGuid().ToString()),
            new("role", role),
            new("facility_id", facilityId.ToString())
        };
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test", "sub", "role"))
        };
        return new StaffController(service)
        {
            ControllerContext = new ControllerContext { HttpContext = http }
        };
    }

    private static Setup CreateSetup()
    {
        var clock = new TestTimeProvider(Now);
        var staffStore = new InMemoryStaffUserStore();
        var refreshTokens = new InMemoryStaffRefreshTokenService(clock);
        var facilities = new InMemoryFacilityDirectory(
            new FacilitySummary(FacilityA, "Facility A", "Hospital", "Verified"),
            new FacilitySummary(FacilityB, "Facility B", "Hospital", "Verified"));
        var service = new StaffService(
            staffStore,
            refreshTokens,
            facilities,
            new NoopNotificationSender(),
            new PasswordHasher(),
            clock);
        return new Setup(service);
    }

    private sealed record Setup(StaffService Service);

    private sealed class TestTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class NoopNotificationSender : INotificationSender
    {
        public Task SendOtpAsync(string phoneNumber, string code, string purpose, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task SendStaffInviteAsync(string phoneNumber, string inviteCode, DateTimeOffset expiresAt, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task SendConsentReceiptAsync(Guid patientId, Guid facilityId, string purpose, DateTimeOffset expiresAt, bool revoked, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task SendEmergencyAccessNoticeAsync(Guid patientId, Guid facilityId, string reason, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
