using FydaHealth.Api.Modules.Audit.DTOs;
using FydaHealth.Api.Modules.Audit.Services;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.Audit.Controllers;

[ApiController]
[Route("api/v1/audit")]
public sealed class AuditController(IAuditService audit) : ControllerBase
{
    private static readonly string[] AlertStatuses = ["Open", "Acknowledged", "Resolved"];

    private string Ip => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    /// <summary>
    /// Ingest an audit event from another module (Dev 4 Prescriptions/Pharmacy).
    /// Matches their AuditApiClient contract exactly. Returns 202 Accepted.
    /// Internal — no auth required for module-to-module ingest.
    /// </summary>
    [HttpPost("events")]
    [AllowAnonymous]
    public async Task<ActionResult<AuditEventDto>> Ingest([FromBody] IngestAuditEventRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Action))
            return BadRequest(new { message = "Action is required." });

        var evt = await audit.IngestAsync(request, cancellationToken);
        return Accepted(evt);
    }

    /// <summary>Query audit events (merged from all modules). Super Admin only.</summary>
    [HttpGet("events")]
    [Authorize(Roles = AuthorizationRoles.Admin)]
    public async Task<ActionResult<AuditQueryResultDto>> Query(
        [FromQuery] Guid? patientId, [FromQuery] Guid? actorId, [FromQuery] Guid? facilityId,
        [FromQuery] string? source, [FromQuery] string? action,
        [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 100,
        CancellationToken cancellationToken = default)
    {
        return Ok(await audit.QueryAsync(patientId, actorId, facilityId, source, action, from, to, page, pageSize, cancellationToken));
    }

    /// <summary>Integrity check across the audit chain. Super Admin only.</summary>
    [HttpGet("integrity")]
    [Authorize(Roles = AuthorizationRoles.Admin)]
    public async Task<ActionResult<IntegrityCheckResultDto>> Integrity(CancellationToken cancellationToken)
        => Ok(await audit.CheckIntegrityAsync(cancellationToken));

    /// <summary>Emergency-access audit events. Super Admin only.</summary>
    [HttpGet("emergency-access")]
    [Authorize(Roles = AuthorizationRoles.Admin)]
    public async Task<ActionResult<IReadOnlyList<AuditEventDto>>> EmergencyAccess(CancellationToken cancellationToken)
        => Ok(await audit.EmergencyAccessAsync(cancellationToken));

    [HttpGet("alerts")]
    [Authorize(Roles = AuthorizationRoles.Admin)]
    public async Task<ActionResult<IReadOnlyList<AuditAlertDto>>> Alerts(CancellationToken cancellationToken)
        => Ok(await audit.ListAlertsAsync(cancellationToken));

    [HttpPut("alerts/{alertId:guid}")]
    [Authorize(Roles = AuthorizationRoles.Admin)]
    public async Task<ActionResult<AuditAlertDto>> UpdateAlert(Guid alertId, [FromBody] UpdateAlertRequest request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.Status) && !AlertStatuses.Contains(request.Status.Trim(), StringComparer.Ordinal))
            return BadRequest(new { message = "Status must be Open, Acknowledged, or Resolved." });

        var result = await audit.UpdateAlertAsync(alertId, request, cancellationToken);
        return result is null ? NotFound(new { message = "Alert not found." }) : Ok(result);
    }

    [HttpPost("exports")]
    [Authorize(Roles = AuthorizationRoles.Admin)]
    public async Task<ActionResult<AuditExportDto>> Export([FromBody] CreateAuditExportRequest request, CancellationToken cancellationToken)
        => Ok(await audit.CreateExportAsync(request, cancellationToken));
}