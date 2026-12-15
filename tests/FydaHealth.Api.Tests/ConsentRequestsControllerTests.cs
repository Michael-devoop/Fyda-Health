using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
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

        Assert.Equal("Development Patient", prompt.PatientName);
        Assert.Equal(ConsentScope.Prescriptions, prompt.Scope);
        Assert.Equal(Now.AddMinutes(5), prompt.ExpiresAt);
        Assert.Empty(setup.Grants.Grants);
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
    public async Task OtpRequestVerifiesOnceAndCreatesLimitedGrant()
    {
        var setup = CreateController();
        var create = await setup.Controller.Create(
            new CreateConsentRequestDTO
            {
                Scope = ConsentScope.Prescriptions,
                Purpose = "Prescription review",
                FaydaId = PatientFaydaId
            },
            CancellationToken.None);
        var created = Assert.IsType<CreateConsentRequestResponseDTO>(Assert.IsType<OkObjectResult>(create.Result).Value);
        Assert.Null(created.FaydaLoginUrl);

        var wrong = await setup.Controller.VerifyOtp(
            created.RequestId,
            new VerifyConsentOtpDTO { Code = "000000" },
            CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(wrong.Result);

        // A failed attempt consumes the request, so a fresh request is required.
        var createAgain = await setup.Controller.Create(
            new CreateConsentRequestDTO
            {
                Scope = ConsentScope.Prescriptions,
                Purpose = "Prescription review",
                FaydaId = PatientFaydaId
            },
            CancellationToken.None);
        var createdAgain = Assert.IsType<CreateConsentRequestResponseDTO>(Assert.IsType<OkObjectResult>(createAgain.Result).Value);

        var verified = await setup.Controller.VerifyOtp(
            createdAgain.RequestId,
            new VerifyConsentOtpDTO { Code = "111111" },
            CancellationToken.None);
        var grant = Assert.IsType<ConsentGrantResponseDTO>(Assert.IsType<OkObjectResult>(verified.Result).Value);

        Assert.Equal(Now.AddMinutes(15), grant.ExpiresAt);
        Assert.False(grant.IsStanding);
        Assert.Contains(setup.Grants.Grants, candidate => candidate.Id == grant.Id);

        var replay = await setup.Controller.VerifyOtp(
            createdAgain.RequestId,
            new VerifyConsentOtpDTO { Code = "111111" },
            CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(replay.Result);
    }

    [Fact]
    public async Task RevocationStopsConsentCheckerImmediately()
    {
        var timeProvider = new MutableTimeProvider(Now);
        var store = new InMemoryConsentGrantStore();
        var checker = new DevelopmentConsentChecker(store, timeProvider);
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
    public async Task FailedConsentVerificationDoesNotCreateGrant()
    {
        var setup = CreateController();
        var create = await setup.Controller.Create(
            new CreateConsentRequestDTO
            {
                Scope = ConsentScope.Encounter,
                Purpose = "Emergency triage",
                FaydaId = PatientFaydaId
            },
            CancellationToken.None);
        var created = Assert.IsType<CreateConsentRequestResponseDTO>(Assert.IsType<OkObjectResult>(create.Result).Value);

        var wrong = await setup.Controller.VerifyOtp(
            created.RequestId,
            new VerifyConsentOtpDTO { Code = "999999" },
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(wrong.Result);
        Assert.Empty(setup.Grants.Grants);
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
        var token = tokenService.CreateStaffToken(new StaffUser
        {
            Id = staffId,
            FullName = "Dr. Selam Tesfaye",
            PhoneNumber = "0911000001",
            PasswordHash = "unused",
            Role = AuthorizationRoles.Doctor,
            FacilityId = FacilityId
        });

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
        Assert.Equal(FacilityId.ToString(), principal.FindFirstValue("facility_id"));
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

    private static (ConsentRequestsController Controller, TestConsentGrantStore Grants) CreateController()
    {
        var requestStore = new InMemoryConsentRequestStore();
        var grantStore = new TestConsentGrantStore();
        var patientStore = new InMemoryPatientStore();
        patientStore.AddAsync(new Patient
        {
            FaydaId = PatientFaydaId,
            FullName = "Almaz Bekele",
            DateOfBirth = new DateOnly(1992, 3, 11),
            Sex = "Female",
            Phone = "0911223344",
            Region = "Addis Ababa"
        }).GetAwaiter().GetResult();

        var timeProvider = new MutableTimeProvider(Now);
        var otpService = new InMemoryOtpService(new NullNotificationSender(), timeProvider, () => "111111");
        var controller = new ConsentRequestsController(
            requestStore,
            grantStore,
            new FakeFaydaClient(),
            new TestPatientIdentityResolver(),
            otpService,
            patientStore,
            new TestTokenService(timeProvider),
            new InMemoryAuditLogger(NullLogger<InMemoryAuditLogger>.Instance),
            new NullNotificationSender(),
            Options.Create(new ConsentOptions()),
            timeProvider);
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim("sub", Guid.NewGuid().ToString()),
                new Claim("role", AuthorizationRoles.Doctor),
                new Claim("facility_id", FacilityId.ToString())
            ], "Test"))
        };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        return (controller, grantStore);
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
        public IssuedToken CreateStaffToken(StaffUser user) =>
            new("test-staff-token", timeProvider.GetUtcNow().AddMinutes(15));

        public IssuedToken CreatePatientToken(Guid patientId, string fullName) =>
            new("test-patient-token", timeProvider.GetUtcNow().AddMinutes(15));
    }

    private sealed class NullNotificationSender : INotificationSender
    {
        public Task SendOtpAsync(string phoneNumber, string code, string purpose, CancellationToken cancellationToken = default) => Task.CompletedTask;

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
