using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using FaydHealth.Api.Modules.IdentityConsent.DTOs;
using FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Authorization.Consent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace FaydHealth.Api.Modules.IdentityConsent.Controllers;

[ApiController]
[Route("api/v1/consents/requests")]
public sealed class ConsentRequestsController(
    IConsentRequestStore requestStore,
    IConsentGrantStore grantStore,
    IFaydaClient faydaClient,
    IPatientIdentityResolver patientIdentityResolver,
    TimeProvider timeProvider) : ControllerBase
{
    private static readonly TimeSpan RequestLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan ApprovalLifetime = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ConsentLifetime = TimeSpan.FromMinutes(15);

    [HttpPost]
    [Authorize(Roles = "Staff")]
    public async Task<ActionResult<CreateConsentRequestResponseDTO>> Create(
        [FromBody] CreateConsentRequestDTO dto,
        CancellationToken cancellationToken)
    {
        var staffIdValue = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        var facilityIdValue = User.FindFirstValue("facility_id");
        if (!Guid.TryParse(staffIdValue, out var staffId) || !Guid.TryParse(facilityIdValue, out var facilityId))
        {
            return Forbid();
        }

        var now = timeProvider.GetUtcNow();
        var state = NewToken();
        var nonce = NewToken();
        var request = new ConsentRequest(
            Guid.NewGuid(),
            staffId,
            facilityId,
            dto.Scope,
            dto.Purpose.Trim(),
            now.Add(RequestLifetime),
            state,
            nonce,
            ConsentRequestStatus.PendingFayda);

        if (!await requestStore.CreateAsync(request, cancellationToken))
        {
            return Conflict();
        }

        return Ok(new CreateConsentRequestResponseDTO
        {
            RequestId = request.Id,
            FaydaLoginUrl = faydaClient.BuildLoginUrl(state, nonce),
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
            ExpiresAt = now.Add(ConsentLifetime),
            Status = ConsentStatus.Active
        };

        if (!await grantStore.AddAsync(grant, cancellationToken) ||
            !await requestStore.FinishApprovalAsync(requestId, ConsentRequestStatus.Approved, cancellationToken))
        {
            return Conflict();
        }

        return Ok(new ConsentApprovalResponseDTO
        {
            Status = "Approved",
            ConsentGrantId = grant.Id,
            ExpiresAt = grant.ExpiresAt
        });
    }

    private static string NewToken() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
