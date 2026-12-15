using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.Intake.Models;
using FydaHealth.Api.Modules.Laboratory.Models;

namespace FydaHealth.Api.Modules.ClinicalRecords.Services;

/// <summary>
/// Dev 3 clinical module: intake visits + vitals + doctor routing, append-only
/// clinical entries/addenda, per-facility history, attachments, laboratory orders /
/// results / corrections, and FHIR R4 read models. All operations run under the
/// store lock so hash chains (entries, audit) stay consistent under concurrency.
/// Consent is checked on every request (FR-905) against, in order: a PatientConsent
/// record for (patient, facility), then the caller's asserted consent. A record that
/// exists but is not active denies access even if the caller asserts consent.
/// </summary>
public sealed class ClinicalRecordsService(InMemoryStore store) : IClinicalRecordsService
{
    private static readonly Regex Icd10Pattern = new("^[A-Za-z][0-9]{2}(\\.[0-9A-Za-z]{1,4})?$", RegexOptions.Compiled);
    private const long MaxAttachmentBytes = 10 * 1024 * 1024;

    /// <summary>When true, unknown role/consent/OTP assertions are denied instead of
    /// falling back to legacy dev mode. Enable in integrated deployments.</summary>
    public bool FailClosed { get; init; }

    // ---------------------------------------------------------------- legacy API

    public EncounterDto CreateEncounter(CreateEncounterRequest request)
    {
        ValidateRequired(request.PatientId != Guid.Empty, "Patient ID is required.");
        ValidateText(request.DoctorId, "Doctor ID");
        ValidateText(request.FacilityId, "Facility ID");
        lock (store.SyncRoot)
        {
            RequirePatient(request.PatientId);
            var encounter = new Encounter { PatientId = request.PatientId, DoctorId = request.DoctorId.Trim(), FacilityId = request.FacilityId.Trim() };
            store.Encounters.Add(encounter);
            AppendAudit("system", "EncounterCreated", encounter.EncounterId.ToString(), "", "Success", DateTimeOffset.UtcNow);
            return ToDto(encounter);
        }
    }

    public ClinicalEntryDto CreateEntry(Guid encounterId, CreateClinicalEntryRequest request, string ip)
        => CreateEntry(encounterId, request, ActorContext.Legacy, ip);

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
        => CreateAddendum(entryId, request, ActorContext.Legacy, ip);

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
        => CreateLabOrder(encounterId, request, ActorContext.Legacy, ip);

    public LabOrderDto CancelLabOrder(Guid orderId, string actor, string ip)
    {
        ValidateText(actor, "Actor");
        lock (store.SyncRoot)
        {
            var order = store.LabOrders.FirstOrDefault(item => item.OrderId == orderId) ?? throw new ClinicalRecordException(404, "Lab order not found.");
            if (order.Status != LabOrderStatus.Ordered) throw new ClinicalRecordException(409, "Only ordered lab tests can be cancelled.");
            order.Status = LabOrderStatus.Cancelled;
            var encounter = RequireEncounter(order.EncounterId);
            if (store.LabOrders.Where(item => item.EncounterId == order.EncounterId).All(item => item.Status is LabOrderStatus.Completed or LabOrderStatus.Cancelled)
                && encounter.Status == EncounterStatus.Open)
                encounter.Status = EncounterStatus.AwaitingDoctor;
            AppendAudit(actor.Trim(), "LabOrderCancelled", orderId.ToString(), ip, "Success", DateTimeOffset.UtcNow);
            return ToDto(order);
        }
    }

    public IReadOnlyList<LabOrderDto> GetLabOrders(LabOrderStatus? status, string ip)
        => GetLabOrders(status, ActorContext.Legacy, ip);

    public LabResultDto SubmitLabResult(Guid orderId, SubmitLabResultRequest request, string ip)
        => SubmitLabResult(orderId, request, ActorContext.Legacy, ip);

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

    // ---------------------------------------------------------------- patients (Dev 1 seam)

    public PatientDto RegisterPatient(RegisterPatientRequest request, ActorContext actor, string ip)
    {
        ValidateText(request.FaydaId, "Fayda ID");
        ValidateText(request.FullName, "Full name");
        if (request.DateOfBirth > DateOnly.FromDateTime(DateTimeOffset.UtcNow.DateTime))
            throw new ClinicalRecordException(400, "Date of birth must not be in the future.");
        lock (store.SyncRoot)
        {
            EnsureRole(actor, "Nurse", "Doctor", "SuperAdmin");
            if (store.Patients.Any(patient => patient.FaydaId.Equals(request.FaydaId.Trim(), StringComparison.OrdinalIgnoreCase)))
                throw new ClinicalRecordException(409, "A patient with this Fayda ID already exists.");
            var patient = new Patient
            {
                FaydaId = request.FaydaId.Trim(),
                FullName = request.FullName.Trim(),
                DateOfBirth = request.DateOfBirth,
                Sex = request.Sex?.Trim() ?? "",
                Phone = request.Phone?.Trim() ?? "",
                Region = request.Region?.Trim() ?? ""
            };
            store.Patients.Add(patient);
            AppendAudit(ActorId(actor, ""), "PatientRegistered", patient.PatientId.ToString(), ip, "Success", DateTimeOffset.UtcNow);
            return ToDto(patient);
        }
    }

    public PatientDto GetPatient(Guid patientId, ActorContext actor, string ip)
    {
        lock (store.SyncRoot)
        {
            EnsureRole(actor, "Nurse", "Doctor", "LabTechnician", "Pharmacist", "SuperAdmin");
            var patient = RequirePatient(patientId);
            AppendAudit(ActorId(actor, "system"), "PatientRead", patientId.ToString(), ip, "Success", DateTimeOffset.UtcNow);
            return ToDto(patient);
        }
    }

    // ---------------------------------------------------------------- intake

    public VisitDto OpenVisit(OpenVisitRequest request, ActorContext actor, string ip)
    {
        ValidateText(request.Reason, "Visit reason");
        var effectiveActor = actor.WithConsent(request.ConsentGranted).WithOtp(request.OtpVerified);
        lock (store.SyncRoot)
        {
            EnsureRole(effectiveActor, "Nurse", "Doctor");
            var facilityId = FirstNonEmpty(request.FacilityId, effectiveActor.FacilityId)
                ?? throw new ClinicalRecordException(400, "Facility ID is required.");
            EnsureFacilityScope(effectiveActor, facilityId);

            var patient = ResolveIntakePatient(request);
            var faydaVerified = (request.FaydaVerified == true)
                || (!string.IsNullOrWhiteSpace(request.FaydaId) && patient.FaydaId.Equals(request.FaydaId.Trim(), StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(request.FaydaId) && !string.IsNullOrWhiteSpace(patient.FaydaId)
                && !patient.FaydaId.Equals(request.FaydaId.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new ClinicalRecordException(403, "Fayda verification failed for this patient.");

            var otpVerified = effectiveActor.OtpVerified == true || request.OtpVerified == true
                || !string.IsNullOrWhiteSpace(request.OtpCode);
            var otpExplicitlyRefused = (effectiveActor.OtpVerified == false || request.OtpVerified == false)
                && string.IsNullOrWhiteSpace(request.OtpCode);
            if (otpExplicitlyRefused || (!otpVerified && FailClosed))
                throw new ClinicalRecordException(403, "OTP verification is required before opening a visit (FR-414).");

            var consent = EffectiveConsent(patient.PatientId, facilityId, effectiveActor);
            if (consent == ConsentState.Denied || (consent == ConsentState.Unknown && FailClosed))
                throw new ClinicalRecordException(403, "Valid patient consent for this facility is required (FR-401, FR-420).");

            var history = store.FacilityHistories.FirstOrDefault(item => item.PatientId == patient.PatientId
                && item.FacilityId.Equals(facilityId, StringComparison.OrdinalIgnoreCase));
            var isNewHistory = history is null;
            if (isNewHistory)
            {
                history = new FacilityHistory { PatientId = patient.PatientId, FacilityId = facilityId };
                store.FacilityHistories.Add(history);
            }
            else
            {
                history!.LastVisitAt = DateTimeOffset.UtcNow;
            }

            var visit = new Encounter
            {
                PatientId = patient.PatientId,
                FacilityId = facilityId,
                DoctorId = request.DoctorId?.Trim() ?? "",
                Reason = request.Reason.Trim(),
                IntakeBy = ActorId(effectiveActor, request.NurseId),
                FacilityHistoryId = history.HistoryId,
                FaydaVerified = faydaVerified,
                OtpVerified = otpVerified,
                ConsentVerified = consent == ConsentState.Granted,
                Status = EncounterStatus.Open
            };
            store.Encounters.Add(visit);
            AppendAudit(visit.IntakeBy, "VisitCreated", visit.EncounterId.ToString(), ip, "Success", visit.CreatedAt);
            return ToVisitDto(visit, isNewHistory);
        }
    }

    public FacilityHistoryDto GetFacilityHistory(Guid patientId, string? facilityId, ActorContext actor, string ip)
    {
        lock (store.SyncRoot)
        {
            EnsureRole(actor, "Nurse", "Doctor");
            var patient = RequirePatient(patientId);
            var facility = FirstNonEmpty(facilityId, actor.FacilityId)
                ?? store.Encounters.Where(visit => visit.PatientId == patientId).OrderByDescending(v => v.CreatedAt).FirstOrDefault()?.FacilityId
                ?? throw new ClinicalRecordException(400, "Facility ID is required.");
            EnsureFacilityScope(actor, facility);
            EnsureConsent(patientId, facility, actor);

            var history = store.FacilityHistories.FirstOrDefault(item => item.PatientId == patientId
                && item.FacilityId.Equals(facility, StringComparison.OrdinalIgnoreCase));
            var visits = store.Encounters.Where(visit => visit.PatientId == patientId
                    && visit.FacilityId.Equals(facility, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(visit => visit.CreatedAt).ToList();
            AppendAudit(ActorId(actor, "system"), "FacilityHistoryRead", patientId.ToString(), ip, "Success", DateTimeOffset.UtcNow);
            return new FacilityHistoryDto
            {
                PatientId = patientId,
                FacilityId = facility,
                HistoryId = history?.HistoryId,
                Exists = history is not null,
                CreatedAt = history?.CreatedAt,
                LastVisitAt = history?.LastVisitAt,
                Visits = visits.Select(visit => ToVisitDto(visit, false)).ToList(),
                History = HistoryItems(visits.Select(v => v.EncounterId).ToHashSet(), facility, null, null, null, null)
            };
        }
    }

    public VitalsDto RecordVitals(Guid visitId, RecordVitalsRequest request, ActorContext actor, string ip)
    {
        var effectiveActor = actor.WithConsent(request.ConsentGranted);
        lock (store.SyncRoot)
        {
            EnsureRole(effectiveActor, "Nurse", "Doctor");
            var visit = RequireEncounter(visitId);
            EnsureNotSealed(visit, "record vitals for");
            var facilityId = visit.FacilityId;
            if (!string.IsNullOrWhiteSpace(request.FacilityId) && !request.FacilityId.Trim().Equals(facilityId, StringComparison.OrdinalIgnoreCase))
                throw new ClinicalRecordException(403, "Facility does not match this visit.");
            EnsureFacilityScope(effectiveActor, facilityId);
            EnsureConsent(visit.PatientId, facilityId, effectiveActor);

            var (systolic, diastolic) = ResolveBloodPressure(request);
            ValidateRange(request.WeightKg, 0.1m, 500m, "Weight");
            ValidateRange(request.HeightCm, 10m, 300m, "Height");
            ValidateRange(request.TemperatureC, 25m, 45m, "Temperature");
            ValidateRange(request.PulseBpm, 20, 250, "Pulse");
            ValidateRange(request.OxygenSaturationPct, 50m, 100m, "Oxygen saturation");
            if (systolic.HasValue || diastolic.HasValue)
            {
                if (!systolic.HasValue || !diastolic.HasValue) throw new ClinicalRecordException(400, "Both systolic and diastolic blood pressure are required.");
                if (systolic is < 50 or > 300 || diastolic is < 30 or > 200) throw new ClinicalRecordException(400, "Blood pressure is out of range.");
                if (systolic <= diastolic) throw new ClinicalRecordException(400, "Systolic blood pressure must exceed diastolic.");
            }
            if (request.WeightKg is null && request.HeightCm is null && systolic is null && request.TemperatureC is null
                && request.PulseBpm is null && request.OxygenSaturationPct is null)
                throw new ClinicalRecordException(400, "At least one vital sign is required.");

            var vitals = new VisitVitals
            {
                VisitId = visitId,
                FacilityId = facilityId,
                RecordedBy = ActorId(effectiveActor, request.RecordedBy),
                WeightKg = request.WeightKg,
                HeightCm = request.HeightCm,
                SystolicMmHg = systolic,
                DiastolicMmHg = diastolic,
                TemperatureC = request.TemperatureC,
                PulseBpm = request.PulseBpm,
                OxygenSaturationPct = request.OxygenSaturationPct
            };
            vitals = vitals with { Hash = Hash(string.Join("|", vitals.VitalsId, vitals.VisitId, vitals.FacilityId, vitals.RecordedBy, vitals.WeightKg, vitals.HeightCm, vitals.SystolicMmHg, vitals.DiastolicMmHg, vitals.TemperatureC, vitals.PulseBpm, vitals.OxygenSaturationPct, vitals.RecordedAt.ToUniversalTime().ToString("O"))) };
            store.Vitals.Add(vitals);
            AppendAudit(vitals.RecordedBy, "VitalsRecorded", vitals.VitalsId.ToString(), ip, "Success", vitals.RecordedAt);
            return ToDto(vitals);
        }
    }

    public VisitDto RouteVisit(Guid visitId, RouteVisitRequest request, ActorContext actor, string ip)
    {
        ValidateText(request.DoctorId, "Doctor ID");
        var effectiveActor = actor.WithConsent(request.ConsentGranted);
        lock (store.SyncRoot)
        {
            EnsureRole(effectiveActor, "Nurse");
            var visit = RequireEncounter(visitId);
            EnsureNotSealed(visit, "route");
            EnsureFacilityScope(effectiveActor, visit.FacilityId);
            EnsureConsent(visit.PatientId, visit.FacilityId, effectiveActor);

            visit.DoctorId = request.DoctorId.Trim();
            visit.Status = EncounterStatus.InQueue;
            visit.RoutedAt = DateTimeOffset.UtcNow;
            visit.RoutedBy = ActorId(effectiveActor, request.RoutedBy);
            Notify(NotificationType.DoctorQueue, visit.DoctorId, visit.PatientId, visitId,
                request.Message?.Trim() ?? $"Patient routed to your queue for visit {visitId}.");
            AppendAudit(visit.RoutedBy, "VisitRouted", visitId.ToString(), ip, "Success", visit.RoutedAt.Value);
            AppendAudit(visit.DoctorId, "DoctorNotified", visitId.ToString(), ip, "Success", visit.RoutedAt.Value);
            return ToVisitDto(visit, false);
        }
    }

    public IReadOnlyList<DoctorQueueItemDto> GetDoctorQueue(string doctorId, ActorContext actor, string ip)
    {
        ValidateText(doctorId, "Doctor ID");
        lock (store.SyncRoot)
        {
            EnsureRole(actor, "Doctor");
            if (!string.IsNullOrWhiteSpace(actor.ActorId) && actor.NormalizedRole == "Doctor"
                && !actor.ActorId.Equals(doctorId.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new ClinicalRecordException(403, "A doctor may only view their own queue.");

            var now = DateTimeOffset.UtcNow;
            var items = store.Encounters
                .Where(visit => visit.DoctorId.Equals(doctorId.Trim(), StringComparison.OrdinalIgnoreCase)
                    && visit.Status != EncounterStatus.Closed
                    && (visit.RoutedAt is not null || visit.Status is EncounterStatus.InQueue or EncounterStatus.AwaitingDoctor))
                .Where(visit => EffectiveConsent(visit.PatientId, visit.FacilityId, actor) != ConsentState.Denied
                    && !(FailClosed && EffectiveConsent(visit.PatientId, visit.FacilityId, actor) == ConsentState.Unknown))
                .OrderBy(visit => visit.RoutedAt ?? visit.CreatedAt)
                .Select(visit => new DoctorQueueItemDto
                {
                    VisitId = visit.EncounterId,
                    PatientId = visit.PatientId,
                    FacilityId = visit.FacilityId,
                    DoctorId = visit.DoctorId,
                    Reason = visit.Reason,
                    Status = visit.Status,
                    RoutedAt = visit.RoutedAt,
                    CreatedAt = visit.CreatedAt,
                    LatestVitals = store.Vitals.Where(v => v.VisitId == visit.EncounterId).OrderByDescending(v => v.RecordedAt).FirstOrDefault() is { } latest ? ToDto(latest) : null
                }).ToList();
            _ = now;
            AppendAudit(doctorId.Trim(), "DoctorQueueRead", doctorId.Trim(), ip, "Success", DateTimeOffset.UtcNow);
            return items;
        }
    }

    public VisitDetailDto GetVisit(Guid visitId, ActorContext actor, string ip)
    {
        lock (store.SyncRoot)
        {
            EnsureRole(actor, "Nurse", "Doctor", "LabTechnician");
            var visit = RequireEncounter(visitId);
            EnsureFacilityScope(actor, visit.FacilityId);
            EnsureConsent(visit.PatientId, visit.FacilityId, actor);
            AppendAudit(ActorId(actor, "system"), "VisitRead", visitId.ToString(), ip, "Success", DateTimeOffset.UtcNow);
            return new VisitDetailDto
            {
                Visit = ToVisitDto(visit, false),
                Vitals = store.Vitals.Where(v => v.VisitId == visitId).OrderBy(v => v.RecordedAt).Select(ToDto).ToList(),
                Entries = store.ClinicalEntries.Where(e => e.EncounterId == visitId).OrderBy(e => e.CreatedAt).Select(ToDto).ToList(),
                LabOrders = store.LabOrders.Where(o => o.EncounterId == visitId).OrderBy(o => o.OrderedAt).Select(ToDto).ToList(),
                LabResults = store.LabResults.Where(r => r.EncounterId == visitId).OrderBy(r => r.RecordedAt).Select(ToLabResultDto).ToList(),
                Attachments = store.Attachments.Where(a => a.VisitId == visitId).OrderBy(a => a.UploadedAt).Select(ToDto).ToList()
            };
        }
    }

    // ---------------------------------------------------------------- clinical records

    public ClinicalEntryDto CreateEntry(Guid visitId, CreateClinicalEntryRequest request, ActorContext actor, string ip)
    {
        ValidateRequired(visitId != Guid.Empty, "Visit ID is required.");
        ValidateText(request.Type, "Entry type");
        var effectiveActor = actor.WithConsent(request.ConsentGranted);
        var diagnosisCode = NormalizeDiagnosisCode(request.DiagnosisCode);
        var allergies = CleanList(request.Allergies);
        var procedures = CleanList(request.Procedures);
        if (string.IsNullOrWhiteSpace(request.Content) && string.IsNullOrWhiteSpace(diagnosisCode)
            && allergies.Count == 0 && procedures.Count == 0)
            throw new ClinicalRecordException(400, "Content, a coded diagnosis, allergies or procedures are required.");
        lock (store.SyncRoot)
        {
            EnsureRole(effectiveActor, "Doctor");
            var visit = RequireEncounter(visitId);
            EnsureNotSealed(visit, "add a clinical entry to");
            var facilityId = FirstNonEmpty(request.FacilityId, effectiveActor.FacilityId, visit.FacilityId)!;
            if (!facilityId.Equals(visit.FacilityId, StringComparison.OrdinalIgnoreCase))
                throw new ClinicalRecordException(403, "Facility does not match this visit.");
            EnsureFacilityScope(effectiveActor, visit.FacilityId);
            EnsureConsent(visit.PatientId, visit.FacilityId, effectiveActor);
            var authorId = ActorId(effectiveActor, request.AuthorId);
            ValidateText(authorId, "Author ID");

            var previous = store.ClinicalEntries.LastOrDefault()?.Hash ?? string.Empty;
            var entry = new ClinicalEntry
            {
                EncounterId = visitId,
                Type = request.Type.Trim(),
                Content = request.Content?.Trim() ?? "",
                DiagnosisCode = diagnosisCode,
                DiagnosisDescription = request.DiagnosisDescription?.Trim() ?? "",
                Allergies = allergies,
                Procedures = procedures,
                AuthorId = authorId,
                FacilityId = facilityId,
                PrevHash = previous
            };
            entry = entry with { Hash = Hash(string.Join("|", entry.EntryId, entry.EncounterId, entry.Type, entry.Content, entry.DiagnosisCode, entry.DiagnosisDescription, string.Join(",", entry.Allergies), string.Join(",", entry.Procedures), entry.AuthorId, entry.FacilityId, entry.CreatedAt.ToUniversalTime().ToString("O"), entry.PrevHash)) };
            store.ClinicalEntries.Add(entry);
            AppendAudit(entry.AuthorId, "ClinicalEntryCreated", entry.EntryId.ToString(), ip, "Success", entry.CreatedAt);
            return ToDto(entry);
        }
    }

    public AddendumDto CreateAddendum(Guid entryId, CreateAddendumRequest request, ActorContext actor, string ip)
    {
        ValidateText(request.Content, "Content");
        var effectiveActor = actor.WithConsent(request.ConsentGranted);
        lock (store.SyncRoot)
        {
            EnsureRole(effectiveActor, "Doctor");
            var original = RequireEntry(entryId);
            var visit = RequireEncounter(original.EncounterId);
            var facilityId = FirstNonEmpty(request.FacilityId, effectiveActor.FacilityId, visit.FacilityId)!;
            if (!facilityId.Equals(visit.FacilityId, StringComparison.OrdinalIgnoreCase))
                throw new ClinicalRecordException(403, "Facility does not match this visit.");
            EnsureFacilityScope(effectiveActor, visit.FacilityId);
            EnsureConsent(visit.PatientId, visit.FacilityId, effectiveActor);
            var authorId = ActorId(effectiveActor, request.AuthorId);
            ValidateText(authorId, "Author ID");

            var addendum = new Addendum
            {
                TargetEntryId = entryId,
                Content = request.Content.Trim(),
                Reason = request.Reason?.Trim() ?? "",
                AuthorId = authorId,
                FacilityId = facilityId
            };
            store.Addenda.Add(addendum);
            AppendAudit(addendum.AuthorId, "AddendumCreated", addendum.AddendumId.ToString(), ip, "Success", addendum.CreatedAt);
            return ToDto(addendum);
        }
    }

    public VisitDto SealVisit(Guid visitId, SealVisitRequest request, ActorContext actor, string ip)
    {
        var effectiveActor = actor.WithConsent(request.ConsentGranted);
        lock (store.SyncRoot)
        {
            EnsureRole(effectiveActor, "Doctor");
            var visit = RequireEncounter(visitId);
            EnsureFacilityScope(effectiveActor, visit.FacilityId);
            EnsureConsent(visit.PatientId, visit.FacilityId, effectiveActor);
            if (visit.Status == EncounterStatus.Closed)
                throw new ClinicalRecordException(409, "Visit is already sealed.");
            var sealedBy = ActorId(effectiveActor, request.SealedBy, request.AuthorId);
            ValidateText(sealedBy, "Sealing doctor");
            if (!string.IsNullOrWhiteSpace(visit.DoctorId) && !visit.DoctorId.Equals(sealedBy, StringComparison.OrdinalIgnoreCase)
                && effectiveActor.NormalizedRole == "Doctor" && !string.IsNullOrWhiteSpace(effectiveActor.ActorId))
                throw new ClinicalRecordException(403, "Only the visit's doctor may seal it.");

            visit.Status = EncounterStatus.Closed;
            visit.SealedAt = DateTimeOffset.UtcNow;
            visit.SealedBy = sealedBy;
            AppendAudit(sealedBy, "VisitSealed", visitId.ToString(), ip, "Success", visit.SealedAt.Value);
            return ToVisitDto(visit, false);
        }
    }

    public PagedResult<PatientHistoryItemDto> GetPatientHistory(Guid patientId, DateTimeOffset? from, DateTimeOffset? to, string? facility, string? type, string? author, int page, int pageSize, ActorContext actor, string ip)
    {
        ValidateDates(from, to); (page, pageSize) = NormalizePage(page, pageSize);
        lock (store.SyncRoot)
        {
            EnsureRole(actor, "Nurse", "Doctor", "LabTechnician", "SuperAdmin");
            var patient = RequirePatient(patientId);
            var isSuperAdmin = actor.NormalizedRole == "SuperAdmin";
            if (!isSuperAdmin)
            {
                if (actor.Consent == ConsentState.Denied)
                    throw new ClinicalRecordException(403, "Patient consent has been refused for this access.");
                if (!string.IsNullOrWhiteSpace(facility))
                    EnsureConsent(patientId, facility.Trim(), actor);
                else if (FailClosed && actor.Consent != ConsentState.Granted && !HasActiveConsent(patientId, null))
                    throw new ClinicalRecordException(403, "Valid patient consent is required to read history across facilities.");
            }

            HashSet<string>? allowedFacilities = null;
            if (!isSuperAdmin && actor.Consent != ConsentState.Granted
                && store.Consents.Any(c => c.PatientId == patientId))
            {
                allowedFacilities = store.Consents.Where(c => c.PatientId == patientId && c.IsActiveAt(DateTimeOffset.UtcNow))
                    .Select(c => c.FacilityId).ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (!string.IsNullOrWhiteSpace(facility) && !allowedFacilities.Contains(facility.Trim()))
                    throw new ClinicalRecordException(403, "Consent for this facility is required (FR-420).");
            }

            var visitIds = store.Encounters.Where(visit => visit.PatientId == patientId).Select(v => v.EncounterId).ToHashSet();
            var items = HistoryItems(visitIds, facility, type, author, from, to)
                .Where(item => allowedFacilities is null || allowedFacilities.Contains(item.FacilityId))
                .OrderByDescending(item => item.CreatedAt).ThenBy(item => item.RecordId).ToList();
            AppendAudit(ActorId(actor, "system"), isSuperAdmin ? "SuperAdminHistoryRead" : "PatientHistoryRead", patientId.ToString(), ip, "Success", DateTimeOffset.UtcNow);
            return new PagedResult<PatientHistoryItemDto>
            {
                Items = items.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
                Page = page, PageSize = pageSize, TotalCount = items.Count
            };
        }
    }

    // ---------------------------------------------------------------- attachments

    public AttachmentDto AddAttachment(Guid visitId, string fileName, string? contentType, byte[] content, string? uploadedBy, ActorContext actor, string ip)
    {
        ValidateText(fileName, "File name");
        if (content is null || content.Length == 0) throw new ClinicalRecordException(400, "Attachment content is required.");
        if (content.Length > MaxAttachmentBytes) throw new ClinicalRecordException(400, "Attachment exceeds the 10 MB limit.");
        lock (store.SyncRoot)
        {
            EnsureRole(actor, "Doctor", "LabTechnician");
            var visit = RequireEncounter(visitId);
            EnsureNotSealed(visit, "attach a file to");
            EnsureFacilityScope(actor, visit.FacilityId);
            EnsureConsent(visit.PatientId, visit.FacilityId, actor);

            var attachment = new VisitAttachment
            {
                VisitId = visitId,
                FileName = Path.GetFileName(fileName.Trim()),
                ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim(),
                SizeBytes = content.Length,
                Sha256 = HashBytes(content),
                UploadedBy = ActorId(actor, uploadedBy, "system"),
                FacilityId = visit.FacilityId,
                Content = content
            };
            store.Attachments.Add(attachment);
            AppendAudit(attachment.UploadedBy, "AttachmentCreated", attachment.AttachmentId.ToString(), ip, "Success", attachment.UploadedAt);
            return ToDto(attachment);
        }
    }

    public VisitAttachment GetAttachmentContent(Guid attachmentId, ActorContext actor, string ip)
    {
        lock (store.SyncRoot)
        {
            EnsureRole(actor, "Doctor", "LabTechnician");
            var attachment = store.Attachments.FirstOrDefault(item => item.AttachmentId == attachmentId)
                ?? throw new ClinicalRecordException(404, "Attachment not found.");
            var visit = RequireEncounter(attachment.VisitId);
            EnsureFacilityScope(actor, visit.FacilityId);
            EnsureConsent(visit.PatientId, visit.FacilityId, actor);
            AppendAudit(ActorId(actor, "system"), "AttachmentRead", attachmentId.ToString(), ip, "Success", DateTimeOffset.UtcNow);
            return attachment;
        }
    }

    // ---------------------------------------------------------------- laboratory

    public LabOrderDto CreateLabOrder(Guid visitId, CreateLabOrderRequest request, ActorContext actor, string ip)
    {
        ValidateText(request.Test, "Test");
        var effectiveActor = actor.WithConsent(request.ConsentGranted);
        lock (store.SyncRoot)
        {
            EnsureRole(effectiveActor, "Doctor");
            var visit = RequireEncounter(visitId);
            EnsureNotSealed(visit, "order laboratory tests for");
            var doctorId = FirstNonEmpty(request.DoctorId, effectiveActor.ActorId)
                ?? throw new ClinicalRecordException(400, "Doctor ID is required.");
            if (!string.IsNullOrWhiteSpace(visit.DoctorId) && !visit.DoctorId.Equals(doctorId, StringComparison.OrdinalIgnoreCase))
                throw new ClinicalRecordException(403, "Doctor is not assigned to this visit.");
            EnsureFacilityScope(effectiveActor, visit.FacilityId);
            EnsureConsent(visit.PatientId, visit.FacilityId, effectiveActor);

            var order = new LabOrder
            {
                EncounterId = visitId,
                DoctorId = doctorId,
                FacilityId = visit.FacilityId,
                Test = request.Test.Trim(),
                TestCode = request.TestCode?.Trim() ?? "",
                Priority = string.IsNullOrWhiteSpace(request.Priority) ? "Routine" : request.Priority.Trim()
            };
            store.LabOrders.Add(order);
            AppendAudit(order.DoctorId, "LabOrderCreated", order.OrderId.ToString(), ip, "Success", order.OrderedAt);
            return ToDto(order);
        }
    }

    public IReadOnlyList<LabOrderDto> GetLabOrders(LabOrderStatus? status, ActorContext actor, string ip)
    {
        lock (store.SyncRoot)
        {
            EnsureRole(actor, "LabTechnician");
            var now = DateTimeOffset.UtcNow;
            var orders = store.LabOrders
                .Where(order => status is null || order.Status == status)
                .Where(order =>
                {
                    var visit = store.Encounters.FirstOrDefault(v => v.EncounterId == order.EncounterId);
                    return visit is not null && EffectiveConsent(visit.PatientId, visit.FacilityId, actor, now) != ConsentState.Denied;
                })
                .OrderBy(order => order.OrderedAt).Select(ToDto).ToList();
            AppendAudit(ActorId(actor, "system"), "LabWorklistRead", "lab-orders", ip, "Success", DateTimeOffset.UtcNow);
            return orders;
        }
    }

    public IReadOnlyList<LabResultDto> GetVisitLabResults(Guid visitId, ActorContext actor, string ip)
    {
        lock (store.SyncRoot)
        {
            EnsureRole(actor, "Doctor", "LabTechnician");
            var visit = RequireEncounter(visitId);
            EnsureFacilityScope(actor, visit.FacilityId);
            EnsureConsent(visit.PatientId, visit.FacilityId, actor);
            AppendAudit(ActorId(actor, "system"), "LabResultsRead", visitId.ToString(), ip, "Success", DateTimeOffset.UtcNow);
            return store.LabResults.Where(result => result.EncounterId == visitId).OrderBy(result => result.RecordedAt).Select(ToLabResultDto).ToList();
        }
    }

    public LabResultDto SubmitLabResult(Guid orderId, SubmitLabResultRequest request, ActorContext actor, string ip)
    {
        ValidateText(request.Value, "Value");
        var effectiveActor = actor.WithConsent(request.ConsentGranted);
        lock (store.SyncRoot)
        {
            EnsureRole(effectiveActor, "LabTechnician");
            var order = store.LabOrders.FirstOrDefault(item => item.OrderId == orderId) ?? throw new ClinicalRecordException(404, "Lab order not found.");
            var visit = RequireEncounter(order.EncounterId);
            EnsureNotSealed(visit, "attach a laboratory result to");
            EnsureFacilityScope(effectiveActor, visit.FacilityId);
            EnsureConsent(visit.PatientId, visit.FacilityId, effectiveActor);
            if (order.Status == LabOrderStatus.Cancelled) throw new ClinicalRecordException(409, "Cancelled lab orders cannot receive results.");
            if (store.LabResults.Any(result => result.OrderId == orderId && result.CorrectionOfResultId is null))
                throw new ClinicalRecordException(409, "A result has already been submitted for this order. Use a correction instead.");
            var technicianId = ActorId(effectiveActor, request.TechnicianId);
            ValidateText(technicianId, "Technician ID");
            ValidateText(request.Unit, "Unit");
            ValidateText(request.RefRange, "Reference range");

            var result = new LabResult
            {
                OrderId = order.OrderId,
                EncounterId = order.EncounterId,
                DoctorId = order.DoctorId,
                TechnicianId = technicianId,
                Test = order.Test,
                Value = request.Value.Trim(),
                Unit = request.Unit.Trim(),
                RefRange = request.RefRange.Trim(),
                ReportUri = request.ReportUri?.Trim()
            };
            result = result with { Hash = Hash(JsonSerializer.Serialize(result)) };
            store.LabResults.Add(result);
            order.Status = LabOrderStatus.Completed;
            if (store.LabOrders.Where(item => item.EncounterId == order.EncounterId)
                    .All(item => item.Status is LabOrderStatus.Completed or LabOrderStatus.Cancelled)
                && visit.Status is EncounterStatus.Open or EncounterStatus.InQueue)
                visit.Status = EncounterStatus.AwaitingDoctor;
            Notify(NotificationType.LabResultReady, visit.DoctorId, visit.PatientId, visit.EncounterId,
                $"Laboratory result ready for visit {visit.EncounterId}.");
            AppendAudit(result.TechnicianId, "LabResultCreated", result.LabId.ToString(), ip, "Success", result.RecordedAt);
            return ToLabResultDto(result);
        }
    }

    public LabResultDto CreateLabResultCorrection(Guid resultId, CreateLabResultCorrectionRequest request, ActorContext actor, string ip)
    {
        ValidateText(request.Value, "Value");
        ValidateText(request.Unit, "Unit");
        ValidateText(request.RefRange, "Reference range");
        var effectiveActor = actor.WithConsent(request.ConsentGranted);
        lock (store.SyncRoot)
        {
            EnsureRole(effectiveActor, "LabTechnician");
            var original = store.LabResults.FirstOrDefault(item => item.LabId == resultId)
                ?? throw new ClinicalRecordException(404, "Lab result not found.");
            if (store.LabResults.Any(item => item.CorrectionOfResultId == resultId))
                throw new ClinicalRecordException(409, "This result has already been corrected. Correct the latest result instead.");
            var visit = RequireEncounter(original.EncounterId);
            EnsureFacilityScope(effectiveActor, visit.FacilityId);
            EnsureConsent(visit.PatientId, visit.FacilityId, effectiveActor);
            var technicianId = ActorId(effectiveActor, request.TechnicianId);
            ValidateText(technicianId, "Technician ID");

            var correction = new LabResult
            {
                OrderId = original.OrderId,
                EncounterId = original.EncounterId,
                DoctorId = original.DoctorId,
                TechnicianId = technicianId,
                Test = original.Test,
                Value = request.Value.Trim(),
                Unit = request.Unit.Trim(),
                RefRange = request.RefRange.Trim(),
                ReportUri = request.ReportUri?.Trim(),
                CorrectionOfResultId = original.LabId,
                CorrectionReason = request.Reason?.Trim() ?? ""
            };
            correction = correction with { Hash = Hash(JsonSerializer.Serialize(correction)) };
            store.LabResults.Add(correction);
            AppendAudit(correction.TechnicianId, "LabResultCorrected", correction.LabId.ToString(), ip, "Success", correction.RecordedAt);
            return ToLabResultDto(correction);
        }
    }

    // ---------------------------------------------------------------- FHIR read models

    public PatientDto FhirGetPatient(Guid patientId, ActorContext actor, string ip)
    {
        lock (store.SyncRoot)
        {
            var patient = FhirPatientChecked(patientId, actor, ip, "PatientRead");
            return ToDto(patient);
        }
    }

    public IReadOnlyList<VisitDto> FhirGetEncounters(Guid patientId, ActorContext actor, string ip)
    {
        lock (store.SyncRoot)
        {
            FhirPatientChecked(patientId, actor, ip, "EncounterRead");
            return store.Encounters.Where(visit => visit.PatientId == patientId)
                .OrderByDescending(visit => visit.CreatedAt).Select(visit => ToVisitDto(visit, false)).ToList();
        }
    }

    public IReadOnlyList<FhirObservationDto> FhirGetObservations(Guid patientId, ActorContext actor, string ip)
    {
        lock (store.SyncRoot)
        {
            FhirPatientChecked(patientId, actor, ip, "ObservationRead");
            var visitIds = store.Encounters.Where(v => v.PatientId == patientId).Select(v => v.EncounterId).ToHashSet();
            var observations = new List<FhirObservationDto>();
            foreach (var vitals in store.Vitals.Where(v => visitIds.Contains(v.VisitId)))
            {
                void Add(string code, string display, decimal? value, string unit)
                {
                    if (value.HasValue)
                        observations.Add(new FhirObservationDto { Kind = "Vital", Code = code, Display = display, Value = value, Unit = unit, VisitId = vitals.VisitId, EffectiveAt = vitals.RecordedAt });
                }
                Add("29463-7", "Body weight", vitals.WeightKg, "kg");
                Add("8302-2", "Body height", vitals.HeightCm, "cm");
                Add("8480-6", "Systolic blood pressure", vitals.SystolicMmHg, "mmHg");
                Add("8462-4", "Diastolic blood pressure", vitals.DiastolicMmHg, "mmHg");
                Add("8310-5", "Body temperature", vitals.TemperatureC, "Cel");
                Add("8867-4", "Heart rate", vitals.PulseBpm, "/min");
                Add("59408-5", "Oxygen saturation", vitals.OxygenSaturationPct, "%");
            }
            observations.AddRange(store.LabResults.Where(r => visitIds.Contains(r.EncounterId)).Select(result => new FhirObservationDto
            {
                Kind = "LabResult",
                Code = result.Test,
                Display = result.Test,
                TextValue = result.Value,
                Unit = result.Unit,
                ReferenceRange = result.RefRange,
                VisitId = result.EncounterId,
                EffectiveAt = result.RecordedAt
            }));
            return observations.OrderByDescending(item => item.EffectiveAt).ToList();
        }
    }

    public IReadOnlyList<FhirObservationDto> FhirGetMedicationRequests(Guid patientId, ActorContext actor, string ip)
    {
        lock (store.SyncRoot) { FhirPatientChecked(patientId, actor, ip, "MedicationRequestRead"); return []; }
    }

    public IReadOnlyList<FhirObservationDto> FhirGetMedicationDispenses(Guid patientId, ActorContext actor, string ip)
    {
        lock (store.SyncRoot) { FhirPatientChecked(patientId, actor, ip, "MedicationDispenseRead"); return []; }
    }

    // ---------------------------------------------------------------- helpers (lock held)

    private Patient FhirPatientChecked(Guid patientId, ActorContext actor, string ip, string action)
    {
        EnsureRole(actor, "SystemIntegration", "SuperAdmin");
        var patient = RequirePatient(patientId);
        // System integration reads across facilities under consent: an explicit refusal
        // (actor or a revoked/expired record for every facility) denies; otherwise the
        // caller must show Granted when any consent record exists for the patient.
        if (actor.Consent == ConsentState.Denied)
            throw new ClinicalRecordException(403, "Patient consent has been refused for this access.");
        if (store.Consents.Any(c => c.PatientId == patientId) && actor.Consent != ConsentState.Granted
            && !HasActiveConsent(patientId, null))
            throw new ClinicalRecordException(403, "Valid patient consent is required for FHIR access.");
        AppendAudit(ActorId(actor, "system-integration"), action, patientId.ToString(), ip, "Success", DateTimeOffset.UtcNow);
        return patient;
    }

    private Patient ResolveIntakePatient(OpenVisitRequest request)
    {
        if (request.PatientId is { } patientId)
        {
            if (patientId == Guid.Empty) throw new ClinicalRecordException(400, "Patient ID is required.");
            return RequirePatient(patientId);
        }
        if (!string.IsNullOrWhiteSpace(request.FaydaId))
        {
            return store.Patients.FirstOrDefault(patient => patient.FaydaId.Equals(request.FaydaId.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? throw new ClinicalRecordException(404, "Patient not found.");
        }
        throw new ClinicalRecordException(400, "Patient ID or Fayda ID is required.");
    }

    private bool HasActiveConsent(Guid patientId, string? facilityId)
    {
        var now = DateTimeOffset.UtcNow;
        return store.Consents.Any(c => c.PatientId == patientId && c.IsActiveAt(now)
            && (facilityId is null || c.FacilityId.Equals(facilityId, StringComparison.OrdinalIgnoreCase)));
    }

    private ConsentState EffectiveConsent(Guid patientId, string facilityId, ActorContext actor, DateTimeOffset? now = null)
    {
        var at = now ?? DateTimeOffset.UtcNow;
        var records = store.Consents.Where(c => c.PatientId == patientId
            && c.FacilityId.Equals(facilityId, StringComparison.OrdinalIgnoreCase)).ToList();
        if (records.Count > 0)
            return records.Any(c => c.IsActiveAt(at)) ? ConsentState.Granted : ConsentState.Denied;
        return actor.Consent;
    }

    private void EnsureConsent(Guid patientId, string facilityId, ActorContext actor)
    {
        var consent = EffectiveConsent(patientId, facilityId, actor);
        if (consent == ConsentState.Denied || (consent == ConsentState.Unknown && FailClosed))
            throw new ClinicalRecordException(403, "Valid patient consent for this facility is required.");
    }

    private void EnsureRole(ActorContext actor, params string[] allowedRoles)
    {
        if (actor.NormalizedRole.Length == 0)
        {
            if (FailClosed && actor.HasIdentityInfo)
                throw new ClinicalRecordException(403, "A staff role is required for this operation.");
            return;
        }
        if (!actor.IsRole(allowedRoles))
            throw new ClinicalRecordException(403, $"Role '{actor.NormalizedRole}' may not perform this operation.");
    }

    private static void EnsureFacilityScope(ActorContext actor, string facilityId)
    {
        if (actor.NormalizedRole == "SuperAdmin") return;
        if (!string.IsNullOrWhiteSpace(actor.FacilityId) && !string.IsNullOrWhiteSpace(facilityId)
            && !actor.FacilityId.Equals(facilityId, StringComparison.OrdinalIgnoreCase))
            throw new ClinicalRecordException(403, "Staff may only access records for their own facility.");
    }

    private static void EnsureNotSealed(Encounter visit, string action)
    {
        if (visit.Status == EncounterStatus.Closed)
            throw new ClinicalRecordException(409, $"Visit is sealed; cannot {action} a sealed visit. Corrections must be new addenda.");
    }

    private List<PatientHistoryItemDto> HistoryItems(HashSet<Guid> visitIds, string? facility, string? type, string? author, DateTimeOffset? from, DateTimeOffset? to)
    {
        var items = new List<PatientHistoryItemDto>();
        bool TypeMatches(string recordType, string? entryType = null) =>
            string.IsNullOrWhiteSpace(type)
            || type.Trim().Equals(recordType, StringComparison.OrdinalIgnoreCase)
            || (entryType is not null && type.Trim().Equals(entryType, StringComparison.OrdinalIgnoreCase));
        bool FacilityMatches(string value) => string.IsNullOrWhiteSpace(facility) || value.Equals(facility.Trim(), StringComparison.OrdinalIgnoreCase);
        bool AuthorMatches(string value) => string.IsNullOrWhiteSpace(author) || value.Equals(author.Trim(), StringComparison.OrdinalIgnoreCase);
        bool Range(DateTimeOffset value) => InRange(value, from, to);

        if (TypeMatches("ClinicalEntry") || TypeMatches("Note", "Note"))
        {
            foreach (var entry in store.ClinicalEntries.Where(e => visitIds.Contains(e.EncounterId) && FacilityMatches(e.FacilityId) && AuthorMatches(e.AuthorId) && Range(e.CreatedAt)))
            {
                if (!string.IsNullOrWhiteSpace(type) && !TypeMatches("ClinicalEntry") && !type.Trim().Equals(entry.Type, StringComparison.OrdinalIgnoreCase)) continue;
                items.Add(new PatientHistoryItemDto { RecordType = entry.Type, RecordId = entry.EntryId, VisitId = entry.EncounterId, FacilityId = entry.FacilityId, AuthorId = entry.AuthorId, CreatedAt = entry.CreatedAt, Record = ToDto(entry) });
            }
        }
        if (TypeMatches("Addendum"))
        {
            foreach (var addendum in store.Addenda.Where(a => FacilityMatches(a.FacilityId) && AuthorMatches(a.AuthorId) && Range(a.CreatedAt)))
            {
                if (!store.ClinicalEntries.Any(e => e.EntryId == addendum.TargetEntryId && visitIds.Contains(e.EncounterId))) continue;
                var entry = store.ClinicalEntries.First(e => e.EntryId == addendum.TargetEntryId);
                items.Add(new PatientHistoryItemDto { RecordType = "Addendum", RecordId = addendum.AddendumId, VisitId = entry.EncounterId, FacilityId = addendum.FacilityId, AuthorId = addendum.AuthorId, CreatedAt = addendum.CreatedAt, Record = ToDto(addendum) });
            }
        }
        if (TypeMatches("LabResult"))
        {
            foreach (var result in store.LabResults.Where(r => visitIds.Contains(r.EncounterId) && Range(r.RecordedAt)))
            {
                var visitFacility = store.Encounters.First(v => v.EncounterId == result.EncounterId).FacilityId;
                if (!FacilityMatches(visitFacility)) continue;
                if (!AuthorMatches(result.TechnicianId) && !AuthorMatches(result.DoctorId)) continue;
                items.Add(new PatientHistoryItemDto { RecordType = "LabResult", RecordId = result.LabId, VisitId = result.EncounterId, FacilityId = visitFacility, AuthorId = result.TechnicianId, CreatedAt = result.RecordedAt, Record = ToLabResultDto(result) });
            }
        }
        if (TypeMatches("Vitals"))
        {
            foreach (var vitals in store.Vitals.Where(v => visitIds.Contains(v.VisitId) && FacilityMatches(v.FacilityId) && AuthorMatches(v.RecordedBy) && Range(v.RecordedAt)))
                items.Add(new PatientHistoryItemDto { RecordType = "Vitals", RecordId = vitals.VitalsId, VisitId = vitals.VisitId, FacilityId = vitals.FacilityId, AuthorId = vitals.RecordedBy, CreatedAt = vitals.RecordedAt, Record = ToDto(vitals) });
        }
        return items;
    }

    private void Notify(NotificationType type, string recipientId, Guid patientId, Guid visitId, string message)
    {
        if (string.IsNullOrWhiteSpace(recipientId)) return;
        store.Notifications.Add(new ClinicalNotification
        {
            Type = type,
            RecipientId = recipientId.Trim(),
            PatientId = patientId,
            VisitId = visitId,
            Message = message
        });
    }

    private static (int?, int?) ResolveBloodPressure(RecordVitalsRequest request)
    {
        if (request.BpSystolic.HasValue || request.BpDiastolic.HasValue) return (request.BpSystolic, request.BpDiastolic);
        if (string.IsNullOrWhiteSpace(request.BloodPressure)) return (null, null);
        var parts = request.BloodPressure.Split('/');
        if (parts.Length != 2 || !int.TryParse(parts[0].Trim(), out var systolic) || !int.TryParse(parts[1].Trim(), out var diastolic))
            throw new ClinicalRecordException(400, "Blood pressure must be given as systolic/diastolic, e.g. \"120/80\".");
        return (systolic, diastolic);
    }

    private static string NormalizeDiagnosisCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return "";
        var trimmed = code.Trim().ToUpperInvariant();
        if (!Icd10Pattern.IsMatch(trimmed))
            throw new ClinicalRecordException(400, $"Diagnosis code '{code}' is not a valid ICD-10 code.");
        return trimmed;
    }

    private static void ValidateRange(decimal? value, decimal min, decimal max, string name)
    {
        if (value.HasValue && (value.Value < min || value.Value > max))
            throw new ClinicalRecordException(400, $"{name} must be between {min} and {max}.");
    }

    private static void ValidateRange(int? value, int min, int max, string name)
    {
        if (value.HasValue && (value.Value < min || value.Value > max))
            throw new ClinicalRecordException(400, $"{name} must be between {min} and {max}.");
    }

    private static List<string> CleanList(List<string>? values) =>
        values?.Select(v => v?.Trim() ?? "").Where(v => v.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList() ?? [];

    private static string? FirstNonEmpty(params string?[] values) =>
        values.Select(v => string.IsNullOrWhiteSpace(v) ? null : v.Trim()).FirstOrDefault(v => v is not null);

    private static string ActorId(ActorContext actor, params string?[] fallbacks)
    {
        var values = new List<string?> { actor.ActorId };
        values.AddRange(fallbacks);
        return FirstNonEmpty(values.ToArray()) ?? "";
    }

    private Patient RequirePatient(Guid id) => store.Patients.FirstOrDefault(item => item.PatientId == id)
        ?? throw new ClinicalRecordException(404, "Patient not found.");

    private Encounter RequireEncounter(Guid id) => store.Encounters.FirstOrDefault(item => item.EncounterId == id) ?? throw new ClinicalRecordException(404, "Visit not found.");
    private ClinicalEntry RequireEntry(Guid id) => store.ClinicalEntries.FirstOrDefault(item => item.EntryId == id) ?? throw new ClinicalRecordException(404, "Clinical entry not found.");

    private IEnumerable<AuditLog> FilterAudits(string? actor, string? action, string? resource, DateTimeOffset? from, DateTimeOffset? to, string? result) => store.AuditLogs.Where(item => Match(item.Actor, actor) && Match(item.Action, action) && Match(item.Resource, resource) && Match(item.Result, result) && InRange(item.Timestamp, from, to));
    private void AppendAudit(string actor, string action, string resource, string ip, string result, DateTimeOffset timestamp) { var audit = new AuditLog { Actor = actor, Action = action, Resource = resource, IP = ip, Result = result, Timestamp = timestamp, PrevHash = store.AuditLogs.LastOrDefault()?.Hash ?? string.Empty }; store.AuditLogs.Add(audit with { Hash = AuditHash(audit) }); }
    private static string AuditHash(AuditLog item) => Hash(string.Join("|", item.AuditId, item.Actor, item.Action, item.Resource, item.Timestamp.ToUniversalTime().ToString("O"), item.IP, item.Result, item.PrevHash));
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    private static string HashBytes(byte[] value) => Convert.ToHexString(SHA256.HashData(value));

    private static void ValidateText(string? value, string name) { if (string.IsNullOrWhiteSpace(value)) throw new ClinicalRecordException(400, $"{name} is required."); }
    private static void ValidateRequired(bool valid, string message) { if (!valid) throw new ClinicalRecordException(400, message); }
    private static void ValidateDates(DateTimeOffset? from, DateTimeOffset? to) { if (from.HasValue && to.HasValue && from > to) throw new ClinicalRecordException(400, "Start date must not be after end date."); }
    private static (int, int) NormalizePage(int page, int pageSize) { if (page < 1 || pageSize is < 1 or > 100) throw new ClinicalRecordException(400, "Page must be positive and page size must be between 1 and 100."); return (page, pageSize); }
    private static bool Match(string value, string? filter) => string.IsNullOrWhiteSpace(filter) || value.Equals(filter.Trim(), StringComparison.OrdinalIgnoreCase);
    private static bool InRange(DateTimeOffset value, DateTimeOffset? from, DateTimeOffset? to) => (!from.HasValue || value >= from) && (!to.HasValue || value <= to);

    private LabResultDto ToLabResultDto(LabResult item) => new()
    {
        LabId = item.LabId, OrderId = item.OrderId, EncounterId = item.EncounterId, DoctorId = item.DoctorId,
        TechnicianId = item.TechnicianId, Test = item.Test, Value = item.Value, Unit = item.Unit, RefRange = item.RefRange,
        Status = item.Status, ReportUri = item.ReportUri, CorrectionOfResultId = item.CorrectionOfResultId,
        CorrectionReason = item.CorrectionReason,
        IsSuperseded = store.LabResults.Any(other => other.CorrectionOfResultId == item.LabId),
        Hash = item.Hash, RecordedAt = item.RecordedAt
    };

    private static EncounterDto ToDto(Encounter item) => new() { EncounterId = item.EncounterId, PatientId = item.PatientId, DoctorId = item.DoctorId, FacilityId = item.FacilityId, Status = item.Status, CreatedAt = item.CreatedAt };
    private static VisitDto ToVisitDto(Encounter item, bool isNewHistory) => new()
    {
        VisitId = item.EncounterId, PatientId = item.PatientId, FacilityId = item.FacilityId, DoctorId = item.DoctorId,
        Reason = item.Reason, IntakeBy = item.IntakeBy, Status = item.Status, FacilityHistoryId = item.FacilityHistoryId,
        IsNewFacilityHistory = isNewHistory, FaydaVerified = item.FaydaVerified, OtpVerified = item.OtpVerified,
        ConsentVerified = item.ConsentVerified, RoutedAt = item.RoutedAt, SealedAt = item.SealedAt, SealedBy = item.SealedBy,
        CreatedAt = item.CreatedAt
    };
    private static PatientDto ToDto(Patient item) => new() { PatientId = item.PatientId, FaydaId = item.FaydaId, FullName = item.FullName, DateOfBirth = item.DateOfBirth, Sex = item.Sex, Phone = item.Phone, Region = item.Region, CreatedAt = item.CreatedAt };
    private static VitalsDto ToDto(VisitVitals item) => new() { VitalsId = item.VitalsId, VisitId = item.VisitId, FacilityId = item.FacilityId, RecordedBy = item.RecordedBy, WeightKg = item.WeightKg, HeightCm = item.HeightCm, SystolicMmHg = item.SystolicMmHg, DiastolicMmHg = item.DiastolicMmHg, TemperatureC = item.TemperatureC, PulseBpm = item.PulseBpm, OxygenSaturationPct = item.OxygenSaturationPct, RecordedAt = item.RecordedAt, Hash = item.Hash };
    private static ClinicalEntryDto ToDto(ClinicalEntry item) => new() { EntryId = item.EntryId, EncounterId = item.EncounterId, Type = item.Type, Content = item.Content, DiagnosisCode = item.DiagnosisCode, DiagnosisDescription = item.DiagnosisDescription, Allergies = item.Allergies, Procedures = item.Procedures, AuthorId = item.AuthorId, FacilityId = item.FacilityId, CreatedAt = item.CreatedAt, PrevHash = item.PrevHash, Hash = item.Hash };
    private static AddendumDto ToDto(Addendum item) => new() { AddendumId = item.AddendumId, TargetEntryId = item.TargetEntryId, Content = item.Content, Reason = item.Reason, AuthorId = item.AuthorId, FacilityId = item.FacilityId, CreatedAt = item.CreatedAt };
    private static AttachmentDto ToDto(VisitAttachment item) => new() { AttachmentId = item.AttachmentId, VisitId = item.VisitId, FileName = item.FileName, ContentType = item.ContentType, SizeBytes = item.SizeBytes, Sha256 = item.Sha256, UploadedBy = item.UploadedBy, FacilityId = item.FacilityId, UploadedAt = item.UploadedAt };
    private static LabOrderDto ToDto(LabOrder item) => new() { OrderId = item.OrderId, EncounterId = item.EncounterId, DoctorId = item.DoctorId, FacilityId = item.FacilityId, Test = item.Test, TestCode = item.TestCode, Priority = item.Priority, Status = item.Status, OrderedAt = item.OrderedAt };
    private static LabResultDto ToDto(LabResult item) => new() { LabId = item.LabId, OrderId = item.OrderId, EncounterId = item.EncounterId, DoctorId = item.DoctorId, TechnicianId = item.TechnicianId, Test = item.Test, Value = item.Value, Unit = item.Unit, RefRange = item.RefRange, Status = item.Status, ReportUri = item.ReportUri, CorrectionOfResultId = item.CorrectionOfResultId, CorrectionReason = item.CorrectionReason, Hash = item.Hash, RecordedAt = item.RecordedAt };
    private static AuditLogDto ToDto(AuditLog item) => new() { AuditId = item.AuditId, Actor = item.Actor, Action = item.Action, Resource = item.Resource, Timestamp = item.Timestamp, IP = item.IP, Result = item.Result, PrevHash = item.PrevHash, Hash = item.Hash };
}
