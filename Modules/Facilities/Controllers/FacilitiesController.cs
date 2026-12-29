using FydaHealth.Api.Modules.Facilities.DTOs;
using FydaHealth.Api.Modules.Facilities.Services;
using Microsoft.AspNetCore.Mvc;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;

namespace FydaHealth.Api.Modules.Facilities.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/facilities")]
public class FacilitiesController(IFacilityService facilityService) : ControllerBase
{
    /// <summary>Register a new facility. Starts as Pending. (Public)</summary>
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(typeof(FacilityDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<FacilityDto>> Register(
        [FromBody] CreateFacilityRequest request,
        CancellationToken cancellationToken)
    {
        var (facility, error) = await facilityService.RegisterFacilityAsync(request, cancellationToken);

        if (error == "DUPLICATE_LICENSE")
            return BadRequest(new { message = "A facility with this license number already exists." });

        return CreatedAtAction(nameof(Register), new { id = facility!.FacilityId }, facility);
    }

    /// <summary>Super Admin: list all facilities.</summary>
    [HttpGet]
    [Authorize(Roles = AuthorizationRoles.Admin)]
    [ProducesResponseType(typeof(IReadOnlyList<FacilityDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FacilityDto>>> GetAll(CancellationToken cancellationToken)
    {
        var facilities = await facilityService.GetAllFacilitiesAsync(cancellationToken);
        return Ok(facilities);
    }

    /// <summary>Super Admin approves a pending facility.</summary>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = AuthorizationRoles.Admin)]
    [ProducesResponseType(typeof(FacilityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FacilityDto>> Approve(Guid id, CancellationToken cancellationToken)
    {
        var (facility, error) = await facilityService.ApproveFacilityAsync(id, cancellationToken);

        return error switch
        {
            "NOT_FOUND" => NotFound(new { message = "Facility not found." }),
            "ALREADY_VERIFIED" => BadRequest(new { message = "Facility is already verified." }),
            _ => Ok(facility)
        };
    }

    /// <summary>Super Admin rejects a pending facility with a reason.</summary>
    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = AuthorizationRoles.Admin)]
    [ProducesResponseType(typeof(FacilityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FacilityDto>> Reject(
        Guid id,
        [FromBody] RejectFacilityRequest request,
        CancellationToken cancellationToken)
    {
        var (facility, error) = await facilityService.RejectFacilityAsync(id, request.Reason, cancellationToken);

        return error switch
        {
            "NOT_FOUND" => NotFound(new { message = "Facility not found." }),
            "ALREADY_VERIFIED" => BadRequest(new { message = "Cannot reject an already verified facility." }),
            _ => Ok(facility)
        };
    }

    /// <summary>Super Admin suspends a verified facility.</summary>
    [HttpPost("{id:guid}/suspend")]
    [Authorize(Roles = AuthorizationRoles.Admin)]
    [ProducesResponseType(typeof(FacilityDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FacilityDto>> Suspend(Guid id, CancellationToken cancellationToken)
    {
        var (facility, error) = await facilityService.SuspendFacilityAsync(id, cancellationToken);

        return error switch
        {
            "NOT_FOUND" => NotFound(new { message = "Facility not found." }),
            "NOT_VERIFIED" => BadRequest(new { message = "Only verified facilities can be suspended." }),
            _ => Ok(facility)
        };
    }

    /// <summary>Super Admin reinstates a suspended facility.</summary>
    [HttpPost("{id:guid}/reinstate")]
    [Authorize(Roles = AuthorizationRoles.Admin)]
    [ProducesResponseType(typeof(FacilityDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FacilityDto>> Reinstate(Guid id, CancellationToken cancellationToken)
    {
        var (facility, error) = await facilityService.ReinstateFacilityAsync(id, cancellationToken);

        return error switch
        {
            "NOT_FOUND" => NotFound(new { message = "Facility not found." }),
            "NOT_SUSPENDED" => BadRequest(new { message = "Only suspended facilities can be reinstated." }),
            _ => Ok(facility)
        };
    }
}