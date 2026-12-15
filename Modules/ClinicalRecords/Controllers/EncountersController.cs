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
    public ActionResult<ApiResponse<EncounterDto>> Create(CreateEncounterRequest request)
    {
        var encounter = service.CreateEncounter(request);
        return Created($"/api/encounters/{encounter.EncounterId}", ApiResponse<EncounterDto>.Ok(encounter));
    }
}
