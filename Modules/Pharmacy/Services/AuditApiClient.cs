using FaydaHealth.Pharmacy.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FaydaHealth.Pharmacy.Services;

/// <summary>Dev 5 owns audit — this module's ingest seam (catalog events only).</summary>
public interface IAuditApiClient
{
    /// <summary>Never throws: catalog audit is best-effort and never blocks an operation.</summary>
    Task LogAsync(Guid? actorId, string? actorRole, string action, string? detail, string? ip);
}

/// <summary>
/// Dev 5 owns audit. THIS module logs only drug-catalog events (create / update /
/// recall / stock commands, FR-901) and delivery is purely BEST-EFFORT: catalog events
/// that cannot be delivered are logged loudly and dropped — they never block an
/// operation. (The Prescription module has its own AuditApiClient WITH an outbox:
/// patient-data access must never be lost — FR-105/FR-606.)
/// POST /api/v1/audit/events — internal ingest contract owned by Dev 5.
/// </summary>
public class AuditApiClient : PharmacyApiClientBase, IAuditApiClient
{
    private readonly ILogger<AuditApiClient> _logger;

    public AuditApiClient(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        IOptions<PharmacyServiceClientsOptions> options,
        ILogger<AuditApiClient> logger)
        : base(httpClientFactory, httpContextAccessor, options)
    {
        _logger = logger;
    }

    protected override string BaseUrlConfigKey => "Audit";

    /// <summary>Never throws — a failing audit sink must never break the drug catalog.</summary>
    public async Task LogAsync(Guid? actorId, string? actorRole, string action, string? detail, string? ip)
    {
        var payload = new
        {
            actorId,
            actorRole,
            action,
            patientUserId = (Guid?)null,
            detail,
            ipAddress = ip,
            source = "pharmacy",
            occurredAtUtc = DateTime.UtcNow
        };

        try
        {
            using var response = await SendAsync(HttpMethod.Post, "api/v1/audit/events", payload);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Audit API rejected catalog event {Action}: HTTP {Status} {Body}",
                    action, (int)response.StatusCode, body.Length > 200 ? body[..200] : body);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Audit API unreachable — catalog event {Action} NOT delivered (best-effort)", action);
        }
    }
}
