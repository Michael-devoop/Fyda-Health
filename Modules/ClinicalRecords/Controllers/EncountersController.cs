using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.ClinicalRecords.Controllers;

[ApiController]
[Route("api/encounters")]
public sealed class EncountersController(IClinicalRecordsService service) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ApiResponse<EncounterDto>>> Create(CreateEncounterRequest request)
    {
        var encounter = await service.CreateEncounter(request, HttpContext.RequestAborted);
        return Created($"/api/encounters/{encounter.EncounterId}", ApiResponse<EncounterDto>.Ok(encounter));
    }
}
