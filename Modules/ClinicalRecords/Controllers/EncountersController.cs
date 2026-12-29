using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.ClinicalRecords.Controllers;

[ApiController]
[Authorize(Roles = $"{AuthorizationRoles.Doctor},{AuthorizationRoles.Admin}")]
[Route("api/encounters")]
public sealed class EncountersController(IClinicalRecordsService service) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ApiResponse<EncounterDto>>> Create(CreateEncounterRequest request)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var encounter = await service.CreateEncounter(request, ActorContext.FromHttp(HttpContext), ip, HttpContext.RequestAborted);
        return Created($"/api/encounters/{encounter.EncounterId}", ApiResponse<EncounterDto>.Ok(encounter));
    }
}
