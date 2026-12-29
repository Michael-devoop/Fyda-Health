using FaydaHealth.Prescriptions.Services;
using FaydaHealth.Prescriptions.Models;
using FaydaHealth.Prescriptions.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// Hosted worker (a background service — still part of this module's Services layer):
/// every 30 seconds it auto-cancels Open / PartiallyDispensed prescriptions past their
/// ExpiresAtUtc (with a distinguishing reason) so the four FR-503 statuses stay truthful
/// without a request coming in. Every status change is permanently logged (FR-606)
/// through the audit API client (with outbox fallback) and pushed to the portal (FR-508).
/// The lazy on-dispense check in DispensingService stays as the safety net.
/// New scope per run: injecting PrescriptionDbContext directly into a BackgroundService
/// throws at startup (the scoped-in-singleton trap).
/// </summary>
public class PrescriptionExpiryService(IServiceScopeFactory scopes, ILogger<PrescriptionExpiryService> logger)
    : BackgroundService
{
    private readonly TimeSpan _interval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Prescription expiry sweeper started (interval {Seconds}s)", _interval.TotalSeconds);

        using var timer = new PeriodicTimer(_interval);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
                await CancelOverduePrescriptionsAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // shutdown — expected
            }
            catch (Exception ex)
            {
                // A failed sweep must never kill the worker (a dead worker inside a
                // healthy process is invisible); log and continue.
                logger.LogError("Expiry sweep failed: {Error}", ex.Message);
            }
        }
    }

    private async Task CancelOverduePrescriptionsAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PrescriptionDbContext>();
        var audit = scope.ServiceProvider.GetRequiredService<IAuditApiClient>();
        var notifications = scope.ServiceProvider.GetRequiredService<INotificationApiClient>();
        var hub = scope.ServiceProvider.GetRequiredService<IHubPusher>();

        var now = DateTime.UtcNow;

        // Lock only the overdue rows currently not held by another writer/instance
        // (SKIP LOCKED). A dispense that grabs the same row first wins; this sweep
        // rechecks status under the lock before cancelling.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var overdue = await db.Prescriptions
            .FromSqlInterpolated($"""
                SELECT * FROM prescriptions.prescriptions
                WHERE status IN ('Open', 'PartiallyDispensed')
                  AND expires_at_utc <= {now}
                ORDER BY expires_at_utc
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(ct);

        if (overdue.Count == 0)
        {
            await transaction.CommitAsync(ct);
            return;
        }

        foreach (var prescription in overdue)
        {
            prescription.Status = PrescriptionStatus.Cancelled;
            prescription.CancelledAtUtc = now;
            prescription.CancellationReason = $"Auto-cancelled: expired on {prescription.ExpiresAtUtc:u}";
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        // Events/notifications happen after commit so the row locks are released first.
        foreach (var prescription in overdue)
        {
            await audit.LogAsync(null, "System", "PrescriptionExpired", prescription.PatientId,
                $"Prescription {prescription.Id} expired at {prescription.ExpiresAtUtc:u} (sweeper)", ip: null);

            await notifications.PushAsync(prescription.PatientId, "InApp",
                "Prescription expired",
                "One of your prescriptions passed its expiry date and can no longer be dispensed.");

            await hub.PushToUserAsync(prescription.PatientId, PrescriptionMapper.Events.PrescriptionExpired,
                new { prescriptionId = prescription.Id, expiredAtUtc = prescription.ExpiresAtUtc });
        }

        logger.LogInformation("Expiry sweep auto-cancelled {Count} prescription(s)", overdue.Count);
    }
}
