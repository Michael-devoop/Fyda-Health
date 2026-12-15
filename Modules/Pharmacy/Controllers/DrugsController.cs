using FaydaHealth.Pharmacy.Services;
using FaydaHealth.Pharmacy.Models;
using FaydaHealth.Pharmacy.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FaydaHealth.Pharmacy.Controllers;

/// <summary>
/// PHARMACY MODULE — drug catalog maintenance (FaydHealth-API-Endpoints.md, "Drug list and
/// prescriptions") + the internal stock ingest the Prescription module calls over HTTP:
///   GET  /api/v1/drugs                    — Doctor, Pharmacist, Super admin (FR-505)
///   POST /api/v1/drugs                    — Super admin (FR-505, FR-803)
///   PUT  /api/v1/drugs/{drugId}           — Super admin (FR-505, FR-506, FR-803)
///   POST /api/v1/drugs/{drugId}/recall    — Super admin (FR-608)
///   GET  /api/v1/drugs/{drugId}/versions  — Super admin (FR-803)
///   GET  /api/v1/drugs/{drugId}           — internal ingest (drug snapshot for prescribing)
///   POST /api/v1/drugs/{drugId}/stock-issue   — internal ingest (dispense hand-out)
///   POST /api/v1/drugs/{drugId}/stock-release — internal ingest (compensation)
/// Codes are never removed: corrections are new versions (clinical records keep working).
/// No other module's tables are touched — everything crosses module borders as HTTP.
/// </summary>
[ApiController]
[Authorize]
public class DrugsController(IDrugCatalogService catalog) : ControllerBase
{
    private string Ip => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    /// <summary>Drug list (default: prescribable/Active drugs; ?status=all for the full catalog).
    /// Query: status=active|expired|recalled|all, q=name search.</summary>
    [HttpGet("api/v1/drugs")]
    [Authorize(Policy = PharmacyPermissions.DrugsRead)]
    [ProducesResponseType(typeof(List<DrugDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<DrugDto>>> GetDrugs(
        [FromQuery] string? status, [FromQuery] string? q) =>
        Ok(await catalog.GetDrugsAsync(status, q));

    /// <summary>Add a drug to the catalog (super admin). 409 when the same
    /// name+strength+form already exists. Returns 201 with the new version-1 drug.</summary>
    [HttpPost("api/v1/drugs")]
    [Authorize(Policy = PharmacyPermissions.DrugsManage)]
    [ProducesResponseType(typeof(DrugDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DrugDto>> Create([FromBody] CreateDrugRequest request)
    {
        var dto = await catalog.CreateAsync(request, Ip);
        return StatusCode(StatusCodes.Status201Created, dto);
    }

    /// <summary>Single drug snapshot — INTERNAL INGEST used by the Prescription module
    /// (validate + snapshot at prescribing time, resolve substitutes at dispensing time).
    /// 404 unknown drug.</summary>
    [HttpGet("api/v1/drugs/{drugId:guid}")]
    [Authorize(Policy = PharmacyPermissions.DrugsRead)]
    [ProducesResponseType(typeof(DrugDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DrugDto>> Get(Guid drugId) =>
        Ok(await catalog.GetDrugAsync(drugId));

    /// <summary>Update catalog data — name, strength, form, ATC code, price, refill limit,
    /// maximum quantity per line, low-stock threshold, or an absolute stock correction.
    /// Catalog changes bump the drug version (FR-803); the reason is mandatory.</summary>
    [HttpPut("api/v1/drugs/{drugId:guid}")]
    [Authorize(Policy = PharmacyPermissions.DrugsManage)]
    [ProducesResponseType(typeof(DrugDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DrugDto>> Update(Guid drugId, [FromBody] UpdateDrugRequest request) =>
        Ok(await catalog.UpdateAsync(drugId, request, Ip));

    /// <summary>Recall a drug (FR-608): status → Recalled, versioned with the reason.
    /// Every later dispense of this drug is refused with 409.</summary>
    [HttpPost("api/v1/drugs/{drugId:guid}/recall")]
    [Authorize(Policy = PharmacyPermissions.DrugsManage)]
    [ProducesResponseType(typeof(DrugDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DrugDto>> Recall(Guid drugId, [FromBody] RecallDrugRequest request) =>
        Ok(await catalog.RecallAsync(drugId, request, Ip));

    /// <summary>Version history of a drug, newest first (FR-803).</summary>
    [HttpGet("api/v1/drugs/{drugId:guid}/versions")]
    [Authorize(Policy = PharmacyPermissions.DrugsManage)]
    [ProducesResponseType(typeof(List<DrugVersionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<DrugVersionDto>>> Versions(Guid drugId) =>
        Ok(await catalog.GetVersionsAsync(drugId));

    /// <summary>Hand out N units of stock — INTERNAL INGEST called by the Prescription
    /// module's dispensing flow (the authoritative, atomic stock decrement).
    /// 404 unknown drug · 409 insufficient stock or non-Active drug (FR-608) ·
    /// 400 bad quantity. 200 returns the stock after the operation.</summary>
    [HttpPost("api/v1/drugs/{drugId:guid}/stock-issue")]
    [Authorize(Policy = PharmacyPermissions.DrugsStock)]
    [ProducesResponseType(typeof(StockResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockResultDto>> StockIssue(
        Guid drugId, [FromBody] StockIssueRequest request) =>
        Ok(await catalog.IssueStockAsync(drugId, request));

    /// <summary>Give stock back — INTERNAL INGEST compensation: the Prescription module
    /// calls this when its own save failed after a successful stock-issue, so no unit is
    /// ever lost between the two modules.</summary>
    [HttpPost("api/v1/drugs/{drugId:guid}/stock-release")]
    [Authorize(Policy = PharmacyPermissions.DrugsStock)]
    [ProducesResponseType(typeof(StockResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockResultDto>> StockRelease(
        Guid drugId, [FromBody] StockReleaseRequest request) =>
        Ok(await catalog.ReleaseStockAsync(drugId, request));
}
