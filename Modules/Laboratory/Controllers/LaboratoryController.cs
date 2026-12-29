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

/// <summary>Laboratory (Dev 3): a doctor orders tests for a visit; a lab technician
/// attaches the result to that same visit (FR-411/FR-412/FR-419) and may correct it
/// only with a new linked result (FR-413). Lab results never modify doctor entries.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Staff)]
[Route("api/v1")]
public sealed class LaboratoryController(IClinicalRecordsService service) : ControllerBase
{
    private string Ip() => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    [HttpPost("visits/{visitId:guid}/lab-orders")]
    [ProducesResponseType(typeof(ApiResponse<LabOrderDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<LabOrderDto>>> CreateLabOrder(Guid visitId, CreateLabOrderRequest request)
    {
        var actor = ActorContext.FromHttp(HttpContext);
        var order = await service.CreateLabOrder(visitId, request, actor, Ip(), HttpContext.RequestAborted);
        return Created($"/api/v1/lab-orders/{order.OrderId}", ApiResponse<LabOrderDto>.Ok(order));
    }

    [HttpGet("lab-orders")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<LabOrderDto>>>> GetLabOrders([FromQuery] LabOrderStatus? status)
        => Ok(ApiResponse<IReadOnlyList<LabOrderDto>>.Ok(await service.GetLabOrders(status, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted)));

    [HttpGet("visits/{visitId:guid}/lab-results")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<LabResultDto>>>> GetVisitLabResults(Guid visitId)
        => Ok(ApiResponse<IReadOnlyList<LabResultDto>>.Ok(await service.GetVisitLabResults(visitId, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted)));

    [HttpPost("lab-orders/{orderId:guid}/results")]
    [ProducesResponseType(typeof(ApiResponse<LabResultDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<LabResultDto>>> SubmitLabResult(Guid orderId, SubmitLabResultRequest request)
    {
        var actor = ActorContext.FromHttp(HttpContext);
        var result = await service.SubmitLabResult(orderId, request, actor, Ip(), HttpContext.RequestAborted);
        return Created($"/api/v1/lab-results/{result.LabId}", ApiResponse<LabResultDto>.Ok(result));
    }

    /// <summary>FR-413: correction is a new result linked to the original; the original is preserved.</summary>
    [HttpPost("lab-results/{resultId:guid}/corrections")]
    [ProducesResponseType(typeof(ApiResponse<LabResultDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<LabResultDto>>> CreateCorrection(Guid resultId, CreateLabResultCorrectionRequest request)
    {
        var actor = ActorContext.FromHttp(HttpContext);
        var result = await service.CreateLabResultCorrection(resultId, request, actor, Ip(), HttpContext.RequestAborted);
        return Created($"/api/v1/lab-results/{result.LabId}", ApiResponse<LabResultDto>.Ok(result));
    }
}
