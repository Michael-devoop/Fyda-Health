using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.Intake.Models;
using FydaHealth.Api.Modules.Laboratory.Models;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.Laboratory.Controllers;

[ApiController]
[Route("api")]
public sealed class LabOrdersController(IClinicalRecordsService service) : ControllerBase
{
    [HttpPost("encounters/{encounterId:guid}/lab-orders")]
    public async Task<ActionResult<ApiResponse<LabOrderDto>>> Create(Guid encounterId, CreateLabOrderRequest request)
        => Created("/api/lab-orders", ApiResponse<LabOrderDto>.Ok(await service.CreateLabOrder(encounterId, request, Ip(), HttpContext.RequestAborted)));

    [HttpGet("lab-orders")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<LabOrderDto>>>> Get([FromQuery] LabOrderStatus? status)
        => Ok(ApiResponse<IReadOnlyList<LabOrderDto>>.Ok(await service.GetLabOrders(status, Ip(), HttpContext.RequestAborted)));

    [HttpPost("lab-orders/{orderId:guid}/results")]
    public async Task<ActionResult<ApiResponse<LabResultDto>>> Submit(Guid orderId, SubmitLabResultRequest request)
        => Created("/api/lab-results", ApiResponse<LabResultDto>.Ok(await service.SubmitLabResult(orderId, request, Ip(), HttpContext.RequestAborted)));

    [HttpPost("lab-orders/{orderId:guid}/cancel")]
    public async Task<ActionResult<ApiResponse<LabOrderDto>>> Cancel(Guid orderId, [FromQuery] string actor)
        => Ok(ApiResponse<LabOrderDto>.Ok(await service.CancelLabOrder(orderId, actor, Ip(), HttpContext.RequestAborted)));

    private string Ip() => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
