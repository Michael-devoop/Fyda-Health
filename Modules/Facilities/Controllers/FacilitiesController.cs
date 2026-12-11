using FydaHealth.Api.Modules.Facilities.DTOs;
using FydaHealth.Api.Modules.Facilities.Services;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.Facilities.Controllers;

[ApiController]
[Route("api/v1/facilities")] // Notice the /v1/ as per the new API docs!
public class FacilitiesController(IFacilityService facilityService) : ControllerBase
{
    /// <summary>
    /// Register a new facility. Starts as Pending.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(FacilityDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<FacilityDto>> Register(
        [FromBody] CreateFacilityRequest request, 
        CancellationToken cancellationToken)
    {
        var (facility, error) = await facilityService.RegisterFacilityAsync(request, cancellationToken);

        if (error == "DUPLICATE_LICENSE")
        {
            return BadRequest(new { message = "A facility with this license number already exists." });
        }

        return CreatedAtAction(nameof(Register), new { id = facility!.FacilityId }, facility);
    }
        /// <summary>
    /// Super Admin approves a pending facility.
    /// </summary>
    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(typeof(FacilityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FacilityDto>> Approve(Guid id, CancellationToken cancellationToken)
    {
        // TODO: Add [Authorize(Roles = "SuperAdmin")] when Dev 1 finishes Auth
        var (facility, error) = await facilityService.ApproveFacilityAsync(id, cancellationToken);

        return error switch
        {
            "NOT_FOUND" => NotFound(new { message = "Facility not found." }),
            "ALREADY_VERIFIED" => BadRequest(new { message = "Facility is already verified." }),
            _ => Ok(facility)
        };
    }

    /// <summary>
    /// Super Admin rejects a pending facility with a reason.
    /// </summary>
    [HttpPost("{id:guid}/reject")]
    [ProducesResponseType(typeof(FacilityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FacilityDto>> Reject(Guid id, [FromBody] RejectFacilityRequest request, CancellationToken cancellationToken)
    {
        var (facility, error) = await facilityService.RejectFacilityAsync(id, request.Reason, cancellationToken);

        return error switch
        {
            "NOT_FOUND" => NotFound(new { message = "Facility not found." }),
            "ALREADY_VERIFIED" => BadRequest(new { message = "Cannot reject an already verified facility." }),
            _ => Ok(facility)
        };
    }

    /// <summary>
    /// Super Admin suspends or reinstates a facility.
    /// </summary>
    [HttpPost("{id:guid}/suspend")]
    [HttpPost("{id:guid}/reinstate")]
    [ProducesResponseType(typeof(FacilityDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FacilityDto>> ChangeStatus(Guid id, [FromQuery] string status, CancellationToken cancellationToken)
    {
        // Because we have two routes pointing here, we determine status by URL or query
        // Swagger will show 'status' as a parameter. Use "Suspended" or "Verified".
        var (facility, error) = await facilityService.ChangeFacilityStatusAsync(id, status, cancellationToken);

        return error switch
        {
            "NOT_FOUND" => NotFound(new { message = "Facility not found." }),
            "INVALID_STATUS" => BadRequest(new { message = "Status must be 'Suspended' or 'Verified'." }),
            _ => Ok(facility)
        };
    }
}