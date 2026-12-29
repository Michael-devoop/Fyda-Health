using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.Intake.Controllers;

/// <summary>Intake (Dev 3): patient registration seam, facility history, opening a
/// visit, recording vitals, routing to a doctor, and the doctor queue. All routes are
/// Consent=Yes except registration; a FAN is only ever accepted in a request BODY.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Staff)]
[Route("api/v1")]
public sealed class IntakeController(IClinicalRecordsService service, IStaffUserStore staffUserStore) : ControllerBase
{
    private string Ip() => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    /// <summary>Clerk-style lookup by Fayda ID (sent in the BODY so a FAN never appears in a URL).</summary>
    [HttpPost("patients/lookup")]
    [ProducesResponseType(typeof(ApiResponse<PatientDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PatientDto>>> LookupPatient(LookupPatientRequest request)
        => Ok(ApiResponse<PatientDto>.Ok(await service.FindPatientByFaydaId(request.FaydaId, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted)));

    /// <summary>Active doctors at the caller's facility, for routing a visit to a doctor's queue.</summary>
    [HttpGet("doctors")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<DoctorSummaryDto>>>> ListDoctors(CancellationToken cancellationToken)
    {
        var actor = ActorContext.FromHttp(HttpContext);
        if (!actor.IsRole("Nurse", "Doctor"))
            throw new ClinicalRecordException(403, "Only nurses and doctors may list facility doctors.");
        if (!Guid.TryParse(actor.FacilityId, out var facilityId))
            throw new ClinicalRecordException(400, "Facility ID is required.");

        var doctors = (await staffUserStore.ListAsync(cancellationToken))
            .SelectMany(user => user.Memberships
                .Where(membership =>
                    user.IsActive &&
                    membership.FacilityId == facilityId &&
                    string.Equals(membership.Status, StaffMembershipStatuses.Active, StringComparison.Ordinal) &&
                    membership.Roles.Any(role => ActorContext.NormalizeRole(role) == "Doctor"))
                .Select(membership => new DoctorSummaryDto
                {
                    DoctorId = user.Id.ToString(),
                    FullName = user.FullName,
                    FacilityId = membership.FacilityId.ToString()
                }))
            .OrderBy(doctor => doctor.FullName, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return Ok(ApiResponse<IReadOnlyList<DoctorSummaryDto>>.Ok(doctors));
    }

    /// <summary>Minimal patient registration so intake can be exercised before Dev 1 merges.</summary>
    [HttpPost("patients")]
    [ProducesResponseType(typeof(ApiResponse<PatientDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<PatientDto>>> RegisterPatient(RegisterPatientRequest request)
    {
        var patient = await service.RegisterPatient(request, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted);
        return Created($"/api/v1/patients/{patient.PatientId}", ApiResponse<PatientDto>.Ok(patient));
    }

    [HttpGet("patients/{patientId:guid}")]
    public async Task<ActionResult<ApiResponse<PatientDto>>> GetPatient(Guid patientId)
        => Ok(ApiResponse<PatientDto>.Ok(await service.GetPatient(patientId, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted)));

    /// <summary>FR-414/FR-415/FR-420: the requested facility's history for this patient.
    /// Read-only: an empty <c>exists:false</c> result means intake must create the history.</summary>
    [HttpGet("patients/{patientId:guid}/facility-history")]
    public async Task<ActionResult<ApiResponse<FacilityHistoryDto>>> GetFacilityHistory(Guid patientId, [FromQuery] string? facilityId)
        => Ok(ApiResponse<FacilityHistoryDto>.Ok(await service.GetFacilityHistory(patientId, facilityId, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted)));

    /// <summary>FR-401/FR-414/FR-415/FR-416/FR-420: open a visit at a facility (Nurse or Doctor,
    /// patient consent required). Creates the facility history when none exists.</summary>
    [HttpPost("intake/visits")]
    [ProducesResponseType(typeof(ApiResponse<VisitDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<VisitDto>>> OpenVisit(OpenVisitRequest request)
    {
        var actor = ActorContext.FromHttp(HttpContext);
        var visit = await service.OpenVisit(request, actor, Ip(), HttpContext.RequestAborted);
        return Created($"/api/v1/visits/{visit.VisitId}", ApiResponse<VisitDto>.Ok(visit));
    }

    /// <summary>FR-417: record weight, height, blood pressure, temperature, pulse, oxygen.</summary>
    [HttpPost("visits/{visitId:guid}/vitals")]
    [ProducesResponseType(typeof(ApiResponse<VitalsDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<VitalsDto>>> RecordVitals(Guid visitId, RecordVitalsRequest request)
    {
        var actor = ActorContext.FromHttp(HttpContext);
        var vitals = await service.RecordVitals(visitId, request, actor, Ip(), HttpContext.RequestAborted);
        return Created($"/api/v1/visits/{visitId}/vitals", ApiResponse<VitalsDto>.Ok(vitals));
    }

    /// <summary>FR-418: send the patient to the chosen doctor's queue and notify them.</summary>
    [HttpPost("visits/{visitId:guid}/route")]
    public async Task<ActionResult<ApiResponse<VisitDto>>> RouteVisit(Guid visitId, RouteVisitRequest request)
    {
        var actor = ActorContext.FromHttp(HttpContext);
        return Ok(ApiResponse<VisitDto>.Ok(await service.RouteVisit(visitId, request, actor, Ip(), HttpContext.RequestAborted)));
    }

    [HttpGet("doctors/me/queue")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<DoctorQueueItemDto>>>> MyQueue()
    {
        var actor = ActorContext.FromHttp(HttpContext);
        var doctorId = string.IsNullOrWhiteSpace(actor.ActorId) ? "" : actor.ActorId;
        return Ok(ApiResponse<IReadOnlyList<DoctorQueueItemDto>>.Ok(await service.GetDoctorQueue(doctorId, actor, Ip(), HttpContext.RequestAborted)));
    }

    [HttpGet("doctors/{doctorId}/queue")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<DoctorQueueItemDto>>>> DoctorQueue(string doctorId)
        => Ok(ApiResponse<IReadOnlyList<DoctorQueueItemDto>>.Ok(await service.GetDoctorQueue(doctorId, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted)));
}
