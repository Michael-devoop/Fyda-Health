using System.Security.Claims;
using FaydHealth.Api.Configuration;
using FaydHealth.Api.Modules.IdentityConsent.Controllers;
using FaydHealth.Api.Modules.IdentityConsent.DTOs;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Auditing;
using FaydHealth.Api.Shared.Authorization.Consent;
using FaydHealth.Api.Shared.Notifications;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace FaydHealth.Api.Tests;

public sealed class ConsentsControllerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid FacilityId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task ListReturnsActiveRevokedAndEffectivelyExpiredGrants()
    {
        var patientId = Guid.NewGuid();
        var grantStore = new InMemoryConsentGrantStore();
        var active = CreateGrant(patientId, Now.AddMinutes(15), ConsentStatus.Active, Now.AddHours(-1));
        var expired = CreateGrant(patientId, Now.AddMinutes(-1), ConsentStatus.Active, Now.AddHours(-2));
        var revoked = CreateGrant(patientId, Now.AddMinutes(15), ConsentStatus.Revoked, Now.AddHours(-3));

        await grantStore.AddAsync(active);
        await grantStore.AddAsync(expired);
        await grantStore.AddAsync(revoked);

        var controller = CreateController(grantStore, patientId);
        var result = await controller.List(CancellationToken.None);
        var grants = Assert.IsType<ConsentGrantResponseDTO[]>(
            Assert.IsType<OkObjectResult>(result.Result).Value);

        Assert.Equal(3, grants.Length);
        Assert.Equal(active.Id, grants[0].Id);
        Assert.Equal(ConsentStatus.Active, grants[0].Status);
        Assert.Equal(expired.Id, grants[1].Id);
        Assert.Equal(ConsentStatus.Expired, grants[1].Status);
        Assert.Equal(revoked.Id, grants[2].Id);
        Assert.Equal(ConsentStatus.Revoked, grants[2].Status);
    }

    private static ConsentGrant CreateGrant(
        Guid patientId,
        DateTimeOffset expiresAt,
        ConsentStatus status,
        DateTimeOffset createdAt) => new()
    {
        PatientId = patientId,
        FacilityId = FacilityId,
        Scope = ConsentScope.Prescriptions,
        Purpose = "Prescription review",
        FaydaSubject = "3078213602903794",
        IdentityVerifiedAt = Now,
        ExpiresAt = expiresAt,
        Status = status,
        CreatedAt = createdAt
    };

    private static ConsentsController CreateController(IConsentGrantStore grantStore, Guid patientId)
    {
        var controller = new ConsentsController(
            grantStore,
            new InMemoryPatientStore(),
            new InMemoryAuditLogger(NullLogger<InMemoryAuditLogger>.Instance),
            new LoggingNotificationSender(NullLogger<LoggingNotificationSender>.Instance),
            Options.Create(new ConsentOptions()),
            new FixedTimeProvider(Now));
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim("sub", patientId.ToString()),
                new Claim("role", FaydHealth.Api.Shared.Authorization.AuthorizationRoles.Patient)
            ], "Test"))
        };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        return controller;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
