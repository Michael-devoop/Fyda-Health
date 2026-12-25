using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.ClinicalRecords.Controllers;

[ApiController]
[Route("api")]
public sealed class ClinicalRecordsController(IClinicalRecordsService service) : ControllerBase
{
    [HttpPost("encounters/{id:guid}/notes")]
    public async Task<ActionResult<ApiResponse<ClinicalEntryDto>>> CreateNote(Guid id, CreateClinicalEntryRequest request)
    {
        var entry = await service.CreateEntry(id, request, Ip(), HttpContext.RequestAborted);
        return Created($"/api/notes/{entry.EntryId}", ApiResponse<ClinicalEntryDto>.Ok(entry));
    }

    [HttpGet("encounters/{id:guid}/notes")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ClinicalEntryDto>>>> GetNotes(Guid id)
        => Ok(ApiResponse<IReadOnlyList<ClinicalEntryDto>>.Ok(await service.GetEntries(id, Ip(), HttpContext.RequestAborted)));

    [HttpGet("notes/{id:guid}")]
    public async Task<ActionResult<ApiResponse<ClinicalEntryDto>>> GetNote(Guid id)
        => Ok(ApiResponse<ClinicalEntryDto>.Ok(await service.GetEntry(id, Ip(), HttpContext.RequestAborted)));

    [HttpPost("notes/{id:guid}/addenda")]
    public async Task<ActionResult<ApiResponse<AddendumDto>>> CreateAddendum(Guid id, CreateAddendumRequest request)
    {
        var addendum = await service.CreateAddendum(id, request, Ip(), HttpContext.RequestAborted);
        return Created($"/api/notes/{id}/addenda", ApiResponse<AddendumDto>.Ok(addendum));
    }

    [HttpGet("notes/{id:guid}/addenda")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AddendumDto>>>> GetAddenda(Guid id)
        => Ok(ApiResponse<IReadOnlyList<AddendumDto>>.Ok(await service.GetAddenda(id, Ip(), HttpContext.RequestAborted)));

    private string Ip() => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
