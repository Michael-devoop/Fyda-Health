using FaydaHealth.Prescriptions.Services;
using FaydaHealth.Prescriptions.Models;
using FaydaHealth.Prescriptions.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FaydaHealth.Prescriptions.Controllers;

/// <summary>
/// PRESCRIPTION MODULE — dispensing (FaydHealth-API-Endpoints.md, "Pharmacy" section):
///   POST /api/v1/prescription-items/{itemId}/dispenses  — Pharmacist, consent
///         (FR-507, FR-602, FR-603, FR-604, FR-606, FR-607, FR-608)
///   GET  /api/v1/prescription-items/{itemId}/dispenses  — Pharmacist, Doctor, consent (FR-602)
/// Patient identity is a GUID route parameter — never a Fayda ID (FAN). Consent is checked
/// through Dev 1's API on every request (FR-905); every read and dispense is audited
/// (FR-606). Stock is decremented in the PHARMACY MODULE via its stock-issue API.
/// </summary>
[ApiController]
[Authorize]
public class DispensesController(IDispensingService dispensing) : ControllerBase
{
    private string Ip => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    /// <summary>Dispense against one prescription item (FR-602: quantity, batch, pharmacist
    /// and time recorded WITHOUT changing the prescription). Body optional:
    ///   {} omitted quantity → dispense the full remaining amount (FR-603 partial keeps the rest open);
    ///   {"quantity": 10, "batchNumber": "B-2026-01"} → partial dispense with batch;
    ///   {"substituteDrugId": "...", "substitutionReason": "..."} → generic substitution,
    ///     original drug stays on the item (FR-607).
    /// 404 unknown item · 403 consent · 409 completed/cancelled (FR-507), expired, expired/
    /// recalled drug (FR-608), over-dispense, insufficient stock · 400 bad substitution.
    /// Returns 201 with the dispense record and the resulting prescription status (FR-604:
    /// Completed when the whole prescription is fully dispensed).</summary>
    [HttpPost("api/v1/prescription-items/{itemId:guid}/dispenses")]
    [Authorize(Policy = PrescriptionPermissions.DispenseCreate)]
    [ProducesResponseType(typeof(DispenseRecordDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DispenseRecordDto>> Dispense(
        Guid itemId, [FromBody] DispenseItemBody? body)
    {
        var dto = await dispensing.DispenseAsync(itemId, body, Ip);
        return StatusCode(StatusCodes.Status201Created, dto);
    }

    /// <summary>Dispense history of one prescription item, newest first (FR-602). Every
    /// record shows who dispensed what, in which batch, at which time — immutable.</summary>
    [HttpGet("api/v1/prescription-items/{itemId:guid}/dispenses")]
    [Authorize(Policy = PrescriptionPermissions.DispenseRead)]
    [ProducesResponseType(typeof(List<DispenseRecordDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<DispenseRecordDto>>> Dispenses(Guid itemId) =>
        Ok(await dispensing.ForItemAsync(itemId, Ip));
}
