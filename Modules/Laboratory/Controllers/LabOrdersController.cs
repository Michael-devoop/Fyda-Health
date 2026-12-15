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
    public ActionResult<ApiResponse<LabOrderDto>> Create(Guid encounterId, CreateLabOrderRequest request) => Created("/api/lab-orders", ApiResponse<LabOrderDto>.Ok(service.CreateLabOrder(encounterId, request, Ip())));

    [HttpGet("lab-orders")]
    public ActionResult<ApiResponse<IReadOnlyList<LabOrderDto>>> Get([FromQuery] LabOrderStatus? status) => Ok(ApiResponse<IReadOnlyList<LabOrderDto>>.Ok(service.GetLabOrders(status, Ip())));

    [HttpPost("lab-orders/{orderId:guid}/results")]
    public ActionResult<ApiResponse<LabResultDto>> Submit(Guid orderId, SubmitLabResultRequest request) => Created("/api/lab-results", ApiResponse<LabResultDto>.Ok(service.SubmitLabResult(orderId, request, Ip())));

    [HttpPost("lab-orders/{orderId:guid}/cancel")]
    public ActionResult<ApiResponse<LabOrderDto>> Cancel(Guid orderId, [FromQuery] string actor) => Ok(ApiResponse<LabOrderDto>.Ok(service.CancelLabOrder(orderId, actor, Ip())));

    private string Ip() => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
