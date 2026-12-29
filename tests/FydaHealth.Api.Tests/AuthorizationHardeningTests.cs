using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using FydaHealth.Api.Common;
using FaydHealth.Api.Configuration;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace FydaHealth.Api.Tests;

public sealed class AuthorizationHardeningTests
{
    private const string TestIssuer = "FydaHealth.Api.Tests";
    private const string TestAudience = "FydaHealth.Tests.Client";
    private const string TestSigningKey = "fydahealth-tests-only-jwt-signing-key-2026-32-bytes-minimum";

    private static readonly Guid FacilityId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static IEnumerable<object?[]> ProtectedEndpoints()
    {
        yield return ["GET", "/api/v1/admin/policies", null];
        yield return ["GET", "/api/v1/staff/22222222-2222-2222-2222-222222222222", null];
        yield return ["GET", "/api/v1/facilities", null];
        yield return ["GET", "/api/v1/doctors", null];
        yield return ["POST", "/api/v1/patients/lookup", "{\"faydaId\":\"3078213602903794\"}"];
        yield return ["POST", "/api/v1/intake/visits", "{}"];
        yield return ["GET", "/api/v1/visits/33333333-3333-3333-3333-333333333333", null];
        yield return ["GET", "/fhir/R4/Patient/33333333-3333-3333-3333-333333333333", null];
        yield return ["GET", "/api/v1/lab-orders", null];
        yield return ["GET", "/api/v1/portal/profile", null];
        yield return ["GET", "/api/v1/consents", null];
        yield return ["GET", "/api/audit-logs", null];
        yield return ["POST", "/api/encounters", "{}"];
        yield return ["GET", "/api/records/search", null];
        yield return ["GET", "/api/v1/drugs", null];
        yield return ["GET", "/api/v1/prescriptions/44444444-4444-4444-4444-444444444444", null];
    }

    [Fact]
    public void EveryController_RequiresAuthorization_ExceptExplicitPublicAllowlist()
    {
        var controllerTypes = typeof(Program).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(ControllerBase).IsAssignableFrom(type))
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .ToList();

        Assert.NotEmpty(controllerTypes);

        var anonymousActions = new List<string>();

        foreach (var controller in controllerTypes)
        {
            var controllerAuthorized = controller.GetCustomAttributes(true).OfType<IAuthorizeData>().Any();
            Assert.True(controllerAuthorized, $"{controller.Name} must have [Authorize] on the controller.");

            var actions = controller
                .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Where(method => method.GetCustomAttributes(true).OfType<IRouteTemplateProvider>().Any());

            foreach (var action in actions)
            {
                var allowAnonymous = action.GetCustomAttributes<AllowAnonymousAttribute>(true).Any();
                if (allowAnonymous)
                {
                    anonymousActions.Add($"{controller.Name}.{action.Name}");
                    continue;
                }

                var actionAuthorized = action.GetCustomAttributes(true).OfType<IAuthorizeData>().Any();
                Assert.True(controllerAuthorized || actionAuthorized,
                    $"{controller.Name}.{action.Name} must be authorized or explicitly [AllowAnonymous].");
            }
        }

        var expectedAnonymous = new[]
        {
            "ConsentRequestsController.Approve",
            "ConsentRequestsController.Complete",
            "DevelopmentFaydaController.Login",
            "FacilitiesController.Register",
            "PatientAuthController.Login",
            "PatientAuthController.VerifyLogin",
            "StaffAuthController.AcceptInvite",
            "StaffAuthController.ChangeTemporaryPassword",
            "StaffAuthController.CompletePasswordReset",
            "StaffAuthController.Login",
            "StaffAuthController.Logout",
            "StaffAuthController.Refresh",
            "StaffAuthController.RequestPasswordReset",
            "StaffAuthController.VerifyMfa"
        }.OrderBy(value => value, StringComparer.Ordinal).ToArray();

        Assert.Equal(expectedAnonymous, anonymousActions.OrderBy(value => value, StringComparer.Ordinal).ToArray());
    }

    [Theory]
    [MemberData(nameof(ProtectedEndpoints))]
    public async Task AnonymousRequest_ProtectedEndpoint_Returns401(string method, string path, string? body)
    {
        await using var host = await TestApiHost.StartAsync();

        using var response = await host.SendAsync(method, path, body);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task WrongRole_Returns403_ForProtectedEndpoints()
    {
        await using var host = await TestApiHost.StartAsync();
        var doctorToken = CreateStaffToken(AuthorizationRoles.Doctor);
        var patientToken = CreatePatientToken();

        using var doctorOnAdmin = await host.SendAsync(
            "GET", "/api/v1/admin/policies", null, doctorToken);
        Assert.Equal(HttpStatusCode.Forbidden, doctorOnAdmin.StatusCode);

        using var patientOnStaff = await host.SendAsync(
            "GET", "/api/v1/doctors", null, patientToken);
        Assert.Equal(HttpStatusCode.Forbidden, patientOnStaff.StatusCode);

        using var doctorOnPortal = await host.SendAsync(
            "GET", "/api/v1/portal/profile", null, doctorToken);
        Assert.Equal(HttpStatusCode.Forbidden, doctorOnPortal.StatusCode);

        using var doctorOnStaffAdmin = await host.SendAsync(
            "GET", "/api/v1/staff/22222222-2222-2222-2222-222222222222", null, doctorToken);
        Assert.Equal(HttpStatusCode.Forbidden, doctorOnStaffAdmin.StatusCode);

        using var labTechOnEncounterCreate = await host.SendAsync(
            "POST", "/api/encounters", "{}", CreateStaffToken(AuthorizationRoles.LabTechnician));
        Assert.Equal(HttpStatusCode.Forbidden, labTechOnEncounterCreate.StatusCode);

        using var receptionistOnRecordSearch = await host.SendAsync(
            "GET", "/api/records/search", null, CreateStaffToken(AuthorizationRoles.Receptionist));
        Assert.Equal(HttpStatusCode.Forbidden, receptionistOnRecordSearch.StatusCode);
    }

    [Fact]
    public async Task SpoofedHeadersAndBodyActor_DoNotAuthenticateOrElevateRole()
    {
        await using var host = await TestApiHost.StartAsync();

        using var anonymous = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/policies");
        AddSpoofedHeaders(anonymous);
        using var anonymousResponse = await host.Client.SendAsync(anonymous);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);

        using var spoofedBody = new HttpRequestMessage(HttpMethod.Post, "/api/v1/intake/visits")
        {
            Content = new StringContent(
                "{\"nurseId\":\"22222222-2222-2222-2222-222222222222\",\"doctorId\":\"33333333-3333-3333-3333-333333333333\"}",
                Encoding.UTF8,
                "application/json")
        };
        AddSpoofedHeaders(spoofedBody);
        using var spoofedBodyResponse = await host.Client.SendAsync(spoofedBody);
        Assert.Equal(HttpStatusCode.Unauthorized, spoofedBodyResponse.StatusCode);

        var doctorToken = CreateStaffToken(AuthorizationRoles.Doctor);
        using var doctorWithSpoofedHeaders = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/policies");
        AddSpoofedHeaders(doctorWithSpoofedHeaders);
        doctorWithSpoofedHeaders.Headers.Authorization = new AuthenticationHeaderValue("Bearer", doctorToken);
        using var elevatedResponse = await host.Client.SendAsync(doctorWithSpoofedHeaders);
        Assert.Equal(HttpStatusCode.Forbidden, elevatedResponse.StatusCode);

        var patientToken = CreatePatientToken();
        using var patientWithSpoofedHeaders = new HttpRequestMessage(HttpMethod.Get, "/api/v1/doctors");
        AddSpoofedHeaders(patientWithSpoofedHeaders);
        patientWithSpoofedHeaders.Headers.Authorization = new AuthenticationHeaderValue("Bearer", patientToken);
        using var patientResponse = await host.Client.SendAsync(patientWithSpoofedHeaders);
        Assert.Equal(HttpStatusCode.Forbidden, patientResponse.StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/audit/events", HttpStatusCode.MethodNotAllowed)]
    [InlineData("/api/v1/notifications", HttpStatusCode.NotFound)]
    public async Task RemovedAnonymousIngestEndpoints_AreNotPostable(string path, HttpStatusCode expected)
    {
        await using var host = await TestApiHost.StartAsync();
        var adminToken = CreateStaffToken(AuthorizationRoles.Admin);

        using var response = await host.SendAsync("POST", path, "{}", adminToken);

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public void ActorContext_IgnoresSpoofedHeadersAndBodyActorsInEveryEnvironment(string environmentName)
    {
        var http = CreateHttpContext(environmentName);
        AddSpoofedHeaders(http);

        var actor = ActorContext.FromHttp(http);

        Assert.Equal("", actor.ActorId);
        Assert.Empty(actor.NormalizedRoles);
        Assert.Equal("", actor.FacilityId);
        Assert.Equal(ConsentState.Unknown, actor.Consent);
        Assert.Null(actor.OtpVerified);
    }

    [Fact]
    public void ActorContext_ClaimsTakePrecedenceAndReservedRolesAreRejected()
    {
        var identity = new ClaimsIdentity(
        [
            new Claim("sub", "22222222-2222-2222-2222-222222222222"),
            new Claim("role", AuthorizationRoles.Doctor),
            new Claim("role", "VerificationOfficer"),
            new Claim("role", "Auditor"),
            new Claim("facility_id", FacilityId.ToString())
        ], "test");
        var http = CreateHttpContext(Environments.Production, new ClaimsPrincipal(identity));
        AddSpoofedHeaders(http);

        var actor = ActorContext.FromHttp(http);

        Assert.Equal("22222222-2222-2222-2222-222222222222", actor.ActorId);
        Assert.Equal(new[] { AuthorizationRoles.Doctor }, actor.NormalizedRoles);
        Assert.Equal(FacilityId.ToString(), actor.FacilityId);
        Assert.Equal("", ActorContext.NormalizeRole("VerificationOfficer"));
        Assert.Equal("", ActorContext.NormalizeRole("Auditor"));
        Assert.Equal("", ActorContext.NormalizeRole("not-a-real-role"));
        Assert.Equal(AuthorizationRoles.Receptionist, ActorContext.NormalizeRole("receptionist"));
    }

    private static DefaultHttpContext CreateHttpContext(string environmentName, ClaimsPrincipal? user = null)
    {
        var services = new ServiceCollection()
            .AddSingleton<IHostEnvironment>(new TestHostEnvironment { EnvironmentName = environmentName })
            .BuildServiceProvider();
        return new DefaultHttpContext
        {
            RequestServices = services,
            User = user ?? new ClaimsPrincipal(new ClaimsIdentity())
        };
    }

    private static void AddSpoofedHeaders(HttpContext http)
    {
        http.Request.Headers["X-Actor-Id"] = "spoofed-actor";
        http.Request.Headers["X-Role"] = "Admin,Doctor";
        http.Request.Headers["X-Facility-Id"] = FacilityId.ToString();
        http.Request.Headers["X-Consent"] = "true";
        http.Request.Headers["X-Otp-Verified"] = "true";
    }

    private static void AddSpoofedHeaders(HttpRequestMessage request)
    {
        request.Headers.Add("X-Actor-Id", "spoofed-actor");
        request.Headers.Add("X-Role", "Admin,Doctor");
        request.Headers.Add("X-Facility-Id", FacilityId.ToString());
        request.Headers.Add("X-Consent", "true");
        request.Headers.Add("X-Otp-Verified", "true");
    }

    private static TokenService CreateTokenService() =>
        new(
            Options.Create(new JwtOptions
            {
                Issuer = TestIssuer,
                Audience = TestAudience,
                SigningKey = TestSigningKey,
                TokenLifetimeMinutes = 15
            }),
            TimeProvider.System);

    private static string CreateStaffToken(params string[] roles)
    {
        var staff = new StaffUser
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            FullName = "Test Staff",
            PhoneNumber = "0911000099",
            NormalizedPhone = "0911000099",
            PasswordHash = "test-hash",
            IsActive = true
        };
        var membership = new StaffFacilityMembership
        {
            StaffUserId = staff.Id,
            FacilityId = FacilityId,
            Roles = roles.ToList(),
            Status = StaffMembershipStatuses.Active
        };
        staff.Memberships.Add(membership);
        return CreateTokenService().CreateStaffToken(staff, membership, "Test Facility", "Hospital").AccessToken;
    }

    private static string CreatePatientToken() =>
        CreateTokenService().CreatePatientToken(Guid.Parse("33333333-3333-3333-3333-333333333333"), "Test Patient").AccessToken;

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "FydaHealth.Api.Tests";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class TestApiHost : IAsyncDisposable
    {
        private readonly WebApplication _app;

        private TestApiHost(WebApplication app, HttpClient client)
        {
            _app = app;
            Client = client;
        }

        public HttpClient Client { get; }

        public static async Task<TestApiHost> StartAsync()
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                EnvironmentName = Environments.Production,
                ContentRootPath = AppContext.BaseDirectory
            });
            builder.Logging.ClearProviders();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = TestIssuer,
                ["Jwt:Audience"] = TestAudience,
                ["Jwt:SigningKey"] = TestSigningKey,
                ["Jwt:TokenLifetimeMinutes"] = "15"
            });
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddFydaHealthAuthentication(builder.Configuration);
            builder.Services.AddFydaHealthAuthorization();
            builder.Services.AddControllers().AddApplicationPart(typeof(Program).Assembly);

            var app = builder.Build();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            await app.StartAsync();

            var address = app.Services
                .GetRequiredService<IServer>()
                .Features.Get<IServerAddressesFeature>()!
                .Addresses.First();
            var client = new HttpClient { BaseAddress = new Uri(address) };
            return new TestApiHost(app, client);
        }

        public async Task<HttpResponseMessage> SendAsync(
            string method,
            string path,
            string? body,
            string? bearerToken = null)
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), path);
            if (body is not null)
                request.Content = new StringContent(body, Encoding.UTF8, "application/json");
            if (!string.IsNullOrWhiteSpace(bearerToken))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
            return await Client.SendAsync(request);
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
    }
}
