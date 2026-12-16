using System.Collections.Concurrent;
using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.Audit.DTOs;
using FydaHealth.Api.Modules.Audit.Models;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FaydHealth.Api.Shared.Auditing;

namespace FydaHealth.Api.Modules.Audit.Services;

public sealed class AuditService(
    IAuditLogger identityAuditLogger,
    InMemoryStore clinicalStore,
    IClinicalRecordsService clinicalService,
    TimeProvider timeProvider) : IAuditService
{
    private readonly ConcurrentQueue<AuditIngestEvent> _ingested = new();
    private readonly ConcurrentDictionary<Guid, AuditAlert> _alerts = new();
    private readonly ConcurrentDictionary<Guid, AuditExportDto> _exports = new();

    // ---------------------------------------------------------------- ingest

    public Task<AuditEventDto> IngestAsync(IngestAuditEventRequest request, CancellationToken cancellationToken = default)
    {
        var evt = new AuditIngestEvent
        {
            ActorId = request.ActorId,
            ActorRole = request.ActorRole,
            Action = request.Action ?? string.Empty,
            PatientUserId = request.PatientUserId,
            Detail = request.Detail,
            IpAddress = request.IpAddress,
            Source = request.Source ?? "unknown",
            OccurredAtUtc = request.OccurredAtUtc ?? timeProvider.GetUtcNow()
        };
        _ingested.Enqueue(evt);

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

        return Task.FromResult(new AuditEventDto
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
        });
    }

    // ---------------------------------------------------------------- query (merges three streams)

    public Task<AuditQueryResultDto> QueryAsync(
        Guid? patientId = null, Guid? actorId = null, Guid? facilityId = null,
        string? source = null, string? action = null,
        DateTimeOffset? from = null, DateTimeOffset? to = null,
        int page = 1, int pageSize = 100,
        CancellationToken cancellationToken = default)
    {
        if (page < 1) page = 1;
        if (pageSize is < 1 or > 500) pageSize = 100;

        var all = MergeAll().AsEnumerable();

        if (patientId is { } pid) all = all.Where(e => e.PatientId == pid);
        if (actorId is { } aid) all = all.Where(e => e.ActorId == aid);
        if (facilityId is { } fid) all = all.Where(e => e.FacilityId == fid);
        if (!string.IsNullOrWhiteSpace(source)) all = all.Where(e => e.Source.Equals(source, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(action)) all = all.Where(e => e.Action.Contains(action, StringComparison.OrdinalIgnoreCase));
        if (from is { } f) all = all.Where(e => e.OccurredAt >= f);
        if (to is { } t) all = all.Where(e => e.OccurredAt <= t);

        var ordered = all.OrderByDescending(e => e.OccurredAt).ToList();
        return Task.FromResult(new AuditQueryResultDto
        {
            Items = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            TotalCount = ordered.Count
        });
    }

    public Task<IntegrityCheckResultDto> CheckIntegrityAsync(CancellationToken cancellationToken = default)
    {
        var chainValid = clinicalService.VerifyAuditChain();
        return Task.FromResult(new IntegrityCheckResultDto
        {
            ClinicalAuditChainValid = chainValid,
            ClinicalAuditCount = clinicalStore.AuditLogs.Count,
            IdentityAuditCount = identityAuditLogger is InMemoryAuditLogger inMem ? inMem.Events.Count : 0,
            IngestedAuditCount = _ingested.Count,
            CheckedAtUtc = timeProvider.GetUtcNow()
        });
    }

    public Task<IReadOnlyList<AuditEventDto>> EmergencyAccessAsync(CancellationToken cancellationToken = default)
    {
        var results = MergeAll()
            .Where(e => e.Action.Equals("consent.emergency", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(e => e.OccurredAt)
            .ToList();
        return Task.FromResult<IReadOnlyList<AuditEventDto>>(results);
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

    public Task<AuditExportDto> CreateExportAsync(CreateAuditExportRequest request, CancellationToken cancellationToken = default)
    {
        var count = MergeAll().Count();
        var export = new AuditExportDto
        {
            ExportId = Guid.NewGuid(),
            Status = "Completed",
            DownloadUrl = $"/api/v1/audit/exports/{Guid.NewGuid()}/download",
            EventCount = count,
            RequestedAtUtc = timeProvider.GetUtcNow()
        };
        _exports[export.ExportId] = export;
        return Task.FromResult(export);
    }

    // ---------------------------------------------------------------- merge helper

    private IEnumerable<AuditEventDto> MergeAll()
    {
        // Stream 1: Dev 1 identity audit (InMemoryAuditLogger.Events)
        if (identityAuditLogger is InMemoryAuditLogger identity)
        {
            foreach (var e in identity.Events)
                yield return new AuditEventDto
                {
                    Id = e.Id,
                    OccurredAt = e.OccurredAt,
                    Source = "identity-consent",
                    Action = e.Action,
                    Outcome = e.Outcome,
                    ActorId = e.ActorId,
                    ActorRole = e.ActorRole,
                    PatientId = e.PatientId,
                    FacilityId = e.FacilityId,
                    ConsentId = e.ConsentId,
                    Details = e.Details
                };
        }

        // Stream 2: Dev 3 clinical audit (InMemoryStore.AuditLogs) — hash-chained
        lock (clinicalStore.SyncRoot)
        {
            foreach (var a in clinicalStore.AuditLogs)
            {
                yield return new AuditEventDto
                {
                    Id = a.AuditId,
                    OccurredAt = a.Timestamp,
                    Source = "clinical-records",
                    Action = a.Action,
                    Outcome = a.Result,
                    ActorRole = a.Actor,
                    Details = a.Resource,
                    IpAddress = a.IP
                };
            }
        }

        // Stream 3: Dev 4 ingested events
        foreach (var e in _ingested.ToArray())
            yield return new AuditEventDto
            {
                Id = e.Id,
                OccurredAt = e.OccurredAtUtc,
                Source = e.Source,
                Action = e.Action,
                Outcome = "success",
                ActorId = e.ActorId,
                ActorRole = e.ActorRole,
                PatientId = e.PatientUserId,
                Details = e.Detail,
                IpAddress = e.IpAddress
            };
    }

    private static bool IsSuspicious(AuditIngestEvent e) =>
        e.Action.Contains("fail", StringComparison.OrdinalIgnoreCase) ||
        e.Action.Contains("denied", StringComparison.OrdinalIgnoreCase) ||
        e.Action.Contains("unauthorized", StringComparison.OrdinalIgnoreCase);

    private static AuditAlertDto ToDto(AuditAlert a) => new()
    {
        AlertId = a.AlertId, Severity = a.Severity, Title = a.Title, Description = a.Description,
        Status = a.Status, RelatedEventId = a.RelatedEventId, PatientUserId = a.PatientUserId,
        AssignedTo = a.AssignedTo, CreatedAtUtc = a.CreatedAtUtc, UpdatedAtUtc = a.UpdatedAtUtc,
        ResolvedAtUtc = a.ResolvedAtUtc, ResolutionNote = a.ResolutionNote
    };
}