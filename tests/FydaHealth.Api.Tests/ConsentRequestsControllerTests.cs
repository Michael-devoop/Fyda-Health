using System.Security.Claims;
using FaydHealth.Api.Modules.IdentityConsent.Controllers;
using FaydHealth.Api.Modules.IdentityConsent.DTOs;
using FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Authorization.Consent;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Xunit;

namespace FaydHealth.Api.Tests;

public sealed class ConsentRequestsControllerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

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

    private static async Task<(Guid RequestId, string State, string Nonce)> CreateRequestAsync(ConsentRequestsController controller)
    {
        var result = await controller.Create(
            new CreateConsentRequestDTO { Scope = ConsentScope.Prescriptions, Purpose = "Prescription review" },
            CancellationToken.None);
        var response = Assert.IsType<CreateConsentRequestResponseDTO>(Assert.IsType<OkObjectResult>(result.Result).Value);
        var query = QueryHelpers.ParseQuery(response.FaydaLoginUrl.Query);
        return (response.RequestId, query["state"].ToString(), query["nonce"].ToString());
    }

    private static (ConsentRequestsController Controller, TestConsentGrantStore Grants) CreateController()
    {
        var requestStore = new InMemoryConsentRequestStore();
        var grantStore = new TestConsentGrantStore();
        var controller = new ConsentRequestsController(
            requestStore,
            grantStore,
            new FakeFaydaClient(),
            new TestPatientIdentityResolver(),
            new FrozenTimeProvider(Now));
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim("sub", Guid.NewGuid().ToString()),
                new Claim("role", "Staff"),
                new Claim("facility_id", Guid.NewGuid().ToString())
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
    }

    private sealed class TestPatientIdentityResolver : IPatientIdentityResolver
    {
        public Task<Guid> ResolvePatientIdAsync(FaydaIdentity identity, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        }
    }

    private sealed class FrozenTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
