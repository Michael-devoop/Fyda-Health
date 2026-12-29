using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.ClinicalRecords.Controllers;

/// <summary>Clinical records (Dev 3): visit detail, append-only entries and addenda,
/// sealing, cross-facility patient history, and immutable attachments. There are
/// deliberately no PUT/DELETE routes for clinical records (FR-403).</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Staff)]
[Route("api/v1")]
public sealed class VisitsController(IClinicalRecordsService service) : ControllerBase
{
    private const long MaxAttachmentBytes = 10 * 1024 * 1024;
    private const long MultipartBodyLimitBytes = 11 * 1024 * 1024;

    private string Ip() => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    [HttpGet("visits/{visitId:guid}")]
    public async Task<ActionResult<ApiResponse<VisitDetailDto>>> GetVisit(Guid visitId)
        => Ok(ApiResponse<VisitDetailDto>.Ok(await service.GetVisit(visitId, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted)));

    /// <summary>FR-402/FR-403/FR-405: coded ICD-10 diagnosis, notes, allergies, procedures.</summary>
    [HttpPost("visits/{visitId:guid}/entries")]
    [ProducesResponseType(typeof(ApiResponse<ClinicalEntryDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<ClinicalEntryDto>>> CreateEntry(Guid visitId, CreateClinicalEntryRequest request)
    {
        var actor = ActorContext.FromHttp(HttpContext);
        var entry = await service.CreateEntry(visitId, request, actor, Ip(), HttpContext.RequestAborted);
        return Created($"/api/v1/entries/{entry.EntryId}", ApiResponse<ClinicalEntryDto>.Ok(entry));
    }

    /// <summary>FR-404: correct a mistake with an addendum linked to the original entry.</summary>
    [HttpPost("entries/{entryId:guid}/addenda")]
    [ProducesResponseType(typeof(ApiResponse<AddendumDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<AddendumDto>>> CreateAddendum(Guid entryId, CreateAddendumRequest request)
    {
        var actor = ActorContext.FromHttp(HttpContext);
        var addendum = await service.CreateAddendum(entryId, request, actor, Ip(), HttpContext.RequestAborted);
        return Created($"/api/v1/entries/{entryId}/addenda/{addendum.AddendumId}", ApiResponse<AddendumDto>.Ok(addendum));
    }

    /// <summary>FR-403: seal a visit. Afterwards only addenda and reads are accepted.</summary>
    [HttpPost("visits/{visitId:guid}/seal")]
    public async Task<ActionResult<ApiResponse<VisitDto>>> SealVisit(Guid visitId, SealVisitRequest? request)
    {
        request ??= new SealVisitRequest();
        var actor = ActorContext.FromHttp(HttpContext);
        return Ok(ApiResponse<VisitDto>.Ok(await service.SealVisit(visitId, request, actor, Ip(), HttpContext.RequestAborted)));
    }

    /// <summary>FR-406/FR-407/FR-420: history across facilities for one patient (by internal
    /// patientId, never a FAN in the URL), filterable by date, facility, type and author.
    /// Admin reads are audited as AdminHistoryRead.</summary>
    [HttpGet("patients/{patientId:guid}/history")]
    public async Task<ActionResult<ApiResponse<PagedResult<PatientHistoryItemDto>>>> GetPatientHistory(
        Guid patientId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] string? facility,
        [FromQuery] string? type,
        [FromQuery] string? author,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
        => Ok(ApiResponse<PagedResult<PatientHistoryItemDto>>.Ok(await service.GetPatientHistory(
            patientId, from, to, facility, type, author, page, pageSize,
            ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted)));

    /// <summary>FR-409: store a lab/image attachment for a visit (multipart, max 10 MB, immutable).</summary>
    [HttpPost("visits/{visitId:guid}/attachments")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MultipartBodyLimitBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MultipartBodyLimitBytes)]
    [ProducesResponseType(typeof(ApiResponse<AttachmentDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<AttachmentDto>>> AddAttachment(Guid visitId)
    {
        var cancellationToken = HttpContext.RequestAborted;
        var form = await Request.ReadFormAsync(cancellationToken);
        var file = form.Files["file"] ?? form.Files.FirstOrDefault();
        if (file is null || file.Length == 0)
            throw new FydaHealth.Api.Modules.ClinicalRecords.Services.ClinicalRecordException(400, "A file upload named 'file' is required.");
        if (file.Length > MaxAttachmentBytes)
            throw new FydaHealth.Api.Modules.ClinicalRecords.Services.ClinicalRecordException(400, "Attachment exceeds the 10 MB limit.");
        using var stream = new MemoryStream();
        await file.CopyToAsync(stream, cancellationToken);
        var uploadedBy = form["uploadedBy"].FirstOrDefault();
        var actor = ActorContext.FromHttp(HttpContext);
        var attachment = await service.AddAttachment(visitId, file.FileName, file.ContentType, stream.ToArray(), uploadedBy, actor, Ip(), cancellationToken);
        return Created($"/api/v1/attachments/{attachment.AttachmentId}", ApiResponse<AttachmentDto>.Ok(attachment));
    }

    /// <summary>FR-409: download an attachment exactly as uploaded.</summary>
    [HttpGet("attachments/{attachmentId:guid}")]
    public async Task<ActionResult> GetAttachment(Guid attachmentId)
    {
        var attachment = await service.GetAttachmentContent(attachmentId, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted);
        return File(attachment.Content, attachment.ContentType, attachment.FileName);
    }
}
