using System.Security.Cryptography;
using System.Text;
using FaydHealth.Api.Configuration;
using FaydHealth.Api.Modules.IdentityConsent.DTOs;
using FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Auditing;
using FaydHealth.Api.Shared.Authorization;
using FaydHealth.Api.Shared.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace FaydHealth.Api.Modules.IdentityConsent.Controllers;

[ApiController]
[Route("api/v1/consents/requests")]
public sealed class ConsentRequestsController(
    IConsentRequestStore requestStore,
    IConsentGrantStore grantStore,
    IFaydaClient faydaClient,
    IPatientIdentityResolver patientIdentityResolver,
    IOtpService otpService,
    IPatientStore patientStore,
    ITokenService tokenService,
    IAuditLogger auditLogger,
    INotificationSender notificationSender,
    IOptions<ConsentOptions> consentOptions,
    TimeProvider timeProvider) : ControllerBase
{
    private static readonly TimeSpan ApprovalLifetime = TimeSpan.FromMinutes(5);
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

        var now = timeProvider.GetUtcNow();
        var purpose = dto.Purpose.Trim();
        var requestExpiresAt = now.AddMinutes(_options.RequestLifetimeMinutes);

        if (!string.IsNullOrWhiteSpace(dto.FaydaId))
        {
            return await CreateWithOtpAsync(dto, staffId.Value, facilityId.Value, purpose, now, requestExpiresAt, cancellationToken);
        }

        var state = NewToken();
        var nonce = NewToken();
        var request = new ConsentRequest
        {
            Id = Guid.NewGuid(),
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

        return Ok(new CreateConsentRequestResponseDTO
        {
            RequestId = request.Id,
            FaydaLoginUrl = faydaClient.BuildLoginUrl(state, nonce),
            ExpiresAt = request.ExpiresAt
        });
    }

    [HttpPost("{requestId:guid}/verify")]
    [Authorize(Policy = AuthorizationPolicies.Staff)]
    public async Task<ActionResult<ConsentGrantResponseDTO>> VerifyOtp(
        Guid requestId,
        [FromBody] VerifyConsentOtpDTO dto,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var request = await requestStore.TryBeginOtpVerificationAsync(requestId, now, cancellationToken);
        if (request is null || request.PatientId is null || request.OtpChallengeId is null)
        {
            return BadRequest(new ProblemDetails { Title = "The consent request is invalid, expired, or already used." });
        }

        var verification = await otpService.VerifyAsync(request.OtpChallengeId.Value, dto.Code, cancellationToken);
        if (verification.Status != OtpVerificationStatus.Success ||
            verification.Purpose != OtpPurpose.Consent ||
            verification.SubjectId != requestId)
        {
            await requestStore.FinishOtpAsync(requestId, approved: false, cancellationToken);
            await auditLogger.RecordAsync(AuditEvent.Create(
                now,
                "consent.otp",
                "denied",
                actorId: User.GetUserId(),
                actorRole: User.GetRole(),
                facilityId: request.FacilityId,
                consentRequestId: request.Id,
                details: verification.Status.ToString()), cancellationToken);

            return verification.Status == OtpVerificationStatus.TooManyAttempts
                ? Problem(title: "Too many verification attempts.", statusCode: StatusCodes.Status429TooManyRequests)
                : BadRequest(new ProblemDetails { Title = "The verification code is invalid, expired, or already used." });
        }

        var patient = await patientStore.GetAsync(request.PatientId.Value, cancellationToken);
        if (patient is null)
        {
            await requestStore.FinishOtpAsync(requestId, approved: false, cancellationToken);
            return Conflict();
        }

        var lifetime = request.Standing
            ? TimeSpan.FromDays(_options.StandingConsentDays)
            : TimeSpan.FromMinutes(_options.DefaultConsentMinutes);

        var grant = new ConsentGrant
        {
            PatientId = patient.Id,
            FacilityId = request.FacilityId,
            Scope = request.Scope,
            Purpose = request.Purpose,
            FaydaSubject = IdentityNormalization.NormalizeFaydaId(patient.FaydaId),
            IdentityVerifiedAt = now,
            ExpiresAt = now.Add(lifetime),
            Status = ConsentStatus.Active,
            CreatedAt = now,
            IsStanding = request.Standing
        };

        if (!await grantStore.AddAsync(grant, cancellationToken) ||
            !await requestStore.FinishOtpAsync(requestId, approved: true, cancellationToken))
        {
            return Conflict();
        }

        await auditLogger.RecordAsync(AuditEvent.Create(
            now,
            "consent.granted",
            "success",
            actorId: User.GetUserId(),
            actorRole: User.GetRole(),
            patientId: patient.Id,
            facilityId: grant.FacilityId,
            consentId: grant.Id,
            consentRequestId: request.Id,
            details: request.Standing ? "Standing consent." : "Time-limited consent."), cancellationToken);

        await notificationSender.SendConsentReceiptAsync(
            patient.Id,
            grant.FacilityId,
            grant.Purpose,
            grant.ExpiresAt,
            revoked: false,
            cancellationToken);

        return Ok(ConsentGrantResponseDTO.FromGrant(grant, now));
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

        var approvalToken = NewToken();
        var approvalExpiresAt = timeProvider.GetUtcNow().Add(ApprovalLifetime);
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

    private async Task<ActionResult<CreateConsentRequestResponseDTO>> CreateWithOtpAsync(
        CreateConsentRequestDTO dto,
        Guid staffId,
        Guid facilityId,
        string purpose,
        DateTimeOffset now,
        DateTimeOffset requestExpiresAt,
        CancellationToken cancellationToken)
    {
        var patient = await patientStore.FindByFaydaIdAsync(dto.FaydaId!, cancellationToken);
        if (patient is null)
        {
            return NotFound(new ProblemDetails { Title = "No patient is registered with that Fayda ID." });
        }

        var requestId = Guid.NewGuid();
        var otp = await otpService.IssueAsync(patient.Phone, OtpPurpose.Consent, requestId, cancellationToken);
        if (otp.Status != OtpIssueStatus.Success)
        {
            return otp.Status == OtpIssueStatus.RateLimited
                ? Problem(title: "Too many verification codes requested.", statusCode: StatusCodes.Status429TooManyRequests)
                : Problem(title: "Verification code could not be sent.", statusCode: StatusCodes.Status400BadRequest);
        }

        var request = new ConsentRequest
        {
            Id = requestId,
            StaffId = staffId,
            FacilityId = facilityId,
            Scope = dto.Scope,
            Purpose = purpose,
            ExpiresAt = requestExpiresAt,
            State = string.Empty,
            Nonce = string.Empty,
            Status = ConsentRequestStatus.PendingOtp,
            PatientId = patient.Id,
            OtpChallengeId = otp.ChallengeId,
            Standing = dto.Standing,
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
            patientId: patient.Id,
            facilityId: facilityId,
            consentRequestId: request.Id,
            details: "Patient phone OTP flow."), cancellationToken);

        await auditLogger.RecordAsync(AuditEvent.Create(
            now,
            "consent.otp",
            "sent",
            actorId: staffId,
            actorRole: User.GetRole(),
            patientId: patient.Id,
            facilityId: facilityId,
            consentRequestId: request.Id), cancellationToken);

        return Ok(new CreateConsentRequestResponseDTO
        {
            RequestId = request.Id,
            ExpiresAt = request.ExpiresAt,
            OtpExpiresAt = otp.ExpiresAt
        });
    }

    private static string NewToken() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
