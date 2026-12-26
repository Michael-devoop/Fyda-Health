using FydaHealth.Api.Modules.ClinicalRecords.Models;

namespace FydaHealth.Api.Modules.ClinicalRecords.Services;

/// <summary>
/// Remaining in-memory clinical data until Phase 7: notifications are persisted with
/// the notifications/audit module in the next phase. Core intake/clinical records,
/// the clinical audit chain, and laboratory orders/results are persisted in their
/// module PostgreSQL schemas.
/// </summary>
public sealed class InMemoryStore
{
    public object SyncRoot { get; } = new();
    public List<ClinicalNotification> Notifications { get; } = [];
}
