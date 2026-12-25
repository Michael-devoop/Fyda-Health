using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.ClinicalRecords.Controllers;

[ApiController]
[Route("api/records")]
public sealed class RecordsController(IClinicalRecordsService service) : ControllerBase
{
    [HttpGet("search")]
    public async Task<ActionResult<ApiResponse<PagedResult<RecordSearchResultDto>>>> Search(
        [FromQuery] string? faydaId,
        [FromQuery] Guid? encounterId,
        [FromQuery] string? facilityId,
        [FromQuery] string? authorId,
        [FromQuery] string? recordType,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
        => Ok(ApiResponse<PagedResult<RecordSearchResultDto>>.Ok(await service.SearchRecords(
            faydaId, encounterId, facilityId, authorId, recordType, from, to, page, pageSize, HttpContext.RequestAborted)));
}
