using FydaHealth.Api.Modules.Staff.DTOs;
using FydaHealth.Api.Modules.Staff.Services;
using Microsoft.AspNetCore.Mvc;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;

namespace FydaHealth.Api.Modules.Staff.Controllers;

[ApiController]
[Route("api/v1")]
public class StaffController(IStaffService staffService) : ControllerBase
{
    /// <summary>Facility Admin adds a new staff member.</summary>
    [HttpPost("facilities/{facilityId:guid}/staff")]
    [Authorize(Roles = $"{AuthorizationRoles.FacilityAdmin},{AuthorizationRoles.Admin}")]
    [ProducesResponseType(typeof(StaffDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<StaffDto>> AddStaff(Guid facilityId, [FromBody] CreateStaffRequest request, CancellationToken cancellationToken)
    {
        var (staff, error) = await staffService.AddStaffAsync(facilityId, request, cancellationToken);

        return error switch
        {
            "FACILITY_NOT_FOUND" => NotFound(new { message = "Facility not found." }),
            "FACILITY_NOT_VERIFIED" => BadRequest(new { message = "Cannot add staff to an unverified facility." }),
            "DUPLICATE_LICENSE" => BadRequest(new { message = "This license number is already registered." }),
            _ => StatusCode(201, staff)
        };
    }

    /// <summary>Get all staff for a facility, optionally filtered by status.</summary>
    [HttpGet("facilities/{facilityId:guid}/staff")]
    [Authorize(Roles = $"{AuthorizationRoles.FacilityAdmin},{AuthorizationRoles.Admin}")]
    [ProducesResponseType(typeof(IReadOnlyList<StaffDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StaffDto>>> GetStaff(Guid facilityId, [FromQuery] string? status, CancellationToken cancellationToken)
    {
        var staff = await staffService.GetStaffByFacilityAsync(facilityId, status, cancellationToken);
        return Ok(staff);
    }

    /// <summary>Super Admin verifies (approves/rejects) a staff member.</summary>
    [HttpPost("staff/{staffId:guid}/verify")]
    [Authorize(Roles = AuthorizationRoles.Admin)]
    [ProducesResponseType(typeof(StaffDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StaffDto>> VerifyStaff(Guid staffId, [FromBody] VerifyStaffRequest request, CancellationToken cancellationToken)
    {
        var (staff, error) = await staffService.VerifyStaffAsync(staffId, request, cancellationToken);

        return error switch
        {
            "NOT_FOUND" => NotFound(new { message = "Staff member not found." }),
            "ALREADY_ACTIVE" => BadRequest(new { message = "Staff member is already active." }),
            _ => Ok(staff)
        };
    }

    /// <summary>Get a single staff member by ID.</summary>
    [HttpGet("staff/{staffId:guid}")]
    [Authorize(Roles = $"{AuthorizationRoles.FacilityAdmin},{AuthorizationRoles.Admin}")]
    [ProducesResponseType(typeof(StaffDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StaffDto>> GetStaffById(Guid staffId, CancellationToken cancellationToken)
    {
        var staff = await staffService.GetStaffByIdAsync(staffId, cancellationToken);
        if (staff == null) return NotFound(new { message = "Staff member not found." });
        return Ok(staff);
    }

    /// <summary>Facility Admin updates staff profile details.</summary>
    [HttpPut("staff/{staffId:guid}")]
    [Authorize(Roles = $"{AuthorizationRoles.FacilityAdmin},{AuthorizationRoles.Admin}")]
    [ProducesResponseType(typeof(StaffDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StaffDto>> UpdateStaff(Guid staffId, [FromBody] UpdateStaffRequest request, CancellationToken cancellationToken)
    {
        var (staff, error) = await staffService.UpdateStaffAsync(staffId, request, cancellationToken);
        if (error == "NOT_FOUND") return NotFound(new { message = "Staff member not found." });
        return Ok(staff);
    }

    /// <summary>Update a staff member's role (FR-305).</summary>
    [HttpPut("staff/{staffId:guid}/roles")]
    [Authorize(Roles = $"{AuthorizationRoles.FacilityAdmin},{AuthorizationRoles.Admin}")]
    [ProducesResponseType(typeof(StaffDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StaffDto>> UpdateStaffRoles(Guid staffId, [FromBody] UpdateStaffRolesRequest request, CancellationToken cancellationToken)
    {
        var (staff, error) = await staffService.UpdateStaffRolesAsync(staffId, request, cancellationToken);
        return error switch
        {
            "NOT_FOUND" => NotFound(new { message = "Staff member not found." }),
            "INVALID_ROLE" => BadRequest(new { message = "Invalid role specified." }),
            _ => Ok(staff)
        };
    }

    /// <summary>Deactivate a staff member without deleting their records (FR-306).</summary>
    [HttpPost("staff/{staffId:guid}/deactivate")]
    [Authorize(Roles = $"{AuthorizationRoles.FacilityAdmin},{AuthorizationRoles.Admin}")]
    [ProducesResponseType(typeof(StaffDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StaffDto>> DeactivateStaff(Guid staffId, CancellationToken cancellationToken)
    {
        var (staff, error) = await staffService.DeactivateStaffAsync(staffId, cancellationToken);
        return error switch
        {
            "NOT_FOUND" => NotFound(new { message = "Staff member not found." }),
            "ALREADY_DEACTIVATED" => BadRequest(new { message = "Staff member is already suspended." }),
            _ => Ok(staff)
        };
    }
}