using FaydaHealth.Prescriptions.Services;
using FaydaHealth.Prescriptions.Models;
using FaydaHealth.Prescriptions.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FaydaHealth.Prescriptions.Controllers;

/// <summary>
/// PRESCRIPTION MODULE — prescribing and the prescription lifecycle
/// (FaydHealth-API-Endpoints.md, "Drug list and prescriptions"):
///   POST /api/v1/prescriptions/check                     — Doctor, consent (FR-410)
///   POST /api/v1/visits/{visitId}/prescriptions          — Doctor, consent (FR-501, FR-502, FR-506, FR-508)
///   GET  /api/v1/prescriptions/{prescriptionId}          — Doctor, Pharmacist, consent (FR-502, FR-503)
///   POST /api/v1/prescriptions/{prescriptionId}/cancel   — Doctor, consent (FR-503, FR-507, FR-508)
///   GET  /api/v1/patients/{patientId}/medications        — Doctor, Pharmacist, consent (FR-504)
///   GET  /api/v1/patients/{patientId}/prescriptions?status=active — Pharmacist, consent (FR-601)
/// Consent is verified against Dev 1's API on every request and never cached (FR-905).
/// Clinical records have no PUT or DELETE — corrections are new entries, cancellations are
/// recorded state changes. Drug data crosses to the PHARMACY MODULE over HTTP only.
/// </summary>
[ApiController]
[Authorize]
public class PrescriptionsController(IPrescriptionService prescriptions) : ControllerBase
{
    private string Ip => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    /// <summary>FR-410 safety check before prescribing: allergy warnings (Dev 3's allergy
    /// history via API) + drug-drug interaction warnings. Advisory only — care is never blocked.
    /// Returns the same warning shape that the create response carries.</summary>
    [HttpPost("api/v1/prescriptions/check")]
    [Authorize(Policy = PrescriptionPermissions.PrescriptionsWrite)]
    [ProducesResponseType(typeof(PrescriptionCheckResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PrescriptionCheckResponse>> Check(
        [FromBody] PrescriptionCheckRequest request) =>
        Ok(await prescriptions.CheckAsync(request, Ip));

    /// <summary>Write the visit's prescription (FR-501/FR-502/FR-506/FR-508).
    /// 404 unknown visit · 403 not the visit's doctor or no consent · 409 visit cancelled,
    /// open prescription already exists, inactive drug, or FR-506 quantity/refill rules
    /// violated. Items reference drugs by drugId from GET /api/v1/drugs. Returns 201.</summary>
    [HttpPost("api/v1/visits/{visitId:guid}/prescriptions")]
    [Authorize(Policy = PrescriptionPermissions.PrescriptionsWrite)]
    [ProducesResponseType(typeof(PrescriptionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PrescriptionDto>> CreateForVisit(
        Guid visitId, [FromBody] CreateVisitPrescriptionRequest request)
    {
        var dto = await prescriptions.CreateForVisitAsync(visitId, request, Ip);
        return StatusCode(StatusCodes.Status201Created, dto);
    }

    /// <summary>One prescription with its items and dose schedules (FR-502, FR-503).
    /// 404 unknown · 403 consent missing.</summary>
    [HttpGet("api/v1/prescriptions/{prescriptionId:guid}")]
    [Authorize(Policy = PrescriptionPermissions.PrescriptionsRead)]
    [ProducesResponseType(typeof(PrescriptionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PrescriptionDto>> Get(Guid prescriptionId) =>
        Ok(await prescriptions.GetAsync(prescriptionId, Ip));

    /// <summary>Cancel an Open or PartiallyDispensed prescription (prescribing doctor only).
    /// 409 when it is already Completed or Cancelled (FR-507). The cancellation is a
    /// permanent status change — audited, evented (FR-508), notified.</summary>
    [HttpPost("api/v1/prescriptions/{prescriptionId:guid}/cancel")]
    [Authorize(Policy = PrescriptionPermissions.PrescriptionsCancel)]
    [ProducesResponseType(typeof(PrescriptionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PrescriptionDto>> Cancel(
        Guid prescriptionId, [FromBody] CancelPrescriptionRequest request) =>
        Ok(await prescriptions.CancelAsync(prescriptionId, request, Ip));

    /// <summary>Full medication history for an authorized doctor or pharmacist (FR-504):
    /// every prescription with items, dispense records and dose schedules. Consent required
    /// and every read is written to the patient's access log (FR-105).</summary>
    [HttpGet("api/v1/patients/{patientId:guid}/medications")]
    [Authorize(Policy = PrescriptionPermissions.PrescriptionsRead)]
    [ProducesResponseType(typeof(PatientMedicationHistoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PatientMedicationHistoryDto>> Medications(Guid patientId) =>
        Ok(await prescriptions.MedicationsForPatientAsync(patientId, Ip));

    /// <summary>FR-601 pharmacist work list. status=active (default) returns Open and
    /// PartiallyDispensed, unexpired prescriptions; also open | partial | completed |
    /// cancelled | all. Only with valid patient consent; every view is audited.</summary>
    [HttpGet("api/v1/patients/{patientId:guid}/prescriptions")]
    [Authorize(Policy = PrescriptionPermissions.WorklistRead)]
    [ProducesResponseType(typeof(List<PrescriptionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<PrescriptionDto>>> PatientPrescriptions(
        Guid patientId, [FromQuery] string? status = "active") =>
        Ok(await prescriptions.ForPatientAsync(patientId, status, Ip));
}
