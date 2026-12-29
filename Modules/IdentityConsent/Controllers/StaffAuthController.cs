using FydaHealth.Api.Modules.Facilities.Services;
using FaydHealth.Api.Modules.IdentityConsent.DTOs;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Auditing;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FaydHealth.Api.Modules.IdentityConsent.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/auth/staff")]
public sealed class StaffAuthController(
    IStaffUserStore staffUserStore,
    IPasswordHasher passwordHasher,
    IOtpService otpService,
    ITokenService tokenService,
    IStaffRefreshTokenService refreshTokenService,
    IFacilityDirectory facilityDirectory,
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
        var storedHash = string.IsNullOrWhiteSpace(staff?.PasswordHash) ? _dummyPasswordHash : staff!.PasswordHash;
        var passwordValid = passwordHasher.Verify(dto.Password, storedHash);

        if (staff is null || !staff.IsActive || !passwordValid)
        {
            await auditLogger.RecordAsync(AuditEvent.Create(
                timeProvider.GetUtcNow(),
                "staff.login",
                "denied",
                actorId: staff?.Id,
                actorRole: FormatAccountRoles(staff),
                details: "Invalid credentials."), cancellationToken);

            return Unauthorized();
        }

        if (staff.MustChangePassword)
        {
            if (staff.TemporaryPasswordExpiresAt is null ||
                staff.TemporaryPasswordExpiresAt <= timeProvider.GetUtcNow())
            {
                await auditLogger.RecordAsync(AuditEvent.Create(
                    timeProvider.GetUtcNow(),
                    "staff.login",
                    "denied",
                    actorId: staff.Id,
                    actorRole: FormatAccountRoles(staff),
                    details: "Temporary password expired."), cancellationToken);
                return Unauthorized();
            }

            await auditLogger.RecordAsync(AuditEvent.Create(
                timeProvider.GetUtcNow(),
                "staff.login",
                "password-change-required",
                actorId: staff.Id,
                actorRole: FormatAccountRoles(staff),
                details: "Temporary password must be changed before login."), cancellationToken);

            return Problem(
                title: "Password change required.",
                detail: "Change the temporary password before signing in.",
                statusCode: StatusCodes.Status403Forbidden);
        }

        var eligible = await GetEligibleMembershipsAsync(staff, cancellationToken);
        if (eligible.Count == 0)
        {
            await auditLogger.RecordAsync(AuditEvent.Create(
                timeProvider.GetUtcNow(),
                "staff.login",
                "denied",
                actorId: staff.Id,
                actorRole: FormatAccountRoles(staff),
                details: "Staff has no active facility membership."), cancellationToken);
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
            actorRole: eligible.Count == 1 ? FormatRoles(eligible[0].Roles) : FormatAccountRoles(staff),
            facilityId: eligible.Count == 1 ? eligible[0].Membership.FacilityId : null), cancellationToken);

        return Ok(new MfaChallengeResponseDTO
        {
            ChallengeId = challenge.ChallengeId!.Value,
            ExpiresAt = challenge.ExpiresAt!.Value,
            Facilities = eligible.Select(item => new StaffFacilityChoiceDTO
            {
                FacilityId = item.Membership.FacilityId,
                FacilityName = item.Facility.Name,
                FacilityType = item.Facility.Type
            }).ToList()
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

        if (verification.SubjectId is not { } staffId)
        {
            return Unauthorized();
        }

        var staff = await staffUserStore.GetAsync(staffId, cancellationToken);
        if (staff is null || !staff.IsActive || staff.MustChangePassword)
        {
            return Unauthorized();
        }

        var eligible = await GetEligibleMembershipsAsync(staff, cancellationToken);
        if (eligible.Count == 0)
        {
            await auditLogger.RecordAsync(AuditEvent.Create(
                timeProvider.GetUtcNow(),
                "staff.mfa",
                "denied",
                actorId: staff.Id,
                actorRole: FormatAccountRoles(staff),
                details: "Staff has no active facility membership with valid roles."), cancellationToken);
            return Unauthorized();
        }

        EligibleMembership selected;
        if (dto.FacilityId is { } requestedFacilityId)
        {
            var match = eligible.FirstOrDefault(item => item.Membership.FacilityId == requestedFacilityId);
            if (match is null)
            {
                await auditLogger.RecordAsync(AuditEvent.Create(
                    timeProvider.GetUtcNow(),
                    "staff.mfa",
                    "denied",
                    actorId: staff.Id,
                    actorRole: FormatAccountRoles(staff),
                    facilityId: requestedFacilityId,
                    details: "Selected facility membership is not active."), cancellationToken);
                return Unauthorized();
            }

            selected = match;
        }
        else if (eligible.Count == 1)
        {
            selected = eligible[0];
        }
        else
        {
            await auditLogger.RecordAsync(AuditEvent.Create(
                timeProvider.GetUtcNow(),
                "staff.mfa",
                "denied",
                actorId: staff.Id,
                actorRole: FormatAccountRoles(staff),
                details: "Facility selection required."), cancellationToken);
            return Problem(
                title: "Facility selection required.",
                detail: "Choose an active facility membership when verifying MFA.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var membership = selected.Membership;
        var roles = selected.Roles;
        var facility = selected.Facility;

        var refreshToken = await refreshTokenService.IssueAsync(
            staff.Id,
            membership.Id,
            roles,
            membership.FacilityId,
            facility.Name,
            facility.Type,
            cancellationToken);
        var token = tokenService.CreateStaffToken(
            staff,
            membership,
            refreshToken.IssuedAt,
            facility.Name,
            facility.Type);
        await auditLogger.RecordAsync(AuditEvent.Create(
            timeProvider.GetUtcNow(),
            "staff.mfa",
            "verified",
            actorId: staff.Id,
            actorRole: FormatRoles(roles),
            facilityId: membership.FacilityId), cancellationToken);

        return Ok(new AuthTokenResponseDTO
        {
            AccessToken = token.AccessToken,
            TokenType = "Bearer",
            ExpiresAt = token.ExpiresAt,
            Role = roles[0],
            Roles = roles,
            FacilityId = membership.FacilityId,
            FacilityName = facility.Name,
            FacilityType = facility.Type,
            FullName = staff.FullName,
            PhoneNumber = staff.PhoneNumber,
            RefreshToken = refreshToken.Token,
            RefreshTokenExpiresAt = refreshToken.ExpiresAt
        });
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthTokenResponseDTO>> Refresh(
        [FromBody] StaffRefreshDTO dto,
        CancellationToken cancellationToken)
    {
        var rotation = await refreshTokenService.RotateAsync(dto.RefreshToken, cancellationToken);
        if (rotation.Status != StaffRefreshRotationStatus.Success ||
            rotation.StaffId is null ||
            rotation.RefreshToken is null)
        {
            var detail = rotation.Status switch
            {
                StaffRefreshRotationStatus.Expired => "Refresh token expired.",
                StaffRefreshRotationStatus.Reused => "Refresh token reuse detected; session family revoked.",
                _ => "Invalid refresh token."
            };
            await auditLogger.RecordAsync(AuditEvent.Create(
                timeProvider.GetUtcNow(),
                "staff.refresh",
                "denied",
                actorId: rotation.StaffId,
                actorRole: FormatRoles(rotation.RolesSnapshot),
                facilityId: rotation.FacilityIdSnapshot,
                details: detail), cancellationToken);

            return Unauthorized();
        }

        var staff = await staffUserStore.GetAsync(rotation.StaffId.Value, cancellationToken);
        if (staff is null || !staff.IsActive)
        {
            await refreshTokenService.RevokeAllForStaffAsync(rotation.StaffId.Value, cancellationToken);
            await auditLogger.RecordAsync(AuditEvent.Create(
                timeProvider.GetUtcNow(),
                "staff.refresh",
                "denied",
                actorId: rotation.StaffId,
                actorRole: FormatRoles(rotation.RolesSnapshot),
                facilityId: rotation.FacilityIdSnapshot,
                details: "Staff account inactive."), cancellationToken);

            return Unauthorized();
        }

        var membershipId = rotation.MembershipIdSnapshot;
        var membership = membershipId is { } snapshotMembershipId
            ? staff.Memberships.FirstOrDefault(item => item.Id == snapshotMembershipId)
            : null;
        var roles = membership is null
            ? []
            : AuthorizationRoles.NormalizeStaffRoles(membership.Roles);
        var snapshotRoles = AuthorizationRoles.NormalizeStaffRoles(rotation.RolesSnapshot);

        if (membership is null ||
            membership.StaffUserId != staff.Id ||
            !string.Equals(membership.Status, StaffMembershipStatuses.Active, StringComparison.Ordinal) ||
            membership.FacilityId != rotation.FacilityIdSnapshot ||
            !roles.SequenceEqual(snapshotRoles, StringComparer.Ordinal) ||
            roles.Length == 0)
        {
            if (membershipId is { } revokeMembershipId)
            {
                await refreshTokenService.RevokeAllForMembershipAsync(revokeMembershipId, cancellationToken);
            }
            await auditLogger.RecordAsync(AuditEvent.Create(
                timeProvider.GetUtcNow(),
                "staff.refresh",
                "denied",
                actorId: staff.Id,
                actorRole: FormatRoles(roles.Length > 0 ? roles : rotation.RolesSnapshot),
                facilityId: membership?.FacilityId ?? rotation.FacilityIdSnapshot,
                details: "Staff role or facility changed; refresh tokens revoked."), cancellationToken);

            return Unauthorized();
        }

        var facility = await facilityDirectory.GetAsync(membership.FacilityId, cancellationToken);
        if (facility is null ||
            !string.Equals(facility.Status, "Verified", StringComparison.Ordinal) ||
            !string.Equals(facility.Name, rotation.FacilityNameSnapshot, StringComparison.Ordinal) ||
            !string.Equals(facility.Type, rotation.FacilityTypeSnapshot, StringComparison.Ordinal))
        {
            await refreshTokenService.RevokeAllForMembershipAsync(membership.Id, cancellationToken);
            await auditLogger.RecordAsync(AuditEvent.Create(
                timeProvider.GetUtcNow(),
                "staff.refresh",
                "denied",
                actorId: staff.Id,
                actorRole: FormatRoles(roles),
                facilityId: membership.FacilityId,
                details: "Staff facility metadata changed; refresh tokens revoked."), cancellationToken);
            return Unauthorized();
        }

        var token = tokenService.CreateStaffToken(
            staff,
            membership,
            rotation.RefreshToken.IssuedAt,
            facility.Name,
            facility.Type);
        await auditLogger.RecordAsync(AuditEvent.Create(
            timeProvider.GetUtcNow(),
            "staff.refresh",
            rotation.IsGraceReplay ? "grace-replay" : "rotated",
            actorId: staff.Id,
            actorRole: FormatRoles(roles),
            facilityId: membership.FacilityId,
            details: rotation.IsGraceReplay ? "Grace window returned the previously rotated pair." : null),
            cancellationToken);

        return Ok(new AuthTokenResponseDTO
        {
            AccessToken = token.AccessToken,
            TokenType = "Bearer",
            ExpiresAt = token.ExpiresAt,
            Role = roles[0],
            Roles = roles,
            FacilityId = membership.FacilityId,
            FacilityName = facility.Name,
            FacilityType = facility.Type,
            FullName = staff.FullName,
            PhoneNumber = staff.PhoneNumber,
            RefreshToken = rotation.RefreshToken.Token,
            RefreshTokenExpiresAt = rotation.RefreshToken.ExpiresAt
        });
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(
        [FromBody] StaffRefreshDTO dto,
        CancellationToken cancellationToken)
    {
        if (dto is null || string.IsNullOrWhiteSpace(dto.RefreshToken))
        {
            return NoContent();
        }

        var revoked = await refreshTokenService.RevokeSessionAsync(dto.RefreshToken, cancellationToken);
        if (revoked is not null)
        {
            await auditLogger.RecordAsync(AuditEvent.Create(
                timeProvider.GetUtcNow(),
                "staff.logout",
                "revoked",
                actorId: revoked.StaffUserId,
                actorRole: FormatRoles(revoked.RolesSnapshot),
                facilityId: revoked.FacilityIdSnapshot), cancellationToken);
        }

        return NoContent();
    }

    [HttpPost("invite/accept")]
    [AllowAnonymous]
    public async Task<IActionResult> AcceptInvite(
        [FromBody] StaffInviteAcceptDTO dto,
        CancellationToken cancellationToken)
    {
        var staff = await staffUserStore.FindByPhoneAsync(dto.PhoneNumber, cancellationToken);
        var now = timeProvider.GetUtcNow();
        if (staff is null ||
            !staff.IsActive ||
            staff.InviteConsumedAt is not null ||
            staff.InviteExpiresAt is null ||
            staff.InviteExpiresAt <= now ||
            !StaffOnboarding.VerifySecret(dto.InviteCode, staff.InviteCodeHash) ||
            !HasVerifiedActiveMembership(staff))
        {
            await auditLogger.RecordAsync(AuditEvent.Create(
                now,
                "staff.invite",
                "denied",
                actorId: staff?.Id,
                actorRole: FormatAccountRoles(staff),
                details: "Invalid or expired invite."), cancellationToken);
            return Problem(
                title: "Invite is invalid or expired.",
                detail: "Request a new staff invite or use the temporary-password fallback.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        staff.PasswordHash = passwordHasher.Hash(dto.NewPassword);
        staff.MustChangePassword = false;
        staff.TemporaryPasswordExpiresAt = null;
        staff.InviteCodeHash = null;
        staff.InviteExpiresAt = null;
        staff.InviteConsumedAt = now;
        await staffUserStore.UpdateAsync(staff, cancellationToken);
        await refreshTokenService.RevokeAllForStaffAsync(staff.Id, cancellationToken);
        await auditLogger.RecordAsync(AuditEvent.Create(
            now,
            "staff.invite",
            "accepted",
            actorId: staff.Id,
            actorRole: FormatAccountRoles(staff),
            details: "Staff set their own password; two-step login is required."), cancellationToken);

        return NoContent();
    }

    [HttpPost("temporary-password/change")]
    [AllowAnonymous]
    public async Task<IActionResult> ChangeTemporaryPassword(
        [FromBody] TemporaryPasswordChangeDTO dto,
        CancellationToken cancellationToken)
    {
        var staff = await staffUserStore.FindByPhoneAsync(dto.PhoneNumber, cancellationToken);
        var now = timeProvider.GetUtcNow();
        var temporaryPasswordValid = staff is not null &&
            passwordHasher.Verify(dto.TemporaryPassword, staff.PasswordHash);
        if (staff is null ||
            !staff.IsActive ||
            !temporaryPasswordValid ||
            !staff.MustChangePassword ||
            staff.TemporaryPasswordExpiresAt is null ||
            staff.TemporaryPasswordExpiresAt <= now)
        {
            await auditLogger.RecordAsync(AuditEvent.Create(
                now,
                "staff.temporary-password",
                "denied",
                actorId: staff?.Id,
                actorRole: FormatAccountRoles(staff),
                details: "Invalid or expired temporary password."), cancellationToken);
            return Unauthorized();
        }

        staff.PasswordHash = passwordHasher.Hash(dto.NewPassword);
        staff.MustChangePassword = false;
        staff.TemporaryPasswordExpiresAt = null;
        staff.InviteCodeHash = null;
        staff.InviteExpiresAt = null;
        await staffUserStore.UpdateAsync(staff, cancellationToken);
        await refreshTokenService.RevokeAllForStaffAsync(staff.Id, cancellationToken);
        await auditLogger.RecordAsync(AuditEvent.Create(
            now,
            "staff.temporary-password",
            "changed",
            actorId: staff.Id,
            actorRole: FormatAccountRoles(staff),
            details: "Single-use temporary password replaced; two-step login is now required."), cancellationToken);

        return NoContent();
    }

    [HttpPost("password-reset")]
    [AllowAnonymous]
    public async Task<IActionResult> RequestPasswordReset(
        [FromBody] PasswordResetRequestDTO dto,
        CancellationToken cancellationToken)
    {
        var staff = await staffUserStore.FindByPhoneAsync(dto.PhoneNumber, cancellationToken);
        if (staff is null || !staff.IsActive || !HasVerifiedActiveMembership(staff))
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
            actorRole: FormatAccountRoles(staff)), cancellationToken);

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

        if (verification.SubjectId is not { } staffId)
        {
            return Unauthorized();
        }

        var staff = await staffUserStore.GetAsync(staffId, cancellationToken);
        if (staff is null || !staff.IsActive || !HasVerifiedActiveMembership(staff))
        {
            return Unauthorized();
        }

        staff.PasswordHash = passwordHasher.Hash(dto.NewPassword);
        staff.MustChangePassword = false;
        staff.TemporaryPasswordExpiresAt = null;
        staff.InviteCodeHash = null;
        staff.InviteExpiresAt = null;
        await staffUserStore.UpdateAsync(staff, cancellationToken);
        await refreshTokenService.RevokeAllForStaffAsync(staff.Id, cancellationToken);
        await auditLogger.RecordAsync(AuditEvent.Create(
            timeProvider.GetUtcNow(),
            "staff.password-reset",
            "completed",
            actorId: staff.Id,
            actorRole: FormatAccountRoles(staff)), cancellationToken);

        return NoContent();
    }

    private static bool HasVerifiedActiveMembership(StaffUser staff) =>
        staff.ActiveMemberships.Any(membership =>
            membership.Roles.Count > 0 &&
            AuthorizationRoles.NormalizeStaffRoles(membership.Roles).Length > 0);

    private async Task<List<EligibleMembership>> GetEligibleMembershipsAsync(
        StaffUser staff,
        CancellationToken cancellationToken)
    {
        var eligible = new List<EligibleMembership>();
        foreach (var membership in staff.ActiveMemberships)
        {
            var roles = AuthorizationRoles.NormalizeStaffRoles(membership.Roles);
            if (roles.Length == 0)
            {
                continue;
            }

            var facility = await facilityDirectory.GetAsync(membership.FacilityId, cancellationToken);
            if (facility is null || !string.Equals(facility.Status, "Verified", StringComparison.Ordinal))
            {
                continue;
            }

            eligible.Add(new EligibleMembership(membership, roles, facility));
        }

        return eligible;
    }

    private static string? FormatAccountRoles(StaffUser? staff) =>
        staff is null
            ? null
            : FormatRoles(staff.Memberships.SelectMany(membership => membership.Roles));

    private static string FormatRoles(IEnumerable<string>? roles) =>
        AuthorizationRoles.FormatRoleSnapshot(roles);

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

    private sealed record EligibleMembership(
        StaffFacilityMembership Membership,
        string[] Roles,
        FacilitySummary Facility);
}
