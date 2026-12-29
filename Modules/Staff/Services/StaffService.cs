using FydaHealth.Api.Modules.Facilities.Services;
using FydaHealth.Api.Modules.Staff.DTOs;
using FaydHealth.Api.Modules.IdentityConsent.DTOs;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Authorization;
using FaydHealth.Api.Shared.Notifications;

namespace FydaHealth.Api.Modules.Staff.Services;

/// <summary>
/// Staff administration backed by the canonical identity staff account and its
/// facility-scoped memberships. The legacy core.staff_members table is no longer read or
/// written by this service.
/// </summary>
public class StaffService(
    IStaffUserStore staffUserStore,
    IStaffRefreshTokenService refreshTokenService,
    IFacilityDirectory facilityDirectory,
    INotificationSender notificationSender,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider,
    IConfiguration? configuration = null) : IStaffService
{
    // When set, staff are active as soon as a facility administrator adds them.
    private bool AutoApprove => configuration?.GetValue("Staff:AutoApprove", false) ?? false;

    public async Task<(StaffDto? Staff, string? Error)> AddStaffAsync(
        Guid facilityId,
        CreateStaffRequest request,
        CancellationToken cancellationToken = default)
    {
        var facility = await facilityDirectory.GetAsync(facilityId, cancellationToken);
        if (facility is null) return (null, "FACILITY_NOT_FOUND");
        if (!string.Equals(facility.Status, "Verified", StringComparison.Ordinal))
            return (null, "FACILITY_NOT_VERIFIED");

        var rawRoles = request.Roles is { Count: > 0 }
            ? request.Roles
            : string.IsNullOrWhiteSpace(request.Role) ? [] : [request.Role];
        if (!TryNormalizeRoles(rawRoles, out var roles)) return (null, "INVALID_ROLE");

        var fullName = request.FullName?.Trim() ?? string.Empty;
        if (fullName.Length == 0) return (null, "INVALID_FULL_NAME");

        var phone = request.ContactPhone?.Trim() ?? string.Empty;
        var normalizedPhone = IdentityNormalization.NormalizePhone(phone);
        if (normalizedPhone.Length < 7) return (null, "INVALID_PHONE");

        var license = request.LicenseNumber?.Trim() ?? string.Empty;
        if (license.Length == 0) return (null, "INVALID_LICENSE");

        var allStaff = await staffUserStore.ListAsync(cancellationToken);
        if (allStaff.Any(staff =>
                !string.Equals(staff.NormalizedPhone, normalizedPhone, StringComparison.Ordinal) &&
                string.Equals(staff.LicenseNumber, license, StringComparison.OrdinalIgnoreCase)))
        {
            return (null, "DUPLICATE_LICENSE");
        }

        var existing = await staffUserStore.FindByPhoneAsync(phone, cancellationToken);
        var now = timeProvider.GetUtcNow();
        if (existing is not null)
        {
            if (!existing.IsActive) return (null, "STAFF_INACTIVE");
            if (existing.Memberships.Any(membership => membership.FacilityId == facilityId))
            {
                return (null, "DUPLICATE_STAFF");
            }

            var membership = new StaffFacilityMembership
            {
                StaffUserId = existing.Id,
                FacilityId = facilityId,
                Roles = roles.ToList(),
                Status = StaffMembershipStatuses.PendingVerification,
                CreatedAt = now
            };
            existing.Memberships.Add(membership);
            existing.LicenseNumber ??= license;
            existing.Specialty ??= request.Specialty?.Trim();
            existing.ContactEmail ??= request.ContactEmail?.Trim();
            await staffUserStore.UpdateAsync(existing, cancellationToken);
            if (AutoApprove)
            {
                return await VerifyStaffAsync(
                    existing.Id,
                    new VerifyStaffRequest { IsApproved = true, FacilityId = facilityId },
                    null,
                    cancellationToken);
            }
            return (MapToDto(existing, membership), null);
        }

        var staff = new StaffUser
        {
            FullName = fullName,
            PhoneNumber = phone,
            PasswordHash = string.Empty,
            IsActive = true,
            LicenseNumber = license,
            Specialty = request.Specialty?.Trim(),
            ContactEmail = request.ContactEmail?.Trim(),
            Memberships =
            [
                new StaffFacilityMembership
                {
                    StaffUserId = Guid.Empty,
                    FacilityId = facilityId,
                    Roles = roles.ToList(),
                    Status = StaffMembershipStatuses.PendingVerification,
                    CreatedAt = now
                }
            ]
        };
        foreach (var membership in staff.Memberships)
        {
            membership.StaffUserId = staff.Id;
        }

        await staffUserStore.AddAsync(staff, cancellationToken);
        if (AutoApprove)
        {
            // Approving activates the membership and texts the invitation code.
            return await VerifyStaffAsync(
                staff.Id,
                new VerifyStaffRequest { IsApproved = true, FacilityId = facilityId },
                null,
                cancellationToken);
        }
        return (MapToDto(staff, staff.Memberships[0]), null);
    }

    public async Task<IReadOnlyList<StaffDto>> GetStaffByFacilityAsync(
        Guid facilityId,
        string? status,
        CancellationToken cancellationToken = default)
    {
        var staff = await staffUserStore.ListAsync(cancellationToken);
        var normalizedStatus = status?.Trim();
        return staff
            .SelectMany(user => user.Memberships
                .Where(membership => membership.FacilityId == facilityId)
                .Select(membership => MapToDto(user, membership)))
            .Where(dto => string.IsNullOrWhiteSpace(normalizedStatus) ||
                string.Equals(dto.Status, normalizedStatus, StringComparison.OrdinalIgnoreCase) ||
                (string.Equals(
                    StaffMembershipStatuses.PendingVerification,
                    normalizedStatus,
                    StringComparison.OrdinalIgnoreCase) && dto.Status == "Inactive"))
            .OrderBy(dto => dto.FullName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<(StaffDto? Staff, string? Error)> VerifyStaffAsync(
        Guid staffId,
        VerifyStaffRequest request,
        Guid? verifiedBy = null,
        CancellationToken cancellationToken = default)
    {
        var staff = await staffUserStore.GetAsync(staffId, cancellationToken);
        if (staff is null) return (null, "NOT_FOUND");

        StaffFacilityMembership? membership;
        if (request.FacilityId is { } facilityId)
        {
            membership = staff.FindMembership(facilityId);
            if (membership is null) return (null, "NOT_IN_FACILITY");
        }
        else
        {
            var pending = staff.Memberships
                .Where(item => string.Equals(
                    item.Status,
                    StaffMembershipStatuses.PendingVerification,
                    StringComparison.Ordinal))
                .ToList();
            if (pending.Count > 1) return (null, "FACILITY_REQUIRED");
            if (pending.Count == 1)
            {
                membership = pending[0];
            }
            else if (staff.Memberships.Any(item => string.Equals(
                         item.Status,
                         StaffMembershipStatuses.Active,
                         StringComparison.Ordinal)))
            {
                return (null, "ALREADY_ACTIVE");
            }
            else if (staff.Memberships.Count == 1)
            {
                membership = staff.Memberships[0];
            }
            else
            {
                return (null, "INVALID_STATUS");
            }
        }

        if (string.Equals(membership.Status, StaffMembershipStatuses.Active, StringComparison.Ordinal))
            return (null, "ALREADY_ACTIVE");
        if (!string.Equals(membership.Status, StaffMembershipStatuses.PendingVerification, StringComparison.Ordinal))
            return (null, "INVALID_STATUS");

        var now = timeProvider.GetUtcNow();
        string? invitationCode = null;
        if (request.IsApproved)
        {
            membership.Status = StaffMembershipStatuses.Active;
            membership.VerifiedAt = now;
            membership.VerifiedBy = verifiedBy;
            membership.RejectedAt = null;
            membership.RejectionReason = null;

            var needsInvitation = string.IsNullOrWhiteSpace(staff.PasswordHash) &&
                staff.InviteConsumedAt is null;
            if (needsInvitation)
            {
                invitationCode = StaffOnboarding.GenerateInviteCode();
                staff.InviteCodeHash = StaffOnboarding.HashSecret(invitationCode);
                staff.InviteExpiresAt = now.Add(StaffOnboarding.InviteLifetime);
                staff.InviteConsumedAt = null;
                staff.MustChangePassword = false;
                staff.TemporaryPasswordExpiresAt = null;
            }
        }
        else
        {
            membership.Status = StaffMembershipStatuses.Rejected;
            membership.RejectedAt = now;
            membership.RejectionReason = string.IsNullOrWhiteSpace(request.RejectionReason)
                ? null
                : request.RejectionReason.Trim();
        }

        await staffUserStore.UpdateAsync(staff, cancellationToken);
        await refreshTokenService.RevokeAllForMembershipAsync(membership.Id, cancellationToken);

        var dto = MapToDto(staff, membership);
        if (invitationCode is not null)
        {
            // The approval is already saved, so a failed SMS is reported rather than thrown.
            dto.InvitationSmsFailed = !await TrySendInviteAsync(staff, invitationCode, cancellationToken);
        }

        return (dto, null);
    }

    public async Task<(StaffDto? Staff, string? Error)> ResendInvitationAsync(
        Guid staffId,
        Guid? facilityId,
        CancellationToken cancellationToken = default)
    {
        var staff = await staffUserStore.GetAsync(staffId, cancellationToken);
        if (staff is null) return (null, "NOT_FOUND");

        StaffFacilityMembership? membership;
        if (facilityId is { } requested)
        {
            membership = staff.FindMembership(requested);
            if (membership is null) return (null, "NOT_IN_FACILITY");
        }
        else
        {
            if (staff.Memberships.Count != 1) return (null, "FACILITY_REQUIRED");
            membership = staff.Memberships[0];
        }

        if (!staff.IsActive) return (null, "STAFF_INACTIVE");
        if (!string.Equals(membership.Status, StaffMembershipStatuses.Active, StringComparison.Ordinal))
            return (null, "INVITE_NOT_APPROVED");
        if (!string.IsNullOrWhiteSpace(staff.PasswordHash)) return (null, "ALREADY_ONBOARDED");

        var invitationCode = StaffOnboarding.GenerateInviteCode();
        staff.InviteCodeHash = StaffOnboarding.HashSecret(invitationCode);
        staff.InviteExpiresAt = timeProvider.GetUtcNow().Add(StaffOnboarding.InviteLifetime);
        staff.InviteConsumedAt = null;
        await staffUserStore.UpdateAsync(staff, cancellationToken);

        return await TrySendInviteAsync(staff, invitationCode, cancellationToken)
            ? (MapToDto(staff, membership), null)
            : (null, "SMS_FAILED");
    }

    private async Task<bool> TrySendInviteAsync(
        StaffUser staff,
        string invitationCode,
        CancellationToken cancellationToken)
    {
        try
        {
            await notificationSender.SendStaffInviteAsync(
                staff.PhoneNumber,
                invitationCode,
                staff.InviteExpiresAt!.Value,
                cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex is HttpRequestException ||
                                   (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return false;
        }
    }

    public async Task<(StaffDto? Staff, string? Error)> GetStaffByIdAsync(
        Guid staffId,
        Guid? facilityId = null,
        CancellationToken cancellationToken = default)
    {
        var staff = await staffUserStore.GetAsync(staffId, cancellationToken);
        if (staff is null) return (null, "NOT_FOUND");
        if (!TryResolveMembership(staff, facilityId, out var membership, out var error))
            return (null, error);
        return (MapToDto(staff, membership!), null);
    }

    public async Task<(StaffDto? Staff, string? Error)> UpdateStaffAsync(
        Guid staffId,
        Guid? facilityId,
        UpdateStaffRequest request,
        CancellationToken cancellationToken = default)
    {
        var staff = await staffUserStore.GetAsync(staffId, cancellationToken);
        if (staff is null) return (null, "NOT_FOUND");
        if (!TryResolveMembership(staff, facilityId, out var membership, out var error))
            return (null, error);

        var fullName = request.FullName?.Trim() ?? string.Empty;
        if (fullName.Length == 0) return (null, "INVALID_FULL_NAME");

        var phone = request.ContactPhone?.Trim() ?? string.Empty;
        if (phone.Length > 0)
        {
            var normalizedPhone = IdentityNormalization.NormalizePhone(phone);
            if (normalizedPhone.Length < 7) return (null, "INVALID_PHONE");
            var existingWithPhone = await staffUserStore.FindByPhoneAsync(phone, cancellationToken);
            if (existingWithPhone is not null && existingWithPhone.Id != staff.Id)
                return (null, "DUPLICATE_PHONE");
            staff.PhoneNumber = phone;
            staff.NormalizedPhone = normalizedPhone;
        }

        staff.FullName = fullName;
        staff.Specialty = request.Specialty?.Trim();
        staff.ContactEmail = request.ContactEmail?.Trim();

        await staffUserStore.UpdateAsync(staff, cancellationToken);
        return (MapToDto(staff, membership!), null);
    }

    public async Task<(StaffDto? Staff, string? Error)> UpdateStaffRolesAsync(
        Guid staffId,
        Guid? facilityId,
        UpdateStaffRolesRequest request,
        bool callerIsAdmin,
        CancellationToken cancellationToken = default)
    {
        var staff = await staffUserStore.GetAsync(staffId, cancellationToken);
        if (staff is null) return (null, "NOT_FOUND");
        if (!TryResolveMembership(staff, facilityId, out var membership, out var error))
            return (null, error);

        var rawRoles = request.Roles is { Count: > 0 }
            ? request.Roles
            : string.IsNullOrWhiteSpace(request.Role) ? [] : [request.Role];
        if (!TryNormalizeRoles(rawRoles, out var roles)) return (null, "INVALID_ROLE");
        if (!callerIsAdmin &&
            (roles.Contains(AuthorizationRoles.Admin, StringComparer.Ordinal) ||
             membership!.Roles.Contains(AuthorizationRoles.Admin, StringComparer.Ordinal)))
        {
            return (null, "FORBIDDEN_ROLE");
        }

        membership!.Roles = roles.ToList();
        await staffUserStore.UpdateAsync(staff, cancellationToken);
        await refreshTokenService.RevokeAllForMembershipAsync(membership.Id, cancellationToken);
        return (MapToDto(staff, membership), null);
    }

    public async Task<(StaffDto? Staff, string? Error)> DeactivateStaffAsync(
        Guid staffId,
        Guid? facilityId,
        CancellationToken cancellationToken = default)
    {
        var staff = await staffUserStore.GetAsync(staffId, cancellationToken);
        if (staff is null) return (null, "NOT_FOUND");
        if (!TryResolveMembership(staff, facilityId, out var membership, out var error))
            return (null, error);
        if (string.Equals(membership!.Status, StaffMembershipStatuses.Suspended, StringComparison.Ordinal))
        {
            return (null, "ALREADY_DEACTIVATED");
        }

        membership.Status = StaffMembershipStatuses.Suspended;
        var hasOtherActiveMembership = staff.Memberships.Any(item =>
            item.Id != membership.Id &&
            string.Equals(item.Status, StaffMembershipStatuses.Active, StringComparison.Ordinal));
        if (!hasOtherActiveMembership)
        {
            staff.IsActive = false;
        }

        await staffUserStore.UpdateAsync(staff, cancellationToken);
        if (!staff.IsActive)
        {
            await refreshTokenService.RevokeAllForStaffAsync(staff.Id, cancellationToken);
        }
        else
        {
            await refreshTokenService.RevokeAllForMembershipAsync(membership.Id, cancellationToken);
        }

        return (MapToDto(staff, membership), null);
    }

    public async Task<(StaffDto? Staff, string? Error)> SuspendStaffAsync(
        Guid staffId,
        Guid? facilityId,
        CancellationToken cancellationToken = default)
    {
        var staff = await staffUserStore.GetAsync(staffId, cancellationToken);
        if (staff is null) return (null, "NOT_FOUND");
        if (!TryResolveMembership(staff, facilityId, out var membership, out var error))
            return (null, error);
        if (string.Equals(membership!.Status, StaffMembershipStatuses.Suspended, StringComparison.Ordinal))
            return (null, "ALREADY_SUSPENDED");

        membership.Status = StaffMembershipStatuses.Suspended;
        await staffUserStore.UpdateAsync(staff, cancellationToken);
        await refreshTokenService.RevokeAllForMembershipAsync(membership.Id, cancellationToken);
        return (MapToDto(staff, membership), null);
    }

    public async Task<(TemporaryPasswordResponseDTO? TemporaryPassword, string? Error)> IssueTemporaryPasswordAsync(
        Guid staffId,
        Guid? facilityId,
        CancellationToken cancellationToken = default)
    {
        var staff = await staffUserStore.GetAsync(staffId, cancellationToken);
        if (staff is null) return (null, "NOT_FOUND");
        if (!TryResolveMembership(staff, facilityId, out var membership, out var error))
            return (null, error);
        if (!staff.IsActive ||
            !string.Equals(membership!.Status, StaffMembershipStatuses.Active, StringComparison.Ordinal))
        {
            return (null, "MEMBERSHIP_NOT_ACTIVE");
        }

        var temporaryPassword = StaffOnboarding.GenerateTemporaryPassword();
        var expiresAt = timeProvider.GetUtcNow().Add(StaffOnboarding.TemporaryPasswordLifetime);
        staff.PasswordHash = passwordHasher.Hash(temporaryPassword);
        staff.MustChangePassword = true;
        staff.TemporaryPasswordExpiresAt = expiresAt;
        staff.InviteCodeHash = null;
        staff.InviteExpiresAt = null;

        await staffUserStore.UpdateAsync(staff, cancellationToken);
        await refreshTokenService.RevokeAllForStaffAsync(staff.Id, cancellationToken);
        return (new TemporaryPasswordResponseDTO
        {
            TemporaryPassword = temporaryPassword,
            ExpiresAt = expiresAt
        }, null);
    }

    private static bool TryResolveMembership(
        StaffUser staff,
        Guid? facilityId,
        out StaffFacilityMembership? membership,
        out string? error)
    {
        membership = null;
        error = null;
        if (facilityId is { } requestedFacility)
        {
            membership = staff.FindMembership(requestedFacility);
            if (membership is null)
            {
                error = "NOT_IN_FACILITY";
                return false;
            }

            return true;
        }

        if (staff.Memberships.Count == 0)
        {
            error = "NOT_IN_FACILITY";
            return false;
        }

        if (staff.Memberships.Count > 1)
        {
            error = "FACILITY_REQUIRED";
            return false;
        }

        membership = staff.Memberships[0];
        return true;
    }

    private static bool TryNormalizeRoles(IEnumerable<string>? rawRoles, out string[] roles)
    {
        roles = [];
        if (rawRoles is null) return false;
        var requested = rawRoles
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => role.Trim())
            .ToArray();
        if (requested.Length == 0) return false;
        if (requested.Any(role => !AuthorizationRoles.IsStaffRole(role))) return false;
        roles = AuthorizationRoles.NormalizeStaffRoles(requested);
        return roles.Length > 0;
    }

    private static StaffDto MapToDto(StaffUser staff, StaffFacilityMembership membership)
    {
        var roles = AuthorizationRoles.NormalizeStaffRoles(membership.Roles);
        return new StaffDto
        {
            StaffId = staff.Id,
            MembershipId = membership.Id,
            FacilityId = membership.FacilityId,
            FullName = staff.FullName,
            Role = roles.FirstOrDefault() ?? string.Empty,
            Roles = roles,
            LicenseNumber = staff.LicenseNumber ?? string.Empty,
            Status = MapStatus(staff, membership),
            Specialty = staff.Specialty,
            ContactPhone = staff.PhoneNumber,
            ContactEmail = staff.ContactEmail ?? string.Empty,
            InvitationPending = string.IsNullOrWhiteSpace(staff.PasswordHash) &&
                string.Equals(membership.Status, StaffMembershipStatuses.Active, StringComparison.Ordinal)
        };
    }

    private static string MapStatus(StaffUser staff, StaffFacilityMembership membership) =>
        membership.Status switch
        {
            StaffMembershipStatuses.PendingVerification => "Inactive",
            StaffMembershipStatuses.Active => staff.IsActive ? "Active" : "Suspended",
            StaffMembershipStatuses.Rejected => "Rejected",
            StaffMembershipStatuses.Suspended => "Suspended",
            _ => membership.Status
        };
}
