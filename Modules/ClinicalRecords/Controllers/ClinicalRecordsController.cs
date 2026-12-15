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
    public ActionResult<ApiResponse<ClinicalEntryDto>> CreateNote(Guid id, CreateClinicalEntryRequest request)
    {
        var entry = service.CreateEntry(id, request, Ip());
        return Created($"/api/notes/{entry.EntryId}", ApiResponse<ClinicalEntryDto>.Ok(entry));
    }

    [HttpGet("encounters/{id:guid}/notes")]
    public ActionResult<ApiResponse<IReadOnlyList<ClinicalEntryDto>>> GetNotes(Guid id) => Ok(ApiResponse<IReadOnlyList<ClinicalEntryDto>>.Ok(service.GetEntries(id, Ip())));

    [HttpGet("notes/{id:guid}")]
    public ActionResult<ApiResponse<ClinicalEntryDto>> GetNote(Guid id) => Ok(ApiResponse<ClinicalEntryDto>.Ok(service.GetEntry(id, Ip())));

    [HttpPost("notes/{id:guid}/addenda")]
    public ActionResult<ApiResponse<AddendumDto>> CreateAddendum(Guid id, CreateAddendumRequest request) => Created($"/api/notes/{id}/addenda", ApiResponse<AddendumDto>.Ok(service.CreateAddendum(id, request, Ip())));

    [HttpGet("notes/{id:guid}/addenda")]
    public ActionResult<ApiResponse<IReadOnlyList<AddendumDto>>> GetAddenda(Guid id) => Ok(ApiResponse<IReadOnlyList<AddendumDto>>.Ok(service.GetAddenda(id, Ip())));

    private string Ip() => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
