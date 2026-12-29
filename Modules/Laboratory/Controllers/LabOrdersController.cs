using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.Intake.Models;
using FydaHealth.Api.Modules.Laboratory.Models;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.Laboratory.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.Staff)]
[Route("api")]
public sealed class LabOrdersController(IClinicalRecordsService service) : ControllerBase
{
    [HttpPost("encounters/{encounterId:guid}/lab-orders")]
    [Authorize(Roles = AuthorizationRoles.Doctor)]
    public async Task<ActionResult<ApiResponse<LabOrderDto>>> Create(Guid encounterId, CreateLabOrderRequest request)
        => Created("/api/lab-orders", ApiResponse<LabOrderDto>.Ok(await service.CreateLabOrder(
            encounterId, request, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted)));

    [HttpGet("lab-orders")]
    [Authorize(Roles = AuthorizationRoles.LabTechnician)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<LabOrderDto>>>> Get([FromQuery] LabOrderStatus? status)
        => Ok(ApiResponse<IReadOnlyList<LabOrderDto>>.Ok(await service.GetLabOrders(
            status, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted)));

    [HttpPost("lab-orders/{orderId:guid}/results")]
    [Authorize(Roles = AuthorizationRoles.LabTechnician)]
    public async Task<ActionResult<ApiResponse<LabResultDto>>> Submit(Guid orderId, SubmitLabResultRequest request)
        => Created("/api/lab-results", ApiResponse<LabResultDto>.Ok(await service.SubmitLabResult(
            orderId, request, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted)));

    [HttpPost("lab-orders/{orderId:guid}/cancel")]
    [Authorize(Roles = AuthorizationRoles.Doctor)]
    public async Task<ActionResult<ApiResponse<LabOrderDto>>> Cancel(Guid orderId)
        => Ok(ApiResponse<LabOrderDto>.Ok(await service.CancelLabOrder(
            orderId, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted)));

    private string Ip() => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
