using System.Security.Cryptography;
using System.Text;
using FaydHealth.Api.Configuration;
using FydaHealth.Api.Modules.Facilities.Services;
using FaydHealth.Api.Modules.IdentityConsent.DTOs;
using FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Auditing;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FaydHealth.Api.Modules.IdentityConsent.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/consents/requests")]
public sealed class ConsentRequestsController(
    IConsentRequestStore requestStore,
    IConsentGrantStore grantStore,
    IStaffUserStore staffUserStore,
    IFaydaClient faydaClient,
    IPatientIdentityResolver patientIdentityResolver,
    IFacilityDirectory facilityDirectory,
    ITokenService tokenService,
    IAuditLogger auditLogger,
    IOptions<ConsentOptions> consentOptions,
    TimeProvider timeProvider,
    IHostEnvironment environment,
    ILogger<ConsentRequestsController> logger) : ControllerBase
{
    private readonly ConsentOptions _options = consentOptions.Value;

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.Staff)]
    public async Task<ActionResult<CreateConsentRequestResponseDTO>> Create(
        [FromBody] CreateConsentRequestDTO dto,
        CancellationToken cancellationToken)
    {
        var staffId = User.GetUserId();
        var facilityId = User.GetFacilityId();
        if (staffId is null || facilityId is null)
        {
            return Forbid();
        }

        var staff = await staffUserStore.GetAsync(staffId.Value, cancellationToken);
        if (!StaffMembershipAuthorization.HasActiveMembership(staff, facilityId.Value))
        {
            return Forbid();
        }

        if (!string.IsNullOrWhiteSpace(dto.FaydaId))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Direct Fayda ID consent is not supported.",
                Detail = "Start the patient consent request through the Fayda login flow instead."
            });
        }

        var now = timeProvider.GetUtcNow();
        var purpose = dto.Purpose.Trim();
        var requestExpiresAt = now.AddMinutes(_options.RequestLifetimeMinutes);

        var requestId = Guid.NewGuid();
        var state = $"{requestId:N}.{NewToken()}";
        var nonce = NewToken();
        var request = new ConsentRequest
        {
            Id = requestId,
            StaffId = staffId.Value,
            FacilityId = facilityId.Value,
            Scope = dto.Scope,
            Purpose = purpose,
            ExpiresAt = requestExpiresAt,
            State = state,
            Nonce = nonce,
            Status = ConsentRequestStatus.PendingFayda,
            CreatedAt = now
        };

        if (!await requestStore.CreateAsync(request, cancellationToken))
        {
            return Conflict();
        }

        await auditLogger.RecordAsync(AuditEvent.Create(
            now,
            "consent.request",
            "created",
            actorId: staffId,
            actorRole: User.GetRole(),
            facilityId: facilityId,
            consentRequestId: request.Id,
            details: "Fayda login flow."), cancellationToken);

        var loginUrl = faydaClient.BuildLoginUrl(state, nonce);
        if (environment.IsDevelopment())
        {
            var callbackUrl = QueryHelpers.AddQueryString(
                new Uri(_options.DevFaydaCallbackUrl).GetLeftPart(UriPartial.Path),
                new Dictionary<string, string?>
                {
                    ["state"] = state,
                    ["code"] = _options.DevFaydaCode
                });
            logger.LogInformation(
                "[DEV CONSENT] requestId={RequestId} complete body: {{\"code\":\"{Code}\",\"state\":\"{State}\"}} expiresAt={ExpiresAt:O} loginUrl={LoginUrl} callbackUrl={CallbackUrl}",
                request.Id,
                _options.DevFaydaCode,
                state,
                request.ExpiresAt,
                loginUrl,
                callbackUrl);
        }

        return Ok(new CreateConsentRequestResponseDTO
        {
            RequestId = request.Id,
            FaydaLoginUrl = loginUrl,
            ExpiresAt = request.ExpiresAt
        });
    }

    [HttpPost("{requestId:guid}/complete")]
    [AllowAnonymous]
    public async Task<ActionResult<ConsentApprovalPromptDTO>> Complete(
        Guid requestId,
        [FromBody] CompleteConsentRequestDTO dto,
        CancellationToken cancellationToken)
    {
        var request = await requestStore.TryBeginCompletionAsync(requestId, dto.State, timeProvider.GetUtcNow(), cancellationToken);
        if (request is null)
        {
            return BadRequest("The consent request is invalid, expired, or already used.");
        }

        FaydaIdentity identity;
        try
        {
            identity = await faydaClient.CompleteLoginAsync(dto.Code, request.Nonce);
        }
        catch (FaydaAuthenticationException)
        {
            await requestStore.FailCompletionAsync(requestId, cancellationToken);
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(identity.Subject) || string.IsNullOrWhiteSpace(identity.FullName))
        {
            await requestStore.FailCompletionAsync(requestId, cancellationToken);
            return Unauthorized();
        }

        var facility = await facilityDirectory.GetAsync(request.FacilityId, cancellationToken);
        if (facility is null)
        {
            await requestStore.FailCompletionAsync(requestId, cancellationToken);
            return Conflict(new ProblemDetails { Title = "The consent facility could not be found." });
        }

        var approvalToken = NewToken();
        var approvalExpiresAt = timeProvider.GetUtcNow().AddMinutes(_options.ApprovalLifetimeMinutes);
        if (!await requestStore.CompleteFaydaAsync(
                requestId,
                identity,
                HashToken(approvalToken),
                approvalExpiresAt,
                cancellationToken))
        {
            return Conflict();
        }

        return Ok(new ConsentApprovalPromptDTO
        {
            ApprovalToken = approvalToken,
            PatientName = identity.FullName,
            FacilityId = request.FacilityId,
            FacilityName = facility.Name,
            FacilityType = facility.Type,
            Scope = request.Scope,
            Purpose = request.Purpose,
            ExpiresAt = approvalExpiresAt
        });
    }

    [HttpPost("{requestId:guid}/approve")]
    [AllowAnonymous]
    public async Task<ActionResult<ConsentApprovalResponseDTO>> Approve(
        Guid requestId,
        [FromBody] ApproveConsentRequestDTO dto,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var request = await requestStore.TryBeginApprovalAsync(
            requestId,
            HashToken(dto.ApprovalToken),
            now,
            cancellationToken);
        if (request is null)
        {
            return Unauthorized();
        }

        if (!dto.Approved)
        {
            if (!await requestStore.FinishApprovalAsync(requestId, ConsentRequestStatus.Declined, cancellationToken))
            {
                return Conflict();
            }

            return Ok(new ConsentApprovalResponseDTO { Status = "Declined" });
        }

        if (request.Identity is null)
        {
            return Conflict();
        }

        var patientId = await patientIdentityResolver.ResolvePatientIdAsync(request.Identity, cancellationToken);
        var grant = new ConsentGrant
        {
            PatientId = patientId,
            FacilityId = request.FacilityId,
            Scope = request.Scope,
            Purpose = request.Purpose,
            FaydaSubject = request.Identity.Subject,
            IdentityVerifiedAt = now,
            ExpiresAt = now.AddMinutes(_options.DefaultConsentMinutes),
            Status = ConsentStatus.Active,
            CreatedAt = now,
            IsStanding = request.Standing
        };

        if (!await grantStore.AddAsync(grant, cancellationToken) ||
            !await requestStore.FinishApprovalAsync(requestId, ConsentRequestStatus.Approved, cancellationToken))
        {
            return Conflict();
        }

        await auditLogger.RecordAsync(AuditEvent.Create(
            now,
            "consent.granted",
            "success",
            actorId: patientId,
            actorRole: AuthorizationRoles.Patient,
            patientId: patientId,
            facilityId: grant.FacilityId,
            consentId: grant.Id,
            consentRequestId: request.Id), cancellationToken);

        var patientToken = tokenService.CreatePatientToken(patientId, request.Identity.FullName);
        return Ok(new ConsentApprovalResponseDTO
        {
            Status = "Approved",
            ConsentGrantId = grant.Id,
            ExpiresAt = grant.ExpiresAt,
            PatientAccessToken = patientToken.AccessToken
        });
    }

    private static string NewToken() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
