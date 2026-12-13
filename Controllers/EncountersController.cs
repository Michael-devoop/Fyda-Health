using FydaHealth.Api.Common;
using FydaHealth.Api.DTOs;
using FydaHealth.Api.Services.ClinicalRecordsService;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Controllers;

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
