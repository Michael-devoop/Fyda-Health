using FydaHealth.Api.Models;

namespace FydaHealth.Api.Services;

public sealed class InMemoryStore
{
    public object SyncRoot { get; } = new();
    public List<Patient> Patients { get; } = [];
    public List<Encounter> Encounters { get; } = [];
    public List<ClinicalEntry> ClinicalEntries { get; } = [];
    public List<Addendum> Addenda { get; } = [];
    public List<LabOrder> LabOrders { get; } = [];
    public List<LabResult> LabResults { get; } = [];
    public List<AuditLog> AuditLogs { get; } = [];
}
