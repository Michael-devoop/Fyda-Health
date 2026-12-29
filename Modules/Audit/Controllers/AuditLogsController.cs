using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.Audit.Controllers;

[ApiController]
[Authorize(Roles = AuthorizationRoles.Admin)]
[Route("api/audit-logs")]
public sealed class AuditLogsController(IClinicalRecordsService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<AuditLogDto>>>> Get(
        [FromQuery] string? actor,
        [FromQuery] string? action,
        [FromQuery] string? resource,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] string? result,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
        => Ok(ApiResponse<PagedResult<AuditLogDto>>.Ok(await service.GetAuditLogs(
            actor, action, resource, from, to, result, page, pageSize, HttpContext.RequestAborted)));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<AuditLogDto>>> GetById(Guid id)
        => Ok(ApiResponse<AuditLogDto>.Ok(await service.GetAuditLog(id, HttpContext.RequestAborted)));

    [HttpGet("search")]
    public Task<ActionResult<ApiResponse<PagedResult<AuditLogDto>>>> Search(
        [FromQuery] string? actor,
        [FromQuery] string? action,
        [FromQuery] string? resource,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] string? result,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
        => Get(actor, action, resource, from, to, result, page, pageSize);

    [HttpGet("verify")]
    public async Task<ActionResult<ApiResponse<bool>>> Verify()
        => Ok(ApiResponse<bool>.Ok(await service.VerifyAuditChain(HttpContext.RequestAborted)));
}
