using FydaHealth.Api.Modules.Audit.DTOs;
using FydaHealth.Api.Modules.Audit.Services;
using FaydaHealth.Prescriptions.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// FR-606 durability: drains THIS module's audit outbox into the audit module until the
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
        var auditService = scope.ServiceProvider.GetRequiredService<IAuditService>();

        var pending = await db.AuditOutbox
            .OrderBy(e => e.OccurredAtUtc)
            .Take(BatchSize)
            .ToListAsync(ct);

        if (pending.Count == 0) return;

        var delivered = 0;

        foreach (var entry in pending)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                await auditService.IngestAsync(new IngestAuditEventRequest
                {
                    ActorId = entry.ActorId,
                    ActorRole = entry.ActorRole,
                    Action = entry.Action,
                    PatientUserId = entry.PatientUserId,
                    Detail = entry.Detail,
                    IpAddress = entry.IpAddress,
                    Source = entry.Source,
                    OccurredAtUtc = entry.OccurredAtUtc
                }, ct);

                db.AuditOutbox.Remove(entry);
                delivered++;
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
