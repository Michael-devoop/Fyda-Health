using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FydaHealth.Api.Common;
using FydaHealth.Api.DTOs;
using FydaHealth.Api.Models;

namespace FydaHealth.Api.Services.ClinicalRecordsService;

public sealed class ClinicalRecordsService(InMemoryStore store) : IClinicalRecordsService
{
    public EncounterDto CreateEncounter(CreateEncounterRequest request)
    {
        ValidateRequired(request.PatientId != Guid.Empty, "Patient ID is required.");
        ValidateText(request.DoctorId, "Doctor ID");
        ValidateText(request.FacilityId, "Facility ID");
        lock (store.SyncRoot)
        {
            if (store.Patients.All(patient => patient.PatientId != request.PatientId))
                throw new ClinicalRecordException(404, "Patient not found.");
            var encounter = new Encounter { PatientId = request.PatientId, DoctorId = request.DoctorId.Trim(), FacilityId = request.FacilityId.Trim() };
            store.Encounters.Add(encounter);
            AppendAudit("system", "EncounterCreated", encounter.EncounterId.ToString(), "", "Success", DateTimeOffset.UtcNow);
            return ToDto(encounter);
        }
    }

    public ClinicalEntryDto CreateEntry(Guid encounterId, CreateClinicalEntryRequest request, string ip)
    {
        ValidateRequired(encounterId != Guid.Empty, "Encounter ID is required.");
        ValidateText(request.Type, "Entry type"); ValidateText(request.Content, "Content"); ValidateText(request.AuthorId, "Author ID"); ValidateText(request.FacilityId, "Facility ID");
        lock (store.SyncRoot)
        {
            RequireEncounter(encounterId);
            var previous = store.ClinicalEntries.LastOrDefault()?.Hash ?? string.Empty;
            var entry = new ClinicalEntry { EncounterId = encounterId, Type = request.Type.Trim(), Content = request.Content.Trim(), AuthorId = request.AuthorId.Trim(), FacilityId = request.FacilityId.Trim(), PrevHash = previous };
            entry = entry with { Hash = Hash(string.Join("|", entry.EntryId, entry.EncounterId, entry.Type, entry.Content, entry.AuthorId, entry.FacilityId, entry.CreatedAt.ToUniversalTime().ToString("O"), entry.PrevHash)) };
            store.ClinicalEntries.Add(entry);
            AppendAudit(entry.AuthorId, "ClinicalEntryCreated", entry.EntryId.ToString(), ip, "Success", entry.CreatedAt);
            return ToDto(entry);
        }
    }

    public LabOrderDto CancelLabOrder(Guid orderId, string actor, string ip)
    {
        ValidateText(actor, "Actor");
        lock (store.SyncRoot)
        {
            var order = store.LabOrders.FirstOrDefault(item => item.OrderId == orderId) ?? throw new ClinicalRecordException(404, "Lab order not found.");
            if (order.Status != LabOrderStatus.Ordered) throw new ClinicalRecordException(409, "Only ordered lab tests can be cancelled.");
            order.Status = LabOrderStatus.Cancelled;
            var encounter = RequireEncounter(order.EncounterId);
            if (store.LabOrders.Where(item => item.EncounterId == order.EncounterId).All(item => item.Status is LabOrderStatus.Completed or LabOrderStatus.Cancelled)) encounter.Status = EncounterStatus.AwaitingDoctor;
            AppendAudit(actor.Trim(), "LabOrderCancelled", orderId.ToString(), ip, "Success", DateTimeOffset.UtcNow);
            return ToDto(order);
        }
    }

    public IReadOnlyList<ClinicalEntryDto> GetEntries(Guid encounterId, string ip)
    {
        lock (store.SyncRoot)
        {
            RequireEncounter(encounterId);
            AppendAudit("system", "ClinicalEntryRead", encounterId.ToString(), ip, "Success", DateTimeOffset.UtcNow);
            return store.ClinicalEntries.Where(entry => entry.EncounterId == encounterId).OrderBy(entry => entry.CreatedAt).Select(ToDto).ToList();
        }
    }

    public ClinicalEntryDto GetEntry(Guid entryId, string ip)
    {
        lock (store.SyncRoot)
        {
            var entry = RequireEntry(entryId);
            AppendAudit("system", "ClinicalEntryRead", entryId.ToString(), ip, "Success", DateTimeOffset.UtcNow);
            return ToDto(entry);
        }
    }

    public AddendumDto CreateAddendum(Guid entryId, CreateAddendumRequest request, string ip)
    {
        ValidateText(request.Content, "Content"); ValidateText(request.AuthorId, "Author ID"); ValidateText(request.FacilityId, "Facility ID");
        lock (store.SyncRoot)
        {
            RequireEntry(entryId);
            var addendum = new Addendum { TargetEntryId = entryId, Content = request.Content.Trim(), AuthorId = request.AuthorId.Trim(), FacilityId = request.FacilityId.Trim() };
            store.Addenda.Add(addendum);
            AppendAudit(addendum.AuthorId, "AddendumCreated", addendum.AddendumId.ToString(), ip, "Success", addendum.CreatedAt);
            return ToDto(addendum);
        }
    }

    public IReadOnlyList<AddendumDto> GetAddenda(Guid entryId, string ip)
    {
        lock (store.SyncRoot)
        {
            RequireEntry(entryId);
            AppendAudit("system", "AddendumRead", entryId.ToString(), ip, "Success", DateTimeOffset.UtcNow);
            return store.Addenda.Where(item => item.TargetEntryId == entryId).OrderBy(item => item.CreatedAt).Select(ToDto).ToList();
        }
    }

    public LabOrderDto CreateLabOrder(Guid encounterId, CreateLabOrderRequest request, string ip)
    {
        ValidateText(request.DoctorId, "Doctor ID"); ValidateText(request.Test, "Test");
        lock (store.SyncRoot)
        {
            var encounter = RequireEncounter(encounterId);
            if (!encounter.DoctorId.Equals(request.DoctorId.Trim(), StringComparison.OrdinalIgnoreCase)) throw new ClinicalRecordException(403, "Doctor is not assigned to this encounter.");
            if (encounter.Status == EncounterStatus.Closed) throw new ClinicalRecordException(409, "Closed encounters cannot receive lab orders.");
            var order = new LabOrder { EncounterId = encounterId, DoctorId = request.DoctorId.Trim(), Test = request.Test.Trim() };
            store.LabOrders.Add(order); AppendAudit(order.DoctorId, "LabOrderCreated", order.OrderId.ToString(), ip, "Success", order.OrderedAt);
            return ToDto(order);
        }
    }

    public IReadOnlyList<LabOrderDto> GetLabOrders(LabOrderStatus? status, string ip)
    {
        lock (store.SyncRoot)
        {
            var orders = store.LabOrders.Where(order => status is null || order.Status == status).OrderBy(order => order.OrderedAt).Select(ToDto).ToList();
            AppendAudit("system", "LabWorklistRead", "lab-orders", ip, "Success", DateTimeOffset.UtcNow);
            return orders;
        }
    }

    public LabResultDto SubmitLabResult(Guid orderId, SubmitLabResultRequest request, string ip)
    {
        ValidateText(request.TechnicianId, "Technician ID"); ValidateText(request.Value, "Value"); ValidateText(request.Unit, "Unit"); ValidateText(request.RefRange, "Reference range");
        lock (store.SyncRoot)
        {
            var order = store.LabOrders.FirstOrDefault(item => item.OrderId == orderId) ?? throw new ClinicalRecordException(404, "Lab order not found.");
            if (order.Status == LabOrderStatus.Cancelled) throw new ClinicalRecordException(409, "Cancelled lab orders cannot receive results.");
            if (store.LabResults.Any(result => result.OrderId == orderId)) throw new ClinicalRecordException(409, "A result has already been submitted for this order.");
            var result = new LabResult { OrderId = order.OrderId, EncounterId = order.EncounterId, DoctorId = order.DoctorId, TechnicianId = request.TechnicianId.Trim(), Test = order.Test, Value = request.Value.Trim(), Unit = request.Unit.Trim(), RefRange = request.RefRange.Trim(), ReportUri = request.ReportUri?.Trim() };
            result = result with { Hash = Hash(JsonSerializer.Serialize(result)) };
            store.LabResults.Add(result); order.Status = LabOrderStatus.Completed;
            var encounter = RequireEncounter(order.EncounterId);
            if (store.LabOrders.Where(item => item.EncounterId == order.EncounterId).All(item => item.Status == LabOrderStatus.Completed || item.Status == LabOrderStatus.Cancelled)) encounter.Status = EncounterStatus.AwaitingDoctor;
            AppendAudit(result.TechnicianId, "LabResultCreated", result.LabId.ToString(), ip, "Success", result.RecordedAt);
            return ToDto(result);
        }
    }

    public PagedResult<AuditLogDto> GetAuditLogs(string? actor, string? action, string? resource, DateTimeOffset? from, DateTimeOffset? to, string? result, int page, int pageSize)
    {
        ValidateDates(from, to); (page, pageSize) = NormalizePage(page, pageSize);
        lock (store.SyncRoot)
        {
            var query = FilterAudits(actor, action, resource, from, to, result); var total = query.Count();
            return new PagedResult<AuditLogDto> { Items = query.OrderByDescending(item => item.Timestamp).Skip((page - 1) * pageSize).Take(pageSize).Select(ToDto).ToList(), Page = page, PageSize = pageSize, TotalCount = total };
        }
    }

    public AuditLogDto GetAuditLog(Guid auditId)
    {
        lock (store.SyncRoot) return ToDto(store.AuditLogs.FirstOrDefault(item => item.AuditId == auditId) ?? throw new ClinicalRecordException(404, "Audit log not found."));
    }

    public PagedResult<RecordSearchResultDto> SearchRecords(string? faydaId, Guid? encounterId, string? facilityId, string? authorId, string? recordType, DateTimeOffset? from, DateTimeOffset? to, int page, int pageSize)
    {
        ValidateDates(from, to); (page, pageSize) = NormalizePage(page, pageSize);
        lock (store.SyncRoot)
        {
            if (!string.IsNullOrWhiteSpace(faydaId) && store.Patients.All(patient => !patient.FaydaId.Equals(faydaId.Trim(), StringComparison.OrdinalIgnoreCase)))
                throw new ClinicalRecordException(404, "Patient not found.");
            var encounterIds = store.Encounters.Where(encounter => (!encounterId.HasValue || encounter.EncounterId == encounterId) && (string.IsNullOrWhiteSpace(faydaId) || store.Patients.Any(patient => patient.PatientId == encounter.PatientId && patient.FaydaId.Equals(faydaId.Trim(), StringComparison.OrdinalIgnoreCase)))).Select(encounter => encounter.EncounterId).ToHashSet();
            var records = new List<RecordSearchResultDto>();
            if (recordType is null or "ClinicalEntry" or "Note") records.AddRange(store.ClinicalEntries.Where(item => encounterIds.Contains(item.EncounterId) && Match(item.FacilityId, facilityId) && Match(item.AuthorId, authorId) && InRange(item.CreatedAt, from, to)).Select(item => new RecordSearchResultDto { RecordType = "ClinicalEntry", RecordId = item.EntryId, EncounterId = item.EncounterId, FacilityId = item.FacilityId, AuthorId = item.AuthorId, CreatedAt = item.CreatedAt, Record = ToDto(item) }));
            if (recordType is null or "Addendum") records.AddRange(store.Addenda.Where(item => store.ClinicalEntries.Any(entry => entry.EntryId == item.TargetEntryId && encounterIds.Contains(entry.EncounterId) && Match(entry.FacilityId, facilityId)) && Match(item.FacilityId, facilityId) && Match(item.AuthorId, authorId) && InRange(item.CreatedAt, from, to)).Select(item => { var entry = store.ClinicalEntries.First(entry => entry.EntryId == item.TargetEntryId); return new RecordSearchResultDto { RecordType = "Addendum", RecordId = item.AddendumId, EncounterId = entry.EncounterId, FacilityId = item.FacilityId, AuthorId = item.AuthorId, CreatedAt = item.CreatedAt, Record = ToDto(item) }; }));
            if (recordType is null or "LabResult") records.AddRange(store.LabResults.Where(item => encounterIds.Contains(item.EncounterId) && Match(store.Encounters.First(encounter => encounter.EncounterId == item.EncounterId).FacilityId, facilityId) && Match(item.DoctorId, authorId) && InRange(item.RecordedAt, from, to)).Select(item => new RecordSearchResultDto { RecordType = "LabResult", RecordId = item.LabId, EncounterId = item.EncounterId, FacilityId = store.Encounters.First(encounter => encounter.EncounterId == item.EncounterId).FacilityId, AuthorId = item.DoctorId, CreatedAt = item.RecordedAt, Record = ToDto(item) }));
            var ordered = records.OrderByDescending(item => item.CreatedAt).ThenBy(item => item.RecordId).ToList();
            AppendAudit("system", "RecordSearch", "records", "", "Success", DateTimeOffset.UtcNow);
            return new PagedResult<RecordSearchResultDto> { Items = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList(), Page = page, PageSize = pageSize, TotalCount = ordered.Count };
        }
    }

    public bool VerifyAuditChain()
    {
        lock (store.SyncRoot) { var previous = string.Empty; foreach (var audit in store.AuditLogs) { if (audit.PrevHash != previous || audit.Hash != AuditHash(audit)) return false; previous = audit.Hash; } return true; }
    }

    private IEnumerable<AuditLog> FilterAudits(string? actor, string? action, string? resource, DateTimeOffset? from, DateTimeOffset? to, string? result) => store.AuditLogs.Where(item => Match(item.Actor, actor) && Match(item.Action, action) && Match(item.Resource, resource) && Match(item.Result, result) && InRange(item.Timestamp, from, to));
    private void AppendAudit(string actor, string action, string resource, string ip, string result, DateTimeOffset timestamp) { var audit = new AuditLog { Actor = actor, Action = action, Resource = resource, IP = ip, Result = result, Timestamp = timestamp, PrevHash = store.AuditLogs.LastOrDefault()?.Hash ?? string.Empty }; store.AuditLogs.Add(audit with { Hash = AuditHash(audit) }); }
    private static string AuditHash(AuditLog item) => Hash(string.Join("|", item.AuditId, item.Actor, item.Action, item.Resource, item.Timestamp.ToUniversalTime().ToString("O"), item.IP, item.Result, item.PrevHash));
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    private Encounter RequireEncounter(Guid id) => store.Encounters.FirstOrDefault(item => item.EncounterId == id) ?? throw new ClinicalRecordException(404, "Encounter not found.");
    private ClinicalEntry RequireEntry(Guid id) => store.ClinicalEntries.FirstOrDefault(item => item.EntryId == id) ?? throw new ClinicalRecordException(404, "Clinical entry not found.");
    private static void ValidateText(string? value, string name) { if (string.IsNullOrWhiteSpace(value)) throw new ClinicalRecordException(400, $"{name} is required."); }
    private static void ValidateRequired(bool valid, string message) { if (!valid) throw new ClinicalRecordException(400, message); }
    private static void ValidateDates(DateTimeOffset? from, DateTimeOffset? to) { if (from.HasValue && to.HasValue && from > to) throw new ClinicalRecordException(400, "Start date must not be after end date."); }
    private static (int, int) NormalizePage(int page, int pageSize) { if (page < 1 || pageSize is < 1 or > 100) throw new ClinicalRecordException(400, "Page must be positive and page size must be between 1 and 100."); return (page, pageSize); }
    private static bool Match(string value, string? filter) => string.IsNullOrWhiteSpace(filter) || value.Equals(filter.Trim(), StringComparison.OrdinalIgnoreCase);
    private static bool InRange(DateTimeOffset value, DateTimeOffset? from, DateTimeOffset? to) => (!from.HasValue || value >= from) && (!to.HasValue || value <= to);
    private static EncounterDto ToDto(Encounter item) => new() { EncounterId = item.EncounterId, PatientId = item.PatientId, DoctorId = item.DoctorId, FacilityId = item.FacilityId, Status = item.Status, CreatedAt = item.CreatedAt };
    private static ClinicalEntryDto ToDto(ClinicalEntry item) => new() { EntryId = item.EntryId, EncounterId = item.EncounterId, Type = item.Type, Content = item.Content, AuthorId = item.AuthorId, FacilityId = item.FacilityId, CreatedAt = item.CreatedAt, PrevHash = item.PrevHash, Hash = item.Hash };
    private static AddendumDto ToDto(Addendum item) => new() { AddendumId = item.AddendumId, TargetEntryId = item.TargetEntryId, Content = item.Content, AuthorId = item.AuthorId, FacilityId = item.FacilityId, CreatedAt = item.CreatedAt };
    private static LabOrderDto ToDto(LabOrder item) => new() { OrderId = item.OrderId, EncounterId = item.EncounterId, DoctorId = item.DoctorId, Test = item.Test, Status = item.Status, OrderedAt = item.OrderedAt };
    private static LabResultDto ToDto(LabResult item) => new() { LabId = item.LabId, OrderId = item.OrderId, EncounterId = item.EncounterId, DoctorId = item.DoctorId, TechnicianId = item.TechnicianId, Test = item.Test, Value = item.Value, Unit = item.Unit, RefRange = item.RefRange, Status = item.Status, ReportUri = item.ReportUri, Hash = item.Hash, RecordedAt = item.RecordedAt };
    private static AuditLogDto ToDto(AuditLog item) => new() { AuditId = item.AuditId, Actor = item.Actor, Action = item.Action, Resource = item.Resource, Timestamp = item.Timestamp, IP = item.IP, Result = item.Result, PrevHash = item.PrevHash, Hash = item.Hash };
}
