using FydaHealth.Api.Modules.Staff.DTOs;
using FydaHealth.Api.Modules.Staff.Services;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.Staff.Controllers;

[ApiController]
[Authorize]
[Route("api/v1")]
public class StaffController(IStaffService staffService) : ControllerBase
{
    /// <summary>Facility Admin adds a new staff member to a facility (or an existing account to another facility).</summary>
    [HttpPost("facilities/{facilityId:guid}/staff")]
    [Authorize(Roles = $"{AuthorizationRoles.FacilityAdmin},{AuthorizationRoles.Admin}")]
    [ProducesResponseType(typeof(StaffDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<StaffDto>> AddStaff(Guid facilityId, [FromBody] CreateStaffRequest request, CancellationToken cancellationToken)
    {
        if (!CanManageFacility(facilityId)) return Forbid();
        if (!IsAdmin && RequestContainsAdminRole(request.Roles, request.Role)) return Forbid();

        var (staff, error) = await staffService.AddStaffAsync(facilityId, request, cancellationToken);
        if (error is not null) return MapError(error);

        return StatusCode(StatusCodes.Status201Created, staff);
    }

    /// <summary>Get all staff for a facility, optionally filtered by status.</summary>
    [HttpGet("facilities/{facilityId:guid}/staff")]
    [Authorize(Roles = $"{AuthorizationRoles.FacilityAdmin},{AuthorizationRoles.Admin}")]
    [ProducesResponseType(typeof(IReadOnlyList<StaffDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StaffDto>>> GetStaff(Guid facilityId, [FromQuery] string? status, CancellationToken cancellationToken)
    {
        if (!CanManageFacility(facilityId)) return Forbid();
        var staff = await staffService.GetStaffByFacilityAsync(facilityId, status, cancellationToken);
        return Ok(staff);
    }

    /// <summary>Super Admin verifies (approves/rejects) a staff membership.</summary>
    [HttpPost("staff/{staffId:guid}/verify")]
    [Authorize(Roles = AuthorizationRoles.Admin)]
    [ProducesResponseType(typeof(StaffDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StaffDto>> VerifyStaff(Guid staffId, [FromBody] VerifyStaffRequest request, CancellationToken cancellationToken)
    {
        var (staff, error) = await staffService.VerifyStaffAsync(
            staffId,
            request,
            User.GetUserId(),
            cancellationToken);
        if (error is not null) return MapError(error);
        return Ok(staff);
    }

    /// <summary>Sends a new invitation code to approved staff who have not set a password.</summary>
    [HttpPost("staff/{staffId:guid}/invitation")]
    [Authorize(Roles = $"{AuthorizationRoles.FacilityAdmin},{AuthorizationRoles.Admin}")]
    [ProducesResponseType(typeof(StaffDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StaffDto>> ResendInvitation(
        Guid staffId,
        [FromQuery] Guid? facilityId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveFacilityScope(facilityId, out var scope)) return Forbid();
        var (staff, error) = await staffService.ResendInvitationAsync(staffId, scope, cancellationToken);
        if (error is not null) return MapError(error);
        return Ok(staff);
    }

    /// <summary>Get a single staff member by account ID. Facility Admins are scoped to their own facility.</summary>
    [HttpGet("staff/{staffId:guid}")]
    [Authorize(Roles = $"{AuthorizationRoles.FacilityAdmin},{AuthorizationRoles.Admin}")]
    [ProducesResponseType(typeof(StaffDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StaffDto>> GetStaffById(
        Guid staffId,
        [FromQuery] Guid? facilityId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveFacilityScope(facilityId, out var scope)) return Forbid();
        var (staff, error) = await staffService.GetStaffByIdAsync(staffId, scope, cancellationToken);
        if (error is not null) return MapError(error);
        return Ok(staff);
    }

    /// <summary>Facility Admin updates staff profile details for a facility membership.</summary>
    [HttpPut("staff/{staffId:guid}")]
    [Authorize(Roles = $"{AuthorizationRoles.FacilityAdmin},{AuthorizationRoles.Admin}")]
    [ProducesResponseType(typeof(StaffDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StaffDto>> UpdateStaff(
        Guid staffId,
        [FromBody] UpdateStaffRequest request,
        [FromQuery] Guid? facilityId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveFacilityScope(facilityId ?? request.FacilityId, out var scope)) return Forbid();
        var (staff, error) = await staffService.UpdateStaffAsync(staffId, scope, request, cancellationToken);
        if (error is not null) return MapError(error);
        return Ok(staff);
    }

    /// <summary>Update a staff member's facility-scoped role(s) (FR-305).</summary>
    [HttpPut("staff/{staffId:guid}/roles")]
    [Authorize(Roles = $"{AuthorizationRoles.FacilityAdmin},{AuthorizationRoles.Admin}")]
    [ProducesResponseType(typeof(StaffDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StaffDto>> UpdateStaffRoles(
        Guid staffId,
        [FromBody] UpdateStaffRolesRequest request,
        [FromQuery] Guid? facilityId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveFacilityScope(facilityId ?? request.FacilityId, out var scope)) return Forbid();
        var (staff, error) = await staffService.UpdateStaffRolesAsync(
            staffId,
            scope,
            request,
            IsAdmin,
            cancellationToken);
        if (error is not null) return MapError(error);
        return Ok(staff);
    }

    /// <summary>Deactivate a staff member without deleting their records (FR-306).</summary>
    [HttpPost("staff/{staffId:guid}/deactivate")]
    [Authorize(Roles = $"{AuthorizationRoles.FacilityAdmin},{AuthorizationRoles.Admin}")]
    [ProducesResponseType(typeof(StaffDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StaffDto>> DeactivateStaff(
        Guid staffId,
        [FromQuery] Guid? facilityId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveFacilityScope(facilityId, out var scope)) return Forbid();
        var (staff, error) = await staffService.DeactivateStaffAsync(staffId, scope, cancellationToken);
        if (error is not null) return MapError(error);
        return Ok(staff);
    }

    /// <summary>Suspend a staff membership at a facility; existing refresh tokens are revoked.</summary>
    [HttpPost("staff/{staffId:guid}/suspend")]
    [Authorize(Roles = $"{AuthorizationRoles.FacilityAdmin},{AuthorizationRoles.Admin}")]
    [ProducesResponseType(typeof(StaffDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StaffDto>> SuspendStaff(
        Guid staffId,
        [FromQuery] Guid? facilityId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveFacilityScope(facilityId, out var scope)) return Forbid();
        var (staff, error) = await staffService.SuspendStaffAsync(staffId, scope, cancellationToken);
        if (error is not null) return MapError(error);
        return Ok(staff);
    }

    /// <summary>
    /// Interim onboarding fallback: issue a single-use temporary password valid for 24 hours.
    /// It must be changed before login and is shown exactly once in this response.
    /// </summary>
    [HttpPost("staff/{staffId:guid}/temporary-password")]
    [Authorize(Roles = $"{AuthorizationRoles.FacilityAdmin},{AuthorizationRoles.Admin}")]
    [ProducesResponseType(typeof(FaydHealth.Api.Modules.IdentityConsent.DTOs.TemporaryPasswordResponseDTO), StatusCodes.Status200OK)]
    public async Task<ActionResult<FaydHealth.Api.Modules.IdentityConsent.DTOs.TemporaryPasswordResponseDTO>> IssueTemporaryPassword(
        Guid staffId,
        [FromQuery] Guid? facilityId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveFacilityScope(facilityId, out var scope)) return Forbid();
        var (temporaryPassword, error) = await staffService.IssueTemporaryPasswordAsync(staffId, scope, cancellationToken);
        if (error is not null) return MapError(error);
        return Ok(temporaryPassword);
    }

    private bool IsAdmin => User.IsInRole(AuthorizationRoles.Admin);

    private bool CanManageFacility(Guid facilityId)
    {
        if (IsAdmin) return true;
        var facilityIdClaim = User.GetFacilityId();
        return facilityIdClaim is { } claimed && claimed == facilityId;
    }

    private bool TryResolveFacilityScope(Guid? requestedFacilityId, out Guid? scope)
    {
        if (IsAdmin)
        {
            scope = requestedFacilityId;
            return true;
        }

        var facilityIdClaim = User.GetFacilityId();
        if (facilityIdClaim is null)
        {
            scope = null;
            return false;
        }

        if (requestedFacilityId is { } requested && requested != facilityIdClaim.Value)
        {
            scope = null;
            return false;
        }

        scope = facilityIdClaim;
        return true;
    }

    private static bool RequestContainsAdminRole(IReadOnlyList<string>? roles, string? role)
    {
        var values = roles is { Count: > 0 }
            ? roles
            : string.IsNullOrWhiteSpace(role) ? [] : [role];
        return values.Any(value => string.Equals(
            value?.Trim(),
            AuthorizationRoles.Admin,
            StringComparison.Ordinal));
    }

    private ActionResult MapError(string error) => error switch
    {
        "NOT_FOUND" => NotFound(new { message = "Staff member not found." }),
        "NOT_IN_FACILITY" => Forbid(),
        "FORBIDDEN_ROLE" => Forbid(),
        "FACILITY_REQUIRED" => BadRequest(new { message = "FacilityId is required when the staff account has multiple facility memberships." }),
        "FACILITY_NOT_FOUND" => NotFound(new { message = "Facility not found." }),
        "FACILITY_NOT_VERIFIED" => BadRequest(new { message = "Cannot add staff to an unverified facility." }),
        "DUPLICATE_LICENSE" => BadRequest(new { message = "This license number is already registered." }),
        "DUPLICATE_PHONE" => BadRequest(new { message = "This phone number is already registered." }),
        "DUPLICATE_STAFF" => BadRequest(new { message = "This staff member is already assigned to this facility." }),
        "STAFF_INACTIVE" => BadRequest(new { message = "The staff account is inactive." }),
        "INVALID_ROLE" => BadRequest(new { message = "Invalid role specified." }),
        "INVALID_PHONE" => BadRequest(new { message = "A valid contact phone number is required." }),
        "INVALID_FULL_NAME" => BadRequest(new { message = "Full name is required." }),
        "INVALID_LICENSE" => BadRequest(new { message = "License number is required." }),
        "ALREADY_ACTIVE" => BadRequest(new { message = "Staff member is already active." }),
        "ALREADY_DEACTIVATED" => BadRequest(new { message = "Staff member is already suspended." }),
        "ALREADY_SUSPENDED" => BadRequest(new { message = "Staff member is already suspended." }),
        "INVITE_NOT_APPROVED" => BadRequest(new { message = "Staff membership must be approved before sending an invitation." }),
        "ALREADY_ONBOARDED" => BadRequest(new { message = "This staff member has already set a password." }),
        "SMS_FAILED" => StatusCode(StatusCodes.Status502BadGateway, new { title = "We could not send the SMS code to this phone number." }),
        "INVALID_STATUS" => BadRequest(new { message = "Staff membership status cannot be verified." }),
        "MEMBERSHIP_NOT_ACTIVE" => BadRequest(new { message = "Staff membership must be active before issuing a temporary password." }),
        _ => BadRequest(new { message = "The staff request could not be completed." })
    };
}
