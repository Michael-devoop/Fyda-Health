using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.ClinicalRecords.Controllers;

/// <summary>Clinical records (Dev 3): visit detail, append-only entries and addenda,
/// sealing, cross-facility patient history, and immutable attachments. There are
/// deliberately no PUT/DELETE routes for clinical records (FR-403).</summary>
[ApiController]
[Route("api/v1")]
public sealed class VisitsController(IClinicalRecordsService service) : ControllerBase
{
    private string Ip() => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    [HttpGet("visits/{visitId:guid}")]
    public ActionResult<ApiResponse<VisitDetailDto>> GetVisit(Guid visitId)
        => Ok(ApiResponse<VisitDetailDto>.Ok(service.GetVisit(visitId, ActorContext.FromHttp(HttpContext), Ip())));

    /// <summary>FR-402/FR-403/FR-405: coded ICD-10 diagnosis, notes, allergies, procedures.</summary>
    [HttpPost("visits/{visitId:guid}/entries")]
    [ProducesResponseType(typeof(ApiResponse<ClinicalEntryDto>), StatusCodes.Status201Created)]
    public ActionResult<ApiResponse<ClinicalEntryDto>> CreateEntry(Guid visitId, CreateClinicalEntryRequest request)
    {
        var actor = ActorContext.FromHttp(HttpContext, request.AuthorId);
        var entry = service.CreateEntry(visitId, request, actor, Ip());
        return Created($"/api/v1/entries/{entry.EntryId}", ApiResponse<ClinicalEntryDto>.Ok(entry));
    }

    /// <summary>FR-404: correct a mistake with an addendum linked to the original entry.</summary>
    [HttpPost("entries/{entryId:guid}/addenda")]
    [ProducesResponseType(typeof(ApiResponse<AddendumDto>), StatusCodes.Status201Created)]
    public ActionResult<ApiResponse<AddendumDto>> CreateAddendum(Guid entryId, CreateAddendumRequest request)
    {
        var actor = ActorContext.FromHttp(HttpContext, request.AuthorId);
        var addendum = service.CreateAddendum(entryId, request, actor, Ip());
        return Created($"/api/v1/entries/{entryId}/addenda/{addendum.AddendumId}", ApiResponse<AddendumDto>.Ok(addendum));
    }

    /// <summary>FR-403: seal a visit. Afterwards only addenda and reads are accepted.</summary>
    [HttpPost("visits/{visitId:guid}/seal")]
    public ActionResult<ApiResponse<VisitDto>> SealVisit(Guid visitId, SealVisitRequest? request)
    {
        request ??= new SealVisitRequest();
        var actor = ActorContext.FromHttp(HttpContext, request.SealedBy, request.AuthorId);
        return Ok(ApiResponse<VisitDto>.Ok(service.SealVisit(visitId, request, actor, Ip())));
    }

    /// <summary>FR-406/FR-407/FR-420: history across facilities for one patient (by internal
    /// patientId, never a FAN in the URL), filterable by date, facility, type and author.
    /// Super admin reads are audited as SuperAdminHistoryRead.</summary>
    [HttpGet("patients/{patientId:guid}/history")]
    public ActionResult<ApiResponse<PagedResult<PatientHistoryItemDto>>> GetPatientHistory(
        Guid patientId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] string? facility,
        [FromQuery] string? type,
        [FromQuery] string? author,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
        => Ok(ApiResponse<PagedResult<PatientHistoryItemDto>>.Ok(
            service.GetPatientHistory(patientId, from, to, facility, type, author, page, pageSize, ActorContext.FromHttp(HttpContext), Ip())));

    /// <summary>FR-409: store a lab/image attachment for a visit (multipart, max 10 MB, immutable).</summary>
    [HttpPost("visits/{visitId:guid}/attachments")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ApiResponse<AttachmentDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<AttachmentDto>>> AddAttachment(Guid visitId)
    {
        var form = await Request.ReadFormAsync();
        var file = form.Files["file"] ?? form.Files.FirstOrDefault();
        if (file is null || file.Length == 0)
            throw new FydaHealth.Api.Modules.ClinicalRecords.Services.ClinicalRecordException(400, "A file upload named 'file' is required.");
        using var stream = new MemoryStream();
        await file.CopyToAsync(stream);
        var uploadedBy = form["uploadedBy"].FirstOrDefault();
        var actor = ActorContext.FromHttp(HttpContext, uploadedBy);
        var attachment = service.AddAttachment(visitId, file.FileName, file.ContentType, stream.ToArray(), uploadedBy, actor, Ip());
        return Created($"/api/v1/attachments/{attachment.AttachmentId}", ApiResponse<AttachmentDto>.Ok(attachment));
    }

    /// <summary>FR-409: download an attachment exactly as uploaded.</summary>
    [HttpGet("attachments/{attachmentId:guid}")]
    public ActionResult GetAttachment(Guid attachmentId)
    {
        var attachment = service.GetAttachmentContent(attachmentId, ActorContext.FromHttp(HttpContext), Ip());
        return File(attachment.Content, attachment.ContentType, attachment.FileName);
    }
}
