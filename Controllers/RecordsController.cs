using FydaHealth.Api.Common;
using FydaHealth.Api.DTOs;
using FydaHealth.Api.Services.ClinicalRecordsService;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Controllers;

[ApiController]
[Route("api/records")]
public sealed class RecordsController(IClinicalRecordsService service) : ControllerBase
{
    [HttpGet("search")]
    public ActionResult<ApiResponse<PagedResult<RecordSearchResultDto>>> Search([FromQuery] string? faydaId, [FromQuery] Guid? encounterId, [FromQuery] string? facilityId, [FromQuery] string? authorId, [FromQuery] string? recordType, [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to, [FromQuery] int page = 1, [FromQuery] int pageSize = 50) => Ok(ApiResponse<PagedResult<RecordSearchResultDto>>.Ok(service.SearchRecords(faydaId, encounterId, facilityId, authorId, recordType, from, to, page, pageSize)));
}
