using FydaHealth.Api.Modules.Audit.DTOs;
using FydaHealth.Api.Modules.Audit.Services;

namespace FaydaHealth.Pharmacy.Services;

/// <summary>
/// In-process audit adapter for the single-host deployment. Catalog audit stays
/// best-effort as designed: a failure is logged and never blocks a drug-catalog command.
/// </summary>
public sealed class InProcessAuditApiClient(
    IAuditService auditService,
    ILogger<InProcessAuditApiClient> logger) : IAuditApiClient
{
    public async Task LogAsync(Guid? actorId, string? actorRole, string action, string? detail, string? ip)
    {
        try
        {
            await auditService.IngestAsync(new IngestAuditEventRequest
            {
                ActorId = actorId,
                ActorRole = actorRole,
                Action = action,
                PatientUserId = null,
                Detail = detail,
                IpAddress = ip,
                Source = "pharmacy"
            });
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex,
                "Audit ingest failed — catalog event {Action} NOT delivered (best-effort)",
                action);
        }
    }
}
