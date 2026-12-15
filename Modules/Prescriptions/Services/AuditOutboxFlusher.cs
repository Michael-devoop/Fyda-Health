using System.Text;
using System.Text.Json;
using FaydaHealth.Prescriptions.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// FR-606 durability: drains THIS module's audit outbox into Dev 5's audit API until the
/// events are accepted. Runs every 60 seconds, oldest-first, 50 events per pass. Failed
/// entries stay in the outbox with an incremented attempt counter and the last error
/// recorded — nothing is ever dropped, and an operator can see exactly what is pending.
/// </summary>
public class AuditOutboxFlusher(IServiceScopeFactory scopes, ILogger<AuditOutboxFlusher> logger)
    : BackgroundService
{
    private readonly TimeSpan _interval = TimeSpan.FromSeconds(60);
    private const int BatchSize = 50;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Audit outbox flusher started (interval {Seconds}s)", _interval.TotalSeconds);

        using var timer = new PeriodicTimer(_interval);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
                await FlushAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // shutdown — expected
            }
            catch (Exception ex)
            {
                logger.LogError("Audit outbox flush failed: {Error}", ex.Message);
            }
        }
    }

    private async Task FlushAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PrescriptionDbContext>();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<PrescriptionServiceClientsOptions>>().Value;
        var factory = scope.ServiceProvider.GetRequiredService<IHttpClientFactory>();

        var pending = await db.AuditOutbox
            .OrderBy(e => e.OccurredAtUtc)
            .Take(BatchSize)
            .ToListAsync(ct);

        if (pending.Count == 0) return;

        using var client = factory.CreateClient("prescription-outbox");
        client.BaseAddress = new Uri(options.AuditBaseUrl.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(Math.Max(1, options.TimeoutSeconds));

        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        var delivered = 0;

        foreach (var entry in pending)
        {
            ct.ThrowIfCancellationRequested();

            var payload = JsonSerializer.Serialize(new
            {
                entry.ActorId,
                entry.ActorRole,
                entry.Action,
                entry.PatientUserId,
                entry.Detail,
                entry.IpAddress,
                entry.Source,
                entry.OccurredAtUtc
            }, json);

            try
            {
                using var content = new StringContent(payload, Encoding.UTF8, "application/json");
                using var response = await client.PostAsync("api/v1/audit/events", content, ct);

                if (response.IsSuccessStatusCode)
                {
                    db.AuditOutbox.Remove(entry);
                    delivered++;
                }
                else
                {
                    entry.AttemptCount++;
                    entry.LastAttemptAtUtc = DateTime.UtcNow;
                    entry.LastError = $"HTTP {(int)response.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                entry.AttemptCount++;
                entry.LastAttemptAtUtc = DateTime.UtcNow;
                entry.LastError = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message;
            }
        }

        await db.SaveChangesAsync(ct);

        if (pending.Count > 0)
            logger.LogInformation("Audit outbox flush: {Delivered} delivered, {Pending} still pending this pass",
                delivered, pending.Count - delivered);
    }
}
