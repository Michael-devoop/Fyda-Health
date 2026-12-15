using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.Intake.Models;
using FydaHealth.Api.Modules.Laboratory.Models;

namespace FydaHealth.Api.Modules.ClinicalRecords.Services;

public sealed class InMemoryStore
{
    public object SyncRoot { get; } = new();
    public List<Patient> Patients { get; } = [];
    public List<PatientConsent> Consents { get; } = [];
    public List<FacilityHistory> FacilityHistories { get; } = [];
    public List<Encounter> Encounters { get; } = [];
    public List<VisitVitals> Vitals { get; } = [];
    public List<ClinicalEntry> ClinicalEntries { get; } = [];
    public List<Addendum> Addenda { get; } = [];
    public List<VisitAttachment> Attachments { get; } = [];
    public List<LabOrder> LabOrders { get; } = [];
    public List<LabResult> LabResults { get; } = [];
    public List<ClinicalNotification> Notifications { get; } = [];
    public List<AuditLog> AuditLogs { get; } = [];
}
