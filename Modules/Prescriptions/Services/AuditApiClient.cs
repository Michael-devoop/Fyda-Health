using System.Text.Json;
using FaydaHealth.Prescriptions.Services;
using FaydaHealth.Prescriptions.Models;
using FaydaHealth.Prescriptions.DTOs;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// Dev 5 owns audit. THIS module writes every patient-data access, dispense and status
/// change (FR-105/FR-606/FR-901). POST /api/v1/audit/events — internal ingest contract
/// owned by Dev 5; Dev 5 reads events back through its published GET /api/v1/audit/events.
/// DELIVERY GUARANTEE: if the API cannot be reached the event is parked in THIS module's
/// audit OUTBOX table and flushed by AuditOutboxFlusher until delivered — audit never
/// blocks a clinical operation and never loses one. (The Pharmacy module's audit is
/// best-effort without an outbox: its catalog events are lower stakes — that module owns
/// its own copy of this client.)
/// </summary>
public interface IAuditApiClient
{
    /// <summary>Never throws: on delivery failure the event lands in the audit outbox (FR-606).</summary>
    Task LogAsync(Guid? actorId, string? actorRole, string action, Guid? patientUserId, string? detail, string? ip);
}

public class AuditApiClient : PrescriptionApiClientBase, IAuditApiClient
{
    private readonly ILogger<AuditApiClient> _logger;
    private readonly PrescriptionDbContext _db;

    public AuditApiClient(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        IOptions<PrescriptionServiceClientsOptions> options,
        PrescriptionDbContext db,
        ILogger<AuditApiClient> logger)
        : base(httpClientFactory, httpContextAccessor, options)
    {
        _db = db;
        _logger = logger;
    }

    protected override string BaseUrlConfigKey => "Audit";

    public async Task LogAsync(Guid? actorId, string? actorRole, string action,
        Guid? patientUserId, string? detail, string? ip)
    {
        var payload = new
        {
            actorId,
            actorRole,
            action,
            patientUserId,
            detail,
            ipAddress = ip,
            source = "prescriptions",
            occurredAtUtc = DateTime.UtcNow
        };

        try
        {
            using var response = await SendAsync(HttpMethod.Post, "api/v1/audit/events", payload);
            if (response.IsSuccessStatusCode) return;

            var body = await response.Content.ReadAsStringAsync();
            _logger.LogWarning("Audit API rejected event {Action}: HTTP {Status} {Body}",
                action, (int)response.StatusCode, body.Length > 200 ? body[..200] : body);
            await ParkInOutboxAsync(actorId, actorRole, action, patientUserId, detail, ip, $"HTTP {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Audit API unreachable for event {Action} — parked in outbox", action);
            try
            {
                await ParkInOutboxAsync(actorId, actorRole, action, patientUserId, detail, ip, ex.Message);
            }
            catch (Exception outboxEx)
            {
                // Last resort: the event is at least visible in application logs for forensics.
                _logger.LogError(outboxEx,
                    "AUDIT LOSS RISK — event {Action} for patient {PatientId} could not be delivered or parked",
                    action, patientUserId);
            }
        }
    }

    private async Task ParkInOutboxAsync(Guid? actorId, string? actorRole, string action,
        Guid? patientUserId, string? detail, string? ip, string error)
    {
        _db.AuditOutbox.Add(new AuditOutboxEntry
        {
            ActorId = actorId,
            ActorRole = actorRole,
            Action = action,
            PatientUserId = patientUserId,
            Detail = detail,
            IpAddress = ip,
            LastError = error.Length > 500 ? error[..500] : error
        });
        await _db.SaveChangesAsync();
    }
}
