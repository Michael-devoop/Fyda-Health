using FaydHealth.Api.Modules.IdentityConsent.DTOs;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Auditing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FaydHealth.Api.Modules.IdentityConsent.Controllers;

[ApiController]
[Route("api/v1/auth/staff")]
public sealed class StaffAuthController(
    IStaffUserStore staffUserStore,
    IPasswordHasher passwordHasher,
    IOtpService otpService,
    ITokenService tokenService,
    IAuditLogger auditLogger,
    TimeProvider timeProvider) : ControllerBase
{
    private readonly string _dummyPasswordHash = passwordHasher.Hash("dummy-password-value");

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<MfaChallengeResponseDTO>> Login(
        [FromBody] LoginDTO dto,
        CancellationToken cancellationToken)
    {
        var staff = await staffUserStore.FindByPhoneAsync(dto.PhoneNumber, cancellationToken);
        var passwordValid = passwordHasher.Verify(dto.Password, staff?.PasswordHash ?? _dummyPasswordHash);

        if (staff is null || !staff.IsActive || !passwordValid)
        {
            await auditLogger.RecordAsync(AuditEvent.Create(
                timeProvider.GetUtcNow(),
                "staff.login",
                "denied",
                actorId: staff?.Id,
                actorRole: staff?.Role,
                facilityId: staff?.FacilityId,
                details: "Invalid credentials."), cancellationToken);

            return Unauthorized();
        }

        var challenge = await otpService.IssueAsync(staff.PhoneNumber, OtpPurpose.StaffMfa, staff.Id, cancellationToken);
        if (challenge.Status != OtpIssueStatus.Success)
        {
            return OtpIssueFailure(challenge.Status);
        }

        await auditLogger.RecordAsync(AuditEvent.Create(
            timeProvider.GetUtcNow(),
            "staff.login",
            "mfa-challenged",
            actorId: staff.Id,
            actorRole: staff.Role,
            facilityId: staff.FacilityId), cancellationToken);

        return Ok(new MfaChallengeResponseDTO
        {
            ChallengeId = challenge.ChallengeId!.Value,
            ExpiresAt = challenge.ExpiresAt!.Value
        });
    }

    [HttpPost("mfa")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthTokenResponseDTO>> VerifyMfa(
        [FromBody] StaffMfaDTO dto,
        CancellationToken cancellationToken)
    {
        var verification = await otpService.VerifyAsync(dto.ChallengeId, dto.Code, cancellationToken);
        if (verification.Status != OtpVerificationStatus.Success || verification.Purpose != OtpPurpose.StaffMfa)
        {
            await auditLogger.RecordAsync(AuditEvent.Create(
                timeProvider.GetUtcNow(),
                "staff.mfa",
                "denied",
                consentRequestId: null,
                details: verification.Status.ToString()), cancellationToken);

            return VerificationFailure(verification.Status);
        }

        var staff = await staffUserStore.GetAsync(verification.SubjectId!.Value, cancellationToken);
        if (staff is null || !staff.IsActive)
        {
            return Unauthorized();
        }

        var token = tokenService.CreateStaffToken(staff);
        await auditLogger.RecordAsync(AuditEvent.Create(
            timeProvider.GetUtcNow(),
            "staff.mfa",
            "verified",
            actorId: staff.Id,
            actorRole: staff.Role,
            facilityId: staff.FacilityId), cancellationToken);

        return Ok(new AuthTokenResponseDTO
        {
            AccessToken = token.AccessToken,
            TokenType = "Bearer",
            ExpiresAt = token.ExpiresAt,
            Role = staff.Role,
            FacilityId = staff.FacilityId
        });
    }

    [HttpPost("password-reset")]
    [AllowAnonymous]
    public async Task<IActionResult> RequestPasswordReset(
        [FromBody] PasswordResetRequestDTO dto,
        CancellationToken cancellationToken)
    {
        var staff = await staffUserStore.FindByPhoneAsync(dto.PhoneNumber, cancellationToken);
        if (staff is null)
        {
            // Do not reveal whether the phone number belongs to a staff account.
            return Accepted();
        }

        var challenge = await otpService.IssueAsync(staff.PhoneNumber, OtpPurpose.PasswordReset, staff.Id, cancellationToken);
        if (challenge.Status != OtpIssueStatus.Success)
        {
            return OtpIssueFailure(challenge.Status);
        }

        await auditLogger.RecordAsync(AuditEvent.Create(
            timeProvider.GetUtcNow(),
            "staff.password-reset",
            "requested",
            actorId: staff.Id,
            actorRole: staff.Role,
            facilityId: staff.FacilityId), cancellationToken);

        return Accepted(new MfaChallengeResponseDTO
        {
            ChallengeId = challenge.ChallengeId!.Value,
            ExpiresAt = challenge.ExpiresAt!.Value
        });
    }

    [HttpPost("password-reset/complete")]
    [AllowAnonymous]
    public async Task<IActionResult> CompletePasswordReset(
        [FromBody] PasswordResetCompleteDTO dto,
        CancellationToken cancellationToken)
    {
        var verification = await otpService.VerifyAsync(dto.ChallengeId, dto.Code, cancellationToken);
        if (verification.Status != OtpVerificationStatus.Success || verification.Purpose != OtpPurpose.PasswordReset)
        {
            return VerificationFailure(verification.Status);
        }

        var staff = await staffUserStore.GetAsync(verification.SubjectId!.Value, cancellationToken);
        if (staff is null || !staff.IsActive)
        {
            return Unauthorized();
        }

        staff.PasswordHash = passwordHasher.Hash(dto.NewPassword);
        await staffUserStore.UpdateAsync(staff, cancellationToken);
        await auditLogger.RecordAsync(AuditEvent.Create(
            timeProvider.GetUtcNow(),
            "staff.password-reset",
            "completed",
            actorId: staff.Id,
            actorRole: staff.Role,
            facilityId: staff.FacilityId), cancellationToken);

        return NoContent();
    }

    private ActionResult OtpIssueFailure(OtpIssueStatus status) => status switch
    {
        OtpIssueStatus.RateLimited => Problem(
            title: "Too many verification codes requested.",
            detail: "Wait before requesting another code.",
            statusCode: StatusCodes.Status429TooManyRequests),
        _ => Problem(
            title: "Verification code could not be sent.",
            statusCode: StatusCodes.Status400BadRequest)
    };

    private ActionResult VerificationFailure(OtpVerificationStatus status) => status switch
    {
        OtpVerificationStatus.TooManyAttempts => Problem(
            title: "Too many verification attempts.",
            detail: "Request a new code and try again later.",
            statusCode: StatusCodes.Status429TooManyRequests),
        OtpVerificationStatus.Expired => Problem(
            title: "The verification code has expired.",
            statusCode: StatusCodes.Status400BadRequest),
        OtpVerificationStatus.AlreadyUsed => Problem(
            title: "The verification code has already been used.",
            statusCode: StatusCodes.Status400BadRequest),
        _ => Problem(
            title: "The verification code is invalid.",
            statusCode: StatusCodes.Status400BadRequest)
    };
}
