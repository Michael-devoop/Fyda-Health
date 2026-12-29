using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FydaHealth.Api.Modules.Facilities.Services;
using FydaHealth.Api.Tests;
using FaydHealth.Api.Configuration;
using FaydHealth.Api.Modules.IdentityConsent.Controllers;
using FaydHealth.Api.Modules.IdentityConsent.DTOs;
using FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Auditing;
using FaydHealth.Api.Shared.Authorization;
using FaydHealth.Api.Shared.Authorization.Consent;
using FaydHealth.Api.Shared.Notifications;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace FaydHealth.Api.Tests;

public sealed class ConsentRequestsControllerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid FacilityId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private const string PatientFaydaId = "3078213602903794";

    [Fact]
    public async Task CompleteReturnsApprovalPromptWithoutCreatingGrant()
    {
        var setup = CreateController();
        var created = await CreateRequestAsync(setup.Controller);
        var result = await setup.Controller.Complete(
            created.RequestId,
            new CompleteConsentRequestDTO { Code = $"dev:{created.Nonce}", State = created.State },
            CancellationToken.None);

        var prompt = Assert.IsType<ConsentApprovalPromptDTO>(Assert.IsType<OkObjectResult>(result.Result).Value);

        Assert.Equal("Almaz Bekele", prompt.PatientName);
        Assert.Equal(FacilityId, prompt.FacilityId);
        Assert.Equal("Fyda Health Central", prompt.FacilityName);
        Assert.Equal("Hospital", prompt.FacilityType);
        Assert.Equal(ConsentScope.Prescriptions, prompt.Scope);
        Assert.Equal(Now.AddMinutes(5), prompt.ExpiresAt);
        Assert.Empty(setup.Grants.Grants);
    }

    [Fact]
    public async Task CreateUsesDevelopmentFakeFaydaLoginPageAndRejectsDirectFaydaId()
    {
        var setup = CreateController();
        var created = await setup.Controller.Create(
            new CreateConsentRequestDTO { Scope = ConsentScope.Prescriptions, Purpose = "Prescription review" },
            CancellationToken.None);
        var response = Assert.IsType<CreateConsentRequestResponseDTO>(
            Assert.IsType<OkObjectResult>(created.Result).Value);

        Assert.Equal("/dev/fayda/login", response.FaydaLoginUrl!.AbsolutePath);
        Assert.Equal("localhost", response.FaydaLoginUrl.Host);

        var direct = await setup.Controller.Create(
            new CreateConsentRequestDTO
            {
                Scope = ConsentScope.Prescriptions,
                Purpose = "Prescription review",
                FaydaId = PatientFaydaId
            },
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(direct.Result);
        Assert.Single(setup.Requests.Requests);
    }

    [Fact]
    public async Task CompleteAcceptsConfiguredSimpleDevCode()
    {
        var options = new ConsentOptions();
        var setup = CreateController(options);
        var created = await CreateRequestAsync(setup.Controller);

        var result = await setup.Controller.Complete(
            created.RequestId,
            new CompleteConsentRequestDTO
            {
                Code = options.DevFaydaCode,
                State = created.State
            },
            CancellationToken.None);

        Assert.IsType<ConsentApprovalPromptDTO>(Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task PatientApprovalCreatesFifteenMinuteGrantAndCannotBeReplayed()
    {
        var setup = CreateController();
        var created = await CreateRequestAsync(setup.Controller);
        var completion = await setup.Controller.Complete(
            created.RequestId,
            new CompleteConsentRequestDTO { Code = $"dev:{created.Nonce}", State = created.State },
            CancellationToken.None);
        var prompt = Assert.IsType<ConsentApprovalPromptDTO>(Assert.IsType<OkObjectResult>(completion.Result).Value);
        var approvalRequest = new ApproveConsentRequestDTO { ApprovalToken = prompt.ApprovalToken, Approved = true };

        var approved = await setup.Controller.Approve(created.RequestId, approvalRequest, CancellationToken.None);
        var response = Assert.IsType<ConsentApprovalResponseDTO>(Assert.IsType<OkObjectResult>(approved.Result).Value);
        var replay = await setup.Controller.Approve(created.RequestId, approvalRequest, CancellationToken.None);

        Assert.Equal("Approved", response.Status);
        Assert.Equal(Now.AddMinutes(15), response.ExpiresAt);
        Assert.Single(setup.Grants.Grants);
        Assert.IsType<UnauthorizedResult>(replay.Result);
    }

    [Fact]
    public async Task CompleteRejectsMismatchedStateAndInvalidFaydaCode()
    {
        var setup = CreateController();
        var created = await CreateRequestAsync(setup.Controller);

        var mismatchedState = await setup.Controller.Complete(
            created.RequestId,
            new CompleteConsentRequestDTO { Code = $"dev:{created.Nonce}", State = "wrong-state" },
            CancellationToken.None);
        var invalidCode = await setup.Controller.Complete(
            created.RequestId,
            new CompleteConsentRequestDTO { Code = "invalid-code", State = created.State },
            CancellationToken.None);
        var replay = await setup.Controller.Complete(
            created.RequestId,
            new CompleteConsentRequestDTO { Code = $"dev:{created.Nonce}", State = created.State },
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(mismatchedState.Result);
        Assert.IsType<UnauthorizedResult>(invalidCode.Result);
        Assert.IsType<BadRequestObjectResult>(replay.Result);
        Assert.Empty(setup.Grants.Grants);
    }

    [Fact]
    public async Task FaydaRequestRequiresStaffBearer()
    {
        var setup = CreateController();
        setup.Controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };

        var result = await setup.Controller.Create(
            new CreateConsentRequestDTO { Scope = ConsentScope.Prescriptions, Purpose = "Prescription review" },
            CancellationToken.None);

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task CreateRequiresActiveMembershipAtFacility()
    {
        var setup = CreateController();
        var staff = await setup.StaffStore.GetAsync(setup.StaffId);
        Assert.NotNull(staff);
        var membership = Assert.Single(staff!.Memberships);
        membership.Status = StaffMembershipStatuses.Suspended;
        await setup.StaffStore.UpdateAsync(staff);

        var result = await setup.Controller.Create(
            new CreateConsentRequestDTO { Scope = ConsentScope.Prescriptions, Purpose = "Prescription review" },
            CancellationToken.None);

        Assert.IsType<ForbidResult>(result.Result);
        Assert.Empty(setup.Requests.Requests);
    }

    [Fact]
    public async Task RevocationStopsConsentCheckerImmediately()
    {
        var timeProvider = new MutableTimeProvider(Now);
        var store = new InMemoryConsentGrantStore();
        var checker = new ConsentGrantChecker(store, timeProvider);
        var patientId = Guid.NewGuid();
        var grant = new ConsentGrant
        {
            PatientId = patientId,
            FacilityId = FacilityId,
            Scope = ConsentScope.Prescriptions,
            Purpose = "Prescription review",
            FaydaSubject = PatientFaydaId,
            IdentityVerifiedAt = Now,
            ExpiresAt = Now.AddMinutes(15),
            Status = ConsentStatus.Active
        };
        await store.AddAsync(grant);

        Assert.True(await checker.HasActiveConsentAsync(patientId, FacilityId, "prescription review"));

        Assert.True(await store.RevokeAsync(grant.Id, patientId, Now));

        Assert.False(await checker.HasActiveConsentAsync(patientId, FacilityId, "prescription review"));
    }

    [Fact]
    public void StaffTokenCarriesRoleAndFacilityClaims()
    {
        var options = Options.Create(new JwtOptions
        {
            Issuer = "FydaHealth.Api",
            Audience = "FydaHealth.Client",
            SigningKey = "unit-test-signing-key-that-is-at-least-32-bytes-long"
        });
        var tokenService = new TokenService(options, new MutableTimeProvider(Now));
        var staffId = Guid.NewGuid();
        var membership = new StaffFacilityMembership
        {
            StaffUserId = staffId,
            FacilityId = FacilityId,
            Roles = [AuthorizationRoles.Doctor],
            Status = StaffMembershipStatuses.Active
        };
        var staff = new StaffUser
        {
            Id = staffId,
            FullName = "Dr. Selam Tesfaye",
            PhoneNumber = "0911000001",
            PasswordHash = "unused",
            IsActive = true,
            Memberships = [membership]
        };
        var token = tokenService.CreateStaffToken(staff, membership, "Test Facility", "Hospital");

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var principal = handler.ValidateToken(
            token.AccessToken,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = options.Value.Issuer,
                ValidateAudience = true,
                ValidAudience = options.Value.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(options.Value.SigningKey)),
                ValidateLifetime = false,
                NameClaimType = "sub",
                RoleClaimType = "role"
            },
            out _);

        Assert.Equal(staffId.ToString(), principal.FindFirstValue("sub"));
        Assert.Equal(AuthorizationRoles.Doctor, principal.FindFirstValue("role"));
        Assert.Equal(membership.Id.ToString(), principal.FindFirstValue("membership_id"));
        Assert.Equal(FacilityId.ToString(), principal.FindFirstValue("facility_id"));
        Assert.Equal("Test Facility", principal.FindFirstValue("facility_name"));
        Assert.Equal("Hospital", principal.FindFirstValue("facility_type"));
    }

    private static async Task<(Guid RequestId, string State, string Nonce)> CreateRequestAsync(ConsentRequestsController controller)
    {
        var result = await controller.Create(
            new CreateConsentRequestDTO { Scope = ConsentScope.Prescriptions, Purpose = "Prescription review" },
            CancellationToken.None);
        var response = Assert.IsType<CreateConsentRequestResponseDTO>(Assert.IsType<OkObjectResult>(result.Result).Value);
        var query = QueryHelpers.ParseQuery(response.FaydaLoginUrl!.Query);
        return (response.RequestId, query["state"].ToString(), query["nonce"].ToString());
    }

    private static (ConsentRequestsController Controller, TestConsentGrantStore Grants, InMemoryConsentRequestStore Requests, InMemoryStaffUserStore StaffStore, Guid StaffId) CreateController(
        ConsentOptions? options = null)
    {
        var consentOptions = options ?? new ConsentOptions();
        var requestStore = new InMemoryConsentRequestStore();
        var grantStore = new TestConsentGrantStore();
        var staffStore = new InMemoryStaffUserStore();
        var staffId = Guid.NewGuid();
        var staff = new StaffUser
        {
            Id = staffId,
            FullName = "Dr. Test Staff",
            PhoneNumber = "0911000099",
            PasswordHash = "test-hash",
            IsActive = true
        };
        staff.Memberships.Add(new StaffFacilityMembership
        {
            StaffUserId = staffId,
            FacilityId = FacilityId,
            Roles = [AuthorizationRoles.Doctor],
            Status = StaffMembershipStatuses.Active
        });
        staffStore.AddAsync(staff).GetAwaiter().GetResult();

        var timeProvider = new MutableTimeProvider(Now);
        var controller = new ConsentRequestsController(
            requestStore,
            grantStore,
            staffStore,
            new FakeFaydaClient(Options.Create(consentOptions)),
            new TestPatientIdentityResolver(),
            new InMemoryFacilityDirectory(new FacilitySummary(
                FacilityId,
                "Fyda Health Central",
                "Hospital",
                "Verified")),
            new TestTokenService(timeProvider),
            new InMemoryAuditLogger(NullLogger<InMemoryAuditLogger>.Instance),
            Options.Create(consentOptions),
            timeProvider,
            new TestHostEnvironment(),
            NullLogger<ConsentRequestsController>.Instance);
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim("sub", staffId.ToString()),
                new Claim("role", AuthorizationRoles.Doctor),
                new Claim("facility_id", FacilityId.ToString())
            ], "Test"))
        };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        return (controller, grantStore, requestStore, staffStore, staffId);
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "FydaHealth.Api.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class TestConsentGrantStore : IConsentGrantStore
    {
        public List<ConsentGrant> Grants { get; } = [];

        public Task<bool> AddAsync(ConsentGrant grant, CancellationToken cancellationToken = default)
        {
            Grants.Add(grant);
            return Task.FromResult(true);
        }

        public Task<ConsentGrant?> GetAsync(Guid grantId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Grants.FirstOrDefault(grant => grant.Id == grantId));

        public Task<ConsentGrant?> FindActiveAsync(Guid patientId, Guid facilityId, string purpose, DateTimeOffset now, CancellationToken cancellationToken = default) =>
            Task.FromResult(Grants.FirstOrDefault(grant =>
                grant.PatientId == patientId &&
                grant.FacilityId == facilityId &&
                grant.Status == ConsentStatus.Active &&
                grant.ExpiresAt > now &&
                string.Equals(grant.Purpose, purpose, StringComparison.OrdinalIgnoreCase)));

        public Task<IReadOnlyList<ConsentGrant>> ListActiveForPatientAsync(Guid patientId, DateTimeOffset now, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ConsentGrant>>(Grants
                .Where(grant => grant.PatientId == patientId && grant.Status == ConsentStatus.Active && grant.ExpiresAt > now)
                .ToArray());

        public Task<IReadOnlyList<ConsentGrant>> ListByPatientAsync(Guid patientId, DateTimeOffset now, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ConsentGrant>>(Grants
                .Where(grant => grant.PatientId == patientId)
                .OrderByDescending(grant => grant.CreatedAt)
                .ToArray());

        public Task<bool> RevokeAsync(Guid grantId, Guid patientId, DateTimeOffset now, CancellationToken cancellationToken = default)
        {
            var grant = Grants.FirstOrDefault(candidate => candidate.Id == grantId && candidate.PatientId == patientId);
            if (grant is null || grant.Status != ConsentStatus.Active)
            {
                return Task.FromResult(false);
            }

            grant.Status = ConsentStatus.Revoked;
            grant.RevokedAt = now;
            return Task.FromResult(true);
        }
    }

    private sealed class TestPatientIdentityResolver : IPatientIdentityResolver
    {
        public Task<Guid> ResolvePatientIdAsync(FaydaIdentity identity, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        }
    }

    private sealed class TestTokenService(TimeProvider timeProvider) : ITokenService
    {
        public IssuedToken CreateStaffToken(StaffUser user, StaffFacilityMembership membership, string facilityName, string facilityType) =>
            CreateStaffToken(user, membership, timeProvider.GetUtcNow(), facilityName, facilityType);

        public IssuedToken CreateStaffToken(StaffUser user, StaffFacilityMembership membership, DateTimeOffset issuedAt, string facilityName, string facilityType) =>
            new($"access-{user.Id}-{membership.Id}-{issuedAt:O}", issuedAt.AddMinutes(15));

        public IssuedToken CreatePatientToken(Guid patientId, string fullName) =>
            new("test-patient-token", timeProvider.GetUtcNow().AddMinutes(15));
    }

    private sealed class NullNotificationSender : INotificationSender
    {
        public Task SendOtpAsync(string phoneNumber, string code, string purpose, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendStaffInviteAsync(string phoneNumber, string inviteCode, DateTimeOffset expiresAt, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendConsentReceiptAsync(Guid patientId, Guid facilityId, string purpose, DateTimeOffset expiresAt, bool revoked, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendEmergencyAccessNoticeAsync(Guid patientId, Guid facilityId, string reason, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class MutableTimeProvider(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan duration) => _now = _now.Add(duration);
    }
}
