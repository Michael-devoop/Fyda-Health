using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.ClinicalRecords.Controllers;

[ApiController]
[Authorize(Roles = $"{AuthorizationRoles.Doctor},{AuthorizationRoles.Nurse},{AuthorizationRoles.LabTechnician},{AuthorizationRoles.Admin}")]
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
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return Ok(ApiResponse<PagedResult<RecordSearchResultDto>>.Ok(await service.SearchRecords(
            faydaId, encounterId, facilityId, authorId, recordType, from, to, page, pageSize,
            ActorContext.FromHttp(HttpContext), ip, HttpContext.RequestAborted)));
    }
}
