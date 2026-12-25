using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.Laboratory.Models;

namespace FydaHealth.Api.Modules.ClinicalRecords.Services;

/// <summary>
/// Remaining in-memory clinical data until Phase 6 (laboratory schema and FHIR/legacy
/// integration) and Phase 7 (notifications). Core intake/clinical records and the
/// clinical audit chain are persisted in the `clinical` PostgreSQL schema.
/// </summary>
public sealed class InMemoryStore
{
    public object SyncRoot { get; } = new();
    public List<LabOrder> LabOrders { get; } = [];
    public List<LabResult> LabResults { get; } = [];
    public List<ClinicalNotification> Notifications { get; } = [];
}
