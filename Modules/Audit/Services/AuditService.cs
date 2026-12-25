using System.Collections.Concurrent;
using FydaHealth.Api.Modules.Audit.DTOs;
using FydaHealth.Api.Modules.Audit.Models;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FaydHealth.Api.Shared.Auditing;
using Microsoft.EntityFrameworkCore;

namespace FydaHealth.Api.Modules.Audit.Services;

public sealed class AuditService(
    IDbContextFactory<AuditDbContext> auditDbFactory,
    IDbContextFactory<ClinicalDbContext> clinicalDbFactory,
    TimeProvider timeProvider) : IAuditService
{
    private readonly ConcurrentDictionary<Guid, AuditAlert> _alerts = new();
    private readonly ConcurrentDictionary<Guid, AuditExportDto> _exports = new();

    // ---------------------------------------------------------------- ingest

    public async Task<AuditEventDto> IngestAsync(IngestAuditEventRequest request, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var evt = new AuditIngestEvent
        {
            ActorId = request.ActorId,
            ActorRole = request.ActorRole,
            Action = request.Action ?? string.Empty,
            PatientUserId = request.PatientUserId,
            Detail = request.Detail,
            IpAddress = request.IpAddress,
            Source = request.Source ?? "unknown",
            OccurredAtUtc = request.OccurredAtUtc ?? now,
            ReceivedAtUtc = now
        };

        await using (var db = await auditDbFactory.CreateDbContextAsync(cancellationToken))
        {
            db.AuditEvents.Add(new AuditEventRecord
            {
                Id = evt.Id,
                OccurredAtUtc = evt.OccurredAtUtc,
                ReceivedAtUtc = evt.ReceivedAtUtc,
                Source = evt.Source,
                Action = evt.Action,
                Outcome = "success",
                ActorId = evt.ActorId,
                ActorRole = evt.ActorRole,
                PatientId = evt.PatientUserId,
                Details = evt.Detail,
                IpAddress = evt.IpAddress
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        // Auto-alert on suspicious outcomes — stored under the alert's own AlertId
        if (IsSuspicious(evt))
        {
            var alert = new AuditAlert
            {
                Severity = "High",
                Title = $"Suspicious activity: {evt.Action}",
                Description = evt.Detail ?? $"Action '{evt.Action}' from source '{evt.Source}'.",
                RelatedEventId = evt.Id,
                PatientUserId = evt.PatientUserId,
                CreatedAtUtc = timeProvider.GetUtcNow()
            };
            _alerts[alert.AlertId] = alert;
        }

        return new AuditEventDto
        {
            Id = evt.Id,
            OccurredAt = evt.OccurredAtUtc,
            Source = evt.Source,
            Action = evt.Action,
            Outcome = "ingested",
            ActorId = evt.ActorId,
            ActorRole = evt.ActorRole,
            PatientId = evt.PatientUserId,
            Details = evt.Detail,
            IpAddress = evt.IpAddress
        };
    }

    // ---------------------------------------------------------------- query (merges persisted audit + clinical chain)

    public async Task<AuditQueryResultDto> QueryAsync(
        Guid? patientId = null, Guid? actorId = null, Guid? facilityId = null,
        string? source = null, string? action = null,
        DateTimeOffset? from = null, DateTimeOffset? to = null,
        int page = 1, int pageSize = 100,
        CancellationToken cancellationToken = default)
    {
        if (page < 1) page = 1;
        if (pageSize is < 1 or > 500) pageSize = 100;

        await using var db = await auditDbFactory.CreateDbContextAsync(cancellationToken);
        var query = ApplyFilters(
            db.AuditEvents.AsNoTracking(),
            patientId, actorId, facilityId, source, action, from, to);

        var persisted = await query.ToListAsync(cancellationToken);
        var clinicalEvents = await GetClinicalEventsAsync(cancellationToken);
        var merged = persisted
            .Select(ToDto)
            .Concat(clinicalEvents)
            .Where(e => Matches(e, patientId, actorId, facilityId, source, action, from, to))
            .OrderByDescending(e => e.OccurredAt)
            .ToList();

        return new AuditQueryResultDto
        {
            Items = merged.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            TotalCount = merged.Count
        };
    }

    public async Task<IntegrityCheckResultDto> CheckIntegrityAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await auditDbFactory.CreateDbContextAsync(cancellationToken);
        var identityAuditCount = await db.AuditEvents
            .CountAsync(e => e.Source == AuditSources.IdentityConsent, cancellationToken);
        var ingestedAuditCount = await db.AuditEvents
            .CountAsync(e => e.Source != AuditSources.IdentityConsent, cancellationToken);

        await using var clinicalDb = await clinicalDbFactory.CreateDbContextAsync(cancellationToken);
        var clinicalLogs = await clinicalDb.AuditLogs
            .AsNoTracking()
            .OrderBy(audit => audit.Sequence)
            .ToListAsync(cancellationToken);
        var chainValid = ClinicalAuditChain.Verify(clinicalLogs);
        var clinicalAuditCount = clinicalLogs.Count;

        return new IntegrityCheckResultDto
        {
            ClinicalAuditChainValid = chainValid,
            ClinicalAuditCount = clinicalAuditCount,
            IdentityAuditCount = identityAuditCount,
            IngestedAuditCount = ingestedAuditCount,
            CheckedAtUtc = timeProvider.GetUtcNow()
        };
    }

    public async Task<IReadOnlyList<AuditEventDto>> EmergencyAccessAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await auditDbFactory.CreateDbContextAsync(cancellationToken);
        var persisted = await db.AuditEvents
            .AsNoTracking()
            .Where(e => e.Action.ToLower() == "consent.emergency")
            .ToListAsync(cancellationToken);

        var clinicalEvents = await GetClinicalEventsAsync(cancellationToken);
        var results = persisted
            .Select(ToDto)
            .Concat(clinicalEvents.Where(e => e.Action.Equals("consent.emergency", StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(e => e.OccurredAt)
            .ToList();
        return results;
    }

    // ---------------------------------------------------------------- alerts

    public Task<IReadOnlyList<AuditAlertDto>> ListAlertsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<AuditAlertDto>>(_alerts.Values
            .OrderByDescending(a => a.CreatedAtUtc).Select(ToDto).ToList());

    public Task<AuditAlertDto?> UpdateAlertAsync(Guid alertId, UpdateAlertRequest request, CancellationToken cancellationToken = default)
    {
        if (!_alerts.TryGetValue(alertId, out var alert)) return Task.FromResult<AuditAlertDto?>(null);
        if (!string.IsNullOrWhiteSpace(request.Status)) alert.Status = request.Status.Trim();
        if (request.AssignedTo is not null) alert.AssignedTo = request.AssignedTo;
        if (request.ResolutionNote is not null) alert.ResolutionNote = request.ResolutionNote;
        alert.UpdatedAtUtc = timeProvider.GetUtcNow();
        if (alert.Status.Equals("Resolved", StringComparison.OrdinalIgnoreCase))
            alert.ResolvedAtUtc ??= timeProvider.GetUtcNow();
        return Task.FromResult<AuditAlertDto?>(ToDto(alert));
    }

    public Task<AuditAlertDto> CreateAlertAsync(AuditAlert alert, CancellationToken cancellationToken = default)
    {
        _alerts[alert.AlertId] = alert;
        return Task.FromResult(ToDto(alert));
    }

    // ---------------------------------------------------------------- exports (stub)

    public async Task<AuditExportDto> CreateExportAsync(CreateAuditExportRequest request, CancellationToken cancellationToken = default)
    {
        await using var db = await auditDbFactory.CreateDbContextAsync(cancellationToken);
        var persistedCount = await db.AuditEvents.CountAsync(cancellationToken);
        await using var clinicalDb = await clinicalDbFactory.CreateDbContextAsync(cancellationToken);
        var clinicalCount = await clinicalDb.AuditLogs.CountAsync(cancellationToken);
        var export = new AuditExportDto
        {
            ExportId = Guid.NewGuid(),
            Status = "Completed",
            DownloadUrl = $"/api/v1/audit/exports/{Guid.NewGuid()}/download",
            EventCount = persistedCount + clinicalCount,
            RequestedAtUtc = timeProvider.GetUtcNow()
        };
        _exports[export.ExportId] = export;
        return export;
    }

    // ---------------------------------------------------------------- helpers

    private static IQueryable<AuditEventRecord> ApplyFilters(
        IQueryable<AuditEventRecord> query,
        Guid? patientId, Guid? actorId, Guid? facilityId,
        string? source, string? action,
        DateTimeOffset? from, DateTimeOffset? to)
    {
        if (patientId is { } pid) query = query.Where(e => e.PatientId == pid);
        if (actorId is { } aid) query = query.Where(e => e.ActorId == aid);
        if (facilityId is { } fid) query = query.Where(e => e.FacilityId == fid);
        if (!string.IsNullOrWhiteSpace(source))
        {
            var normalizedSource = source.Trim().ToLowerInvariant();
            query = query.Where(e => e.Source.ToLower() == normalizedSource);
        }
        if (!string.IsNullOrWhiteSpace(action))
        {
            var normalizedAction = action.Trim().ToLowerInvariant();
            query = query.Where(e => e.Action.ToLower().Contains(normalizedAction));
        }
        if (from is { } fromUtc) query = query.Where(e => e.OccurredAtUtc >= fromUtc);
        if (to is { } toUtc) query = query.Where(e => e.OccurredAtUtc <= toUtc);
        return query;
    }

    private static bool Matches(
        AuditEventDto e,
        Guid? patientId, Guid? actorId, Guid? facilityId,
        string? source, string? action,
        DateTimeOffset? from, DateTimeOffset? to)
    {
        if (patientId is { } pid && e.PatientId != pid) return false;
        if (actorId is { } aid && e.ActorId != aid) return false;
        if (facilityId is { } fid && e.FacilityId != fid) return false;
        if (!string.IsNullOrWhiteSpace(source) && !e.Source.Equals(source.Trim(), StringComparison.OrdinalIgnoreCase)) return false;
        if (!string.IsNullOrWhiteSpace(action) && !e.Action.Contains(action.Trim(), StringComparison.OrdinalIgnoreCase)) return false;
        if (from is { } fromUtc && e.OccurredAt < fromUtc) return false;
        if (to is { } toUtc && e.OccurredAt > toUtc) return false;
        return true;
    }

    private async Task<IReadOnlyList<AuditEventDto>> GetClinicalEventsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await clinicalDbFactory.CreateDbContextAsync(cancellationToken);
        var logs = await db.AuditLogs
            .AsNoTracking()
            .OrderBy(audit => audit.Sequence)
            .ToListAsync(cancellationToken);
        return logs
            .Select(a => new AuditEventDto
            {
                Id = a.AuditId,
                OccurredAt = a.Timestamp,
                Source = AuditSources.ClinicalRecords,
                Action = a.Action,
                Outcome = a.Result,
                ActorRole = a.Actor,
                Details = a.Resource,
                IpAddress = a.IP
            })
            .ToList();
    }

    private static bool IsSuspicious(AuditIngestEvent e) =>
        e.Action.Contains("fail", StringComparison.OrdinalIgnoreCase) ||
        e.Action.Contains("denied", StringComparison.OrdinalIgnoreCase) ||
        e.Action.Contains("unauthorized", StringComparison.OrdinalIgnoreCase);

    private static AuditEventDto ToDto(AuditEventRecord e) => new()
    {
        Id = e.Id,
        OccurredAt = e.OccurredAtUtc,
        Source = e.Source,
        Action = e.Action,
        Outcome = e.Outcome,
        ActorId = e.ActorId,
        ActorRole = e.ActorRole,
        PatientId = e.PatientId,
        FacilityId = e.FacilityId,
        ConsentId = e.ConsentId,
        Details = e.Details,
        IpAddress = e.IpAddress
    };

    private static AuditAlertDto ToDto(AuditAlert a) => new()
    {
        AlertId = a.AlertId, Severity = a.Severity, Title = a.Title, Description = a.Description,
        Status = a.Status, RelatedEventId = a.RelatedEventId, PatientUserId = a.PatientUserId,
        AssignedTo = a.AssignedTo, CreatedAtUtc = a.CreatedAtUtc, UpdatedAtUtc = a.UpdatedAtUtc,
        ResolvedAtUtc = a.ResolvedAtUtc, ResolutionNote = a.ResolutionNote
    };
}
