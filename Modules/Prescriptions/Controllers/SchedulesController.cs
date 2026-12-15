using FaydaHealth.Prescriptions.Services;
using FaydaHealth.Prescriptions.Models;
using FaydaHealth.Prescriptions.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FaydaHealth.Prescriptions.Controllers;

/// <summary>
/// PRESCRIPTION MODULE — dose schedules (FR-605): the pharmacist's (or doctor's)
/// counselling entry that forms the patient's centralized drug-taking history.
///   PUT /api/v1/prescription-items/{itemId}/schedule — Pharmacist, Doctor, consent (FR-605)
/// </summary>
[ApiController]
[Authorize]
public class SchedulesController(IMedicationScheduleService schedules) : ControllerBase
{
    private string Ip => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    /// <summary>FR-605 dose schedule: times per day, gap between doses, duration, food
    /// instructions. PUT = upsert: the previous active schedule of the item is superseded
    /// (kept for history), the new one is returned. 409 on a cancelled prescription.</summary>
    [HttpPut("api/v1/prescription-items/{itemId:guid}/schedule")]
    [Authorize(Policy = PrescriptionPermissions.ScheduleWrite)]
    [ProducesResponseType(typeof(ScheduleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ScheduleDto>> PutSchedule(
        Guid itemId, [FromBody] PutScheduleRequest request) =>
        Ok(await schedules.PutAsync(itemId, request, Ip));
}
