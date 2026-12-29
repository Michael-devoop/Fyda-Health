using System.Buffers.Binary;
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
using FydaHealth.Api.Modules.Laboratory.Services;
using FaydaHealth.Prescriptions.Services;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Authorization.Consent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace FydaHealth.Api.Modules.ClinicalRecords.Services;

/// <summary>
/// Clinical core module: intake visits + vitals + doctor routing, append-only
/// clinical entries/addenda, per-facility history, attachments, laboratory orders/
/// results, and FHIR read models. Clinical records and the audit hash chain are
/// persisted in the `clinical` schema; laboratory orders/results are persisted in the
/// `laboratory` schema under a shared PostgreSQL transaction, and clinical notification
/// events are stored in `clinical.clinical_notifications` in the same transaction as the
/// action that raised them. Patient and consent records are canonical in the `identity`
/// schema through IPatientStore and IConsentChecker; medication FHIR reads come through
/// the prescriptions read seam.
/// </summary>
public sealed class ClinicalRecordsService(
    IDbContextFactory<ClinicalDbContext> dbFactory,
    IDbContextFactory<LaboratoryDbContext> labDbFactory,
    IPatientStore patientStore,
    IConsentChecker consentChecker,
    IMedicationReadService medicationReadService,
    TimeProvider timeProvider) : IClinicalRecordsService
{
    private static readonly Regex Icd10Pattern = new("^[A-Za-z][0-9]{2}(\\.[0-9A-Za-z]{1,4})?$", RegexOptions.Compiled);
    private static readonly SemaphoreSlim WriteGate = new(1, 1);
    private const long MaxAttachmentBytes = 10 * 1024 * 1024;

    private DateTimeOffset Now() => ClinicalAuditChain.TruncateToMicroseconds(timeProvider.GetUtcNow());

    public bool FailClosed { get; init; }

    // ---------------------------------------------------------------- infrastructure

    private async Task<T> WriteAsync<T>(
        Func<ClinicalDbContext, CancellationToken, Task<T>> body,
        CancellationToken cancellationToken)
    {
        await WriteGate.WaitAsync(cancellationToken);
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
            IDbContextTransaction? transaction = null;
            if (db.Database.IsRelational())
            {
                transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            }

            try
            {
                var result = await body(db, cancellationToken);
                if (transaction is not null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }
                return result;
            }
            finally
            {
                if (transaction is not null)
                {
                    await transaction.DisposeAsync();
                }
            }
        }
        finally
        {
            WriteGate.Release();
        }
    }

    /// <summary>
    /// Runs a clinical write together with laboratory changes in one PostgreSQL
    /// transaction. The two module contexts stay separate (each owns its schema and
    /// migrations history) but share the same Npgsql connection/transaction when the
    /// provider is relational, so visit/audit writes and lab order/result writes commit
    /// or roll back together. In-memory tests keep independent contexts guarded by WriteGate.
    /// </summary>
    private async Task<T> WriteWithLabAsync<T>(
        Func<ClinicalDbContext, LaboratoryDbContext, CancellationToken, Task<T>> body,
        CancellationToken cancellationToken)
    {
        await WriteGate.WaitAsync(cancellationToken);
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
            await using var labDb = await labDbFactory.CreateDbContextAsync(cancellationToken);
            IDbContextTransaction? transaction = null;
            try
            {
                if (db.Database.IsRelational() && labDb.Database.IsRelational())
                {
                    await db.Database.OpenConnectionAsync(cancellationToken);
                    var connection = db.Database.GetDbConnection();
                    labDb.Database.SetDbConnection(connection, contextOwnsConnection: false);
                    transaction = await db.Database.BeginTransactionAsync(cancellationToken);
                    await labDb.Database.UseTransactionAsync(transaction.GetDbTransaction(), cancellationToken);
                }

                var result = await body(db, labDb, cancellationToken);
                if (transaction is not null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }
                return result;
            }
            finally
            {
                if (transaction is not null)
                {
                    await transaction.DisposeAsync();
                }
            }
        }
        finally
        {
            WriteGate.Release();
        }
    }

    private static long AdvisoryKey(string name)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("fydahealth:clinical:" + name));
        return BinaryPrimitives.ReadInt64BigEndian(hash);
    }

    private static async Task AcquireAdvisoryLockAsync(
        ClinicalDbContext db,
        string name,
        CancellationToken cancellationToken)
    {
        if (!db.Database.IsNpgsql()) return;
        var key = AdvisoryKey(name);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({key})",
            cancellationToken);
    }

    private static async Task<Encounter?> LockEncounterAsync(
        ClinicalDbContext db,
        Guid encounterId,
        CancellationToken cancellationToken)
    {
        if (!db.Database.IsNpgsql())
        {
            return await db.Encounters.FirstOrDefaultAsync(
                encounter => encounter.EncounterId == encounterId,
                cancellationToken);
        }

        return await db.Encounters
            .FromSqlInterpolated(
                $"SELECT * FROM clinical.encounters WHERE encounter_id = {encounterId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static async Task<LabOrder?> LockLabOrderAsync(
        LaboratoryDbContext db,
        Guid orderId,
        CancellationToken cancellationToken)
    {
        if (!db.Database.IsNpgsql())
        {
            return await db.LabOrders.FirstOrDefaultAsync(
                order => order.OrderId == orderId,
                cancellationToken);
        }

        return await db.LabOrders
            .FromSqlInterpolated(
                $"SELECT * FROM laboratory.lab_orders WHERE order_id = {orderId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static async Task<LabResult?> LockLabResultAsync(
        LaboratoryDbContext db,
        Guid resultId,
        CancellationToken cancellationToken)
    {
        if (!db.Database.IsNpgsql())
        {
            return await db.LabResults.FirstOrDefaultAsync(
                result => result.LabId == resultId,
                cancellationToken);
        }

        return await db.LabResults
            .FromSqlInterpolated(
                $"SELECT * FROM laboratory.lab_results WHERE lab_id = {resultId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<AuditLog> AppendAuditAsync(
        ClinicalDbContext db,
        string actor,
        string action,
        string resource,
        string ip,
        string result,
        DateTimeOffset timestamp,
        CancellationToken cancellationToken)
    {
        await AcquireAdvisoryLockAsync(db, "audit-chain", cancellationToken);

        var stored = await db.AuditLogs
            .AsNoTracking()
            .OrderByDescending(item => item.Sequence)
            .Select(item => new { item.Sequence, item.Hash })
            .FirstOrDefaultAsync(cancellationToken);

        var pending = db.ChangeTracker.Entries<AuditLog>()
            .Where(entry => entry.State == EntityState.Added)
            .Select(entry => entry.Entity)
            .OrderByDescending(item => item.Sequence)
            .FirstOrDefault();

        var previousSequence = stored?.Sequence ?? 0;
        var previousHash = stored?.Hash ?? string.Empty;
        if (pending is not null && pending.Sequence > previousSequence)
        {
            previousSequence = pending.Sequence;
            previousHash = pending.Hash;
        }

        var audit = new AuditLog
        {
            Actor = actor,
            Action = action,
            Resource = resource,
            IP = ip,
            Result = result,
            Timestamp = timestamp,
            PrevHash = previousHash,
            Sequence = previousSequence + 1
        };
        audit = audit with { Hash = ClinicalAuditChain.AuditHash(audit) };
        db.AuditLogs.Add(audit);
        return audit;
    }

    // ---------------------------------------------------------------- legacy API

    public Task<EncounterDto> CreateEncounter(CreateEncounterRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.PatientId != Guid.Empty, "Patient ID is required.");
        ValidateText(request.DoctorId, "Doctor ID");
        ValidateText(request.FacilityId, "Facility ID");
        return WriteAsync(async (db, ct) =>
        {
            EnsureRole(actor, "Doctor", "Admin");
            var facilityId = request.FacilityId.Trim();
            var doctorId = request.DoctorId.Trim();
            EnsureFacilityScope(actor, facilityId);
            if (!actor.IsRole("Admin")
                && !string.IsNullOrWhiteSpace(actor.ActorId)
                && !actor.ActorId.Equals(doctorId, StringComparison.OrdinalIgnoreCase))
                throw new ClinicalRecordException(403, "A doctor may only create an encounter assigned to themselves.");
            if (!actor.IsRole("Admin"))
                await EnsureConsentAsync(request.PatientId, facilityId, actor, ct);

            await RequirePatientAsync(request.PatientId, ct);
            var encounter = new Encounter
            {
                PatientId = request.PatientId,
                DoctorId = doctorId,
                FacilityId = facilityId,
                CreatedAt = Now()
            };
            db.Encounters.Add(encounter);
            await AppendAuditAsync(db, ActorId(actor, "system"), "EncounterCreated", encounter.EncounterId.ToString(), ip, "Success", encounter.CreatedAt, ct);
            await db.SaveChangesAsync(ct);
            return ToDto(encounter);
        }, cancellationToken);
    }

    public Task<IReadOnlyList<ClinicalEntryDto>> GetEntries(Guid encounterId, ActorContext actor, string ip, CancellationToken cancellationToken = default)
        => WriteAsync(async (db, ct) =>
        {
            EnsureRole(actor, "Doctor", "Nurse", "LabTechnician", "Admin");
            var encounter = await RequireEncounterAsync(db, encounterId, ct);
            await EnsureLegacyReadAccessAsync(encounter, actor, ct);
            await AppendAuditAsync(db, ActorId(actor, "system"), "ClinicalEntryRead", encounterId.ToString(), ip, "Success", Now(), ct);
            var entries = await db.ClinicalEntries
                .AsNoTracking()
                .Where(entry => entry.EncounterId == encounterId)
                .OrderBy(entry => entry.CreatedAt)
                .ThenBy(entry => entry.Sequence)
                .ToListAsync(ct);
            await db.SaveChangesAsync(ct);
            return (IReadOnlyList<ClinicalEntryDto>)entries.Select(ToDto).ToList();
        }, cancellationToken);

    public Task<ClinicalEntryDto> GetEntry(Guid entryId, ActorContext actor, string ip, CancellationToken cancellationToken = default)
        => WriteAsync(async (db, ct) =>
        {
            EnsureRole(actor, "Doctor", "Nurse", "LabTechnician", "Admin");
            var entry = await RequireEntryAsync(db, entryId, ct);
            var encounter = await RequireEncounterAsync(db, entry.EncounterId, ct);
            await EnsureLegacyReadAccessAsync(encounter, actor, ct);
            await AppendAuditAsync(db, ActorId(actor, "system"), "ClinicalEntryRead", entryId.ToString(), ip, "Success", Now(), ct);
            await db.SaveChangesAsync(ct);
            return ToDto(entry);
        }, cancellationToken);

    public Task<IReadOnlyList<AddendumDto>> GetAddenda(Guid entryId, ActorContext actor, string ip, CancellationToken cancellationToken = default)
        => WriteAsync(async (db, ct) =>
        {
            EnsureRole(actor, "Doctor", "Nurse", "LabTechnician", "Admin");
            var entry = await RequireEntryAsync(db, entryId, ct);
            var encounter = await RequireEncounterAsync(db, entry.EncounterId, ct);
            await EnsureLegacyReadAccessAsync(encounter, actor, ct);
            await AppendAuditAsync(db, ActorId(actor, "system"), "AddendumRead", entryId.ToString(), ip, "Success", Now(), ct);
            var addenda = await db.Addenda
                .AsNoTracking()
                .Where(item => item.TargetEntryId == entryId)
                .OrderBy(item => item.CreatedAt)
                .ThenBy(item => item.AddendumId)
                .ToListAsync(ct);
            await db.SaveChangesAsync(ct);
            return (IReadOnlyList<AddendumDto>)addenda.Select(ToDto).ToList();
        }, cancellationToken);

    public Task<LabOrderDto> CancelLabOrder(Guid orderId, ActorContext actor, string ip, CancellationToken cancellationToken = default)
    {
        return WriteWithLabAsync(async (db, labDb, ct) =>
        {
            EnsureRole(actor, "Doctor");
            var orderRef = await labDb.LabOrders
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.OrderId == orderId, ct)
                ?? throw new ClinicalRecordException(404, "Lab order not found.");
            var encounter = await LockEncounterAsync(db, orderRef.EncounterId, ct)
                ?? throw new ClinicalRecordException(404, "Visit not found.");
            var order = await LockLabOrderAsync(labDb, orderId, ct)
                ?? throw new ClinicalRecordException(404, "Lab order not found.");
            EnsureFacilityScope(actor, encounter.FacilityId);
            await EnsureConsentAsync(encounter.PatientId, encounter.FacilityId, actor, ct);
            if (!string.IsNullOrWhiteSpace(encounter.DoctorId)
                && !string.IsNullOrWhiteSpace(actor.ActorId)
                && !encounter.DoctorId.Equals(actor.ActorId, StringComparison.OrdinalIgnoreCase))
                throw new ClinicalRecordException(403, "Only the visit's doctor may cancel its lab orders.");
            if (order.Status != LabOrderStatus.Ordered)
                throw new ClinicalRecordException(409, "Only ordered lab tests can be cancelled.");

            order.Status = LabOrderStatus.Cancelled;
            var orders = await labDb.LabOrders
                .AsNoTracking()
                .Where(item => item.EncounterId == order.EncounterId)
                .ToListAsync(ct);
            var allDone = orders.All(item => item.OrderId == order.OrderId
                ? true
                : item.Status is LabOrderStatus.Completed or LabOrderStatus.Cancelled);
            if (allDone && encounter.Status == EncounterStatus.Open)
                encounter.Status = EncounterStatus.AwaitingDoctor;

            await AppendAuditAsync(db, ActorId(actor, "system"), "LabOrderCancelled", orderId.ToString(), ip, "Success", Now(), ct);
            await labDb.SaveChangesAsync(ct);
            await db.SaveChangesAsync(ct);
            return ToDto(order);
        }, cancellationToken);
    }

    public async Task<PagedResult<AuditLogDto>> GetAuditLogs(
        string? actor,
        string? action,
        string? resource,
        DateTimeOffset? from,
        DateTimeOffset? to,
        string? result,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ValidateDates(from, to);
        (page, pageSize) = NormalizePage(page, pageSize);

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var query = db.AuditLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(actor))
        {
            var value = actor.Trim().ToLower();
            query = query.Where(item => item.Actor.ToLower() == value);
        }
        if (!string.IsNullOrWhiteSpace(action))
        {
            var value = action.Trim().ToLower();
            query = query.Where(item => item.Action.ToLower() == value);
        }
        if (!string.IsNullOrWhiteSpace(resource))
        {
            var value = resource.Trim().ToLower();
            query = query.Where(item => item.Resource.ToLower() == value);
        }
        if (!string.IsNullOrWhiteSpace(result))
        {
            var value = result.Trim().ToLower();
            query = query.Where(item => item.Result.ToLower() == value);
        }
        if (from.HasValue) query = query.Where(item => item.Timestamp >= from.Value);
        if (to.HasValue) query = query.Where(item => item.Timestamp <= to.Value);

        var total = await query.CountAsync(cancellationToken);
        var logs = await query
            .OrderByDescending(item => item.Timestamp)
            .ThenByDescending(item => item.Sequence)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditLogDto>
        {
            Items = logs.Select(ToDto).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<AuditLogDto> GetAuditLog(Guid auditId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var audit = await db.AuditLogs
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.AuditId == auditId, cancellationToken)
            ?? throw new ClinicalRecordException(404, "Audit log not found.");
        return ToDto(audit);
    }

    public Task<PagedResult<RecordSearchResultDto>> SearchRecords(
        string? faydaId,
        Guid? encounterId,
        string? facilityId,
        string? authorId,
        string? recordType,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        ActorContext actor,
        string ip,
        CancellationToken cancellationToken = default)
    {
        ValidateDates(from, to);
        (page, pageSize) = NormalizePage(page, pageSize);
        return WriteWithLabAsync(async (db, labDb, ct) =>
        {
            EnsureRole(actor, "Doctor", "Nurse", "LabTechnician", "Admin");
            var isAdmin = actor.IsRole("Admin");
            string? scopedFacility = null;
            if (!isAdmin)
            {
                if (string.IsNullOrWhiteSpace(actor.FacilityId))
                    throw new ClinicalRecordException(403, "A facility claim is required for this operation.");
                scopedFacility = actor.FacilityId.Trim();
                if (!string.IsNullOrWhiteSpace(facilityId)
                    && !scopedFacility.Equals(facilityId.Trim(), StringComparison.OrdinalIgnoreCase))
                    throw new ClinicalRecordException(403, "Staff may only search records for their own facility.");
                if (actor.Consent == ConsentState.Denied)
                    throw new ClinicalRecordException(403, "Patient consent has been refused for this access.");
            }
            else if (!string.IsNullOrWhiteSpace(facilityId))
            {
                scopedFacility = facilityId.Trim();
            }

            Patient? patient = null;
            if (!string.IsNullOrWhiteSpace(faydaId))
            {
                patient = await patientStore.FindByFaydaIdAsync(faydaId, ct)
                    ?? throw new ClinicalRecordException(404, "Patient not found.");
            }

            var encounters = await db.Encounters
                .AsNoTracking()
                .Where(encounter => (!encounterId.HasValue || encounter.EncounterId == encounterId.Value)
                    && (patient == null || encounter.PatientId == patient.Id)
                    && (scopedFacility == null || encounter.FacilityId.ToLower() == scopedFacility.ToLower()))
                .ToListAsync(ct);
            if (!isAdmin)
            {
                var consented = new List<Encounter>();
                foreach (var encounter in encounters)
                {
                    var consent = await EffectiveConsentAsync(encounter.PatientId, encounter.FacilityId, actor, ct);
                    if (consent == ConsentState.Denied || (FailClosed && consent == ConsentState.Unknown))
                        continue;
                    consented.Add(encounter);
                }
                encounters = consented;
            }
            var encounterIds = encounters.Select(encounter => encounter.EncounterId).ToHashSet();
            var encounterMap = encounters.ToDictionary(encounter => encounter.EncounterId);

            var entries = encounterIds.Count == 0
                ? []
                : await db.ClinicalEntries
                    .AsNoTracking()
                    .Where(entry => encounterIds.Contains(entry.EncounterId))
                    .ToListAsync(ct);
            var entryIds = entries.Select(entry => entry.EntryId).ToHashSet();
            var entryMap = entries.ToDictionary(entry => entry.EntryId);

            var addenda = entryIds.Count == 0
                ? []
                : await db.Addenda
                    .AsNoTracking()
                    .Where(addendum => entryIds.Contains(addendum.TargetEntryId))
                    .ToListAsync(ct);
            var labResults = encounterIds.Count == 0 || !(recordType is null or "LabResult")
                ? []
                : await labDb.LabResults
                    .AsNoTracking()
                    .Where(result => encounterIds.Contains(result.EncounterId))
                    .ToListAsync(ct);

            var results = new List<RecordSearchResultDto>();
            if (recordType is null or "ClinicalEntry" or "Note")
            {
                results.AddRange(entries
                    .Where(item => encounterIds.Contains(item.EncounterId)
                        && Match(item.FacilityId, scopedFacility)
                        && Match(item.AuthorId, authorId)
                        && InRange(item.CreatedAt, from, to))
                    .Select(item => new RecordSearchResultDto
                    {
                        RecordType = "ClinicalEntry",
                        RecordId = item.EntryId,
                        EncounterId = item.EncounterId,
                        FacilityId = item.FacilityId,
                        AuthorId = item.AuthorId,
                        CreatedAt = item.CreatedAt,
                        Record = ToDto(item)
                    }));
            }

            if (recordType is null or "Addendum")
            {
                results.AddRange(addenda
                    .Where(item => entryMap.TryGetValue(item.TargetEntryId, out var target)
                        && encounterIds.Contains(target.EncounterId)
                        && Match(target.FacilityId, scopedFacility)
                        && Match(item.FacilityId, scopedFacility)
                        && Match(item.AuthorId, authorId)
                        && InRange(item.CreatedAt, from, to))
                    .Select(item =>
                    {
                        var entry = entryMap[item.TargetEntryId];
                        return new RecordSearchResultDto
                        {
                            RecordType = "Addendum",
                            RecordId = item.AddendumId,
                            EncounterId = entry.EncounterId,
                            FacilityId = item.FacilityId,
                            AuthorId = item.AuthorId,
                            CreatedAt = item.CreatedAt,
                            Record = ToDto(item)
                        };
                    }));
            }

            if (recordType is null or "LabResult")
            {
                results.AddRange(labResults
                    .Where(item => encounterIds.Contains(item.EncounterId)
                        && encounterMap.TryGetValue(item.EncounterId, out var encounter)
                        && Match(encounter.FacilityId, scopedFacility)
                        && Match(item.DoctorId, authorId)
                        && InRange(item.RecordedAt, from, to))
                    .Select(item =>
                    {
                        var encounter = encounterMap[item.EncounterId];
                        return new RecordSearchResultDto
                        {
                            RecordType = "LabResult",
                            RecordId = item.LabId,
                            EncounterId = item.EncounterId,
                            FacilityId = encounter.FacilityId,
                            AuthorId = item.DoctorId,
                            CreatedAt = item.RecordedAt,
                            Record = ToLabResultDto(item, labResults)
                        };
                    }));
            }

            var ordered = results
                .OrderByDescending(item => item.CreatedAt)
                .ThenBy(item => item.RecordId)
                .ToList();
            await AppendAuditAsync(db, ActorId(actor, "system"), "RecordSearch", "records", ip, "Success", Now(), ct);
            await db.SaveChangesAsync(ct);
            return new PagedResult<RecordSearchResultDto>
            {
                Items = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = ordered.Count
            };
        }, cancellationToken);
    }

    public async Task<bool> VerifyAuditChain(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var logs = await db.AuditLogs
            .AsNoTracking()
            .OrderBy(item => item.Sequence)
            .ToListAsync(cancellationToken);
        return ClinicalAuditChain.Verify(logs);
    }

    // ---------------------------------------------------------------- patients (canonical identity store)

    public Task<PatientDto> RegisterPatient(RegisterPatientRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default)
    {
        ValidateText(request.FaydaId, "Fayda ID");
        ValidateText(request.FullName, "Full name");
        if (request.DateOfBirth > DateOnly.FromDateTime(Now().UtcDateTime))
            throw new ClinicalRecordException(400, "Date of birth must not be in the future.");

        return WriteAsync(async (db, ct) =>
        {
            EnsureRole(actor, "Receptionist", "Nurse", "Doctor", "Admin");
            if (await patientStore.FindByFaydaIdAsync(request.FaydaId, ct) is not null)
                throw new ClinicalRecordException(409, "A patient with this Fayda ID already exists.");

            var patient = new Patient
            {
                Id = Guid.NewGuid(),
                FaydaId = request.FaydaId.Trim(),
                NormalizedFaydaId = IdentityNormalization.NormalizeFaydaId(request.FaydaId),
                FullName = request.FullName.Trim(),
                DateOfBirth = request.DateOfBirth,
                Sex = request.Sex?.Trim() ?? "",
                Phone = request.Phone?.Trim() ?? "",
                Region = request.Region?.Trim() ?? "",
                CreatedAt = Now()
            };
            if (!await patientStore.AddIfMissingAsync(patient, ct))
                throw new ClinicalRecordException(409, "A patient with this Fayda ID already exists.");

            await AppendAuditAsync(db, ActorId(actor, ""), "PatientRegistered", patient.Id.ToString(), ip, "Success", Now(), ct);
            await db.SaveChangesAsync(ct);
            return ToDto(patient);
        }, cancellationToken);
    }

    public Task<PatientDto> GetPatient(Guid patientId, ActorContext actor, string ip, CancellationToken cancellationToken = default)
        => WriteAsync(async (db, ct) =>
        {
            EnsureRole(actor, "Receptionist", "Nurse", "Doctor", "LabTechnician", "Pharmacist", "Admin");
            var patient = await RequirePatientAsync(patientId, ct);
            await AppendAuditAsync(db, ActorId(actor, "system"), "PatientRead", patientId.ToString(), ip, "Success", Now(), ct);
            await db.SaveChangesAsync(ct);
            return ToDto(patient);
        }, cancellationToken);

    public Task<PatientDto> FindPatientByFaydaId(string? faydaId, ActorContext actor, string ip, CancellationToken cancellationToken = default)
    {
        ValidateText(faydaId, "Fayda ID");
        return WriteAsync(async (db, ct) =>
        {
            EnsureRole(actor, "Receptionist", "Nurse", "Doctor", "Pharmacist", "Admin");
            var patient = await patientStore.FindByFaydaIdAsync(faydaId!.Trim(), ct)
                ?? throw new ClinicalRecordException(404, "Patient not found.");
            await AppendAuditAsync(db, ActorId(actor, "system"), "PatientRead", patient.Id.ToString(), ip, "Success", Now(), ct);
            await db.SaveChangesAsync(ct);
            return ToDto(patient);
        }, cancellationToken);
    }

    // ---------------------------------------------------------------- intake

    public Task<VisitDto> OpenVisit(OpenVisitRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default)
    {
        ValidateText(request.Reason, "Visit reason");
        var effectiveActor = actor.WithConsent(request.ConsentGranted).WithOtp(request.OtpVerified);
        return WriteAsync(async (db, ct) =>
        {
            EnsureRole(effectiveActor, "Receptionist", "Nurse", "Doctor");
            var facilityId = FirstNonEmpty(request.FacilityId, effectiveActor.FacilityId)
                ?? throw new ClinicalRecordException(400, "Facility ID is required.");
            EnsureFacilityScope(effectiveActor, facilityId);

            var patient = await ResolveIntakePatientAsync(request, ct);
            var faydaVerified = request.FaydaVerified == true
                || (!string.IsNullOrWhiteSpace(request.FaydaId)
                    && patient.FaydaId.Equals(request.FaydaId.Trim(), StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(request.FaydaId) && !string.IsNullOrWhiteSpace(patient.FaydaId)
                && !patient.FaydaId.Equals(request.FaydaId.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new ClinicalRecordException(403, "Fayda verification failed for this patient.");

            var otpVerified = effectiveActor.OtpVerified == true || request.OtpVerified == true
                || !string.IsNullOrWhiteSpace(request.OtpCode);
            var otpExplicitlyRefused = (effectiveActor.OtpVerified == false || request.OtpVerified == false)
                && string.IsNullOrWhiteSpace(request.OtpCode);
            if (otpExplicitlyRefused || (!otpVerified && FailClosed))
                throw new ClinicalRecordException(403, "OTP verification is required before opening a visit (FR-414).");

            var consent = await EffectiveConsentAsync(patient.Id, facilityId, effectiveActor, ct);
            if (consent == ConsentState.Denied || (consent == ConsentState.Unknown && FailClosed))
                throw new ClinicalRecordException(403, "Valid patient consent for this facility is required (FR-401, FR-420).");

            var normalizedFacilityId = facilityId.ToLowerInvariant();
            await AcquireAdvisoryLockAsync(db, $"facility-history:{patient.Id}:{normalizedFacilityId}", ct);
            var history = await db.FacilityHistories.FirstOrDefaultAsync(
                item => item.PatientId == patient.Id && item.NormalizedFacilityId == normalizedFacilityId,
                ct);
            var now = Now();
            var isNewHistory = history is null;
            if (isNewHistory)
            {
                history = new FacilityHistory
                {
                    PatientId = patient.Id,
                    FacilityId = facilityId,
                    NormalizedFacilityId = normalizedFacilityId,
                    CreatedAt = now,
                    LastVisitAt = now
                };
                db.FacilityHistories.Add(history);
            }
            else
            {
                history!.LastVisitAt = now;
            }

            var visit = new Encounter
            {
                PatientId = patient.Id,
                FacilityId = facilityId,
                DoctorId = request.DoctorId?.Trim() ?? "",
                Reason = request.Reason.Trim(),
                IntakeBy = ActorId(effectiveActor, request.NurseId),
                FacilityHistoryId = history.HistoryId,
                FaydaVerified = faydaVerified,
                OtpVerified = otpVerified,
                ConsentVerified = consent == ConsentState.Granted,
                Status = EncounterStatus.Open,
                CreatedAt = now
            };
            db.Encounters.Add(visit);
            await AppendAuditAsync(db, visit.IntakeBy, "VisitCreated", visit.EncounterId.ToString(), ip, "Success", visit.CreatedAt, ct);
            await db.SaveChangesAsync(ct);
            return ToVisitDto(visit, isNewHistory);
        }, cancellationToken);
    }

    public Task<FacilityHistoryDto> GetFacilityHistory(Guid patientId, string? facilityId, ActorContext actor, string ip, CancellationToken cancellationToken = default)
        => WriteWithLabAsync(async (db, labDb, ct) =>
        {
            EnsureRole(actor, "Nurse", "Doctor");
            var patient = await RequirePatientAsync(patientId, ct);
            var facility = FirstNonEmpty(facilityId, actor.FacilityId);
            if (facility is null)
            {
                facility = await db.Encounters
                    .AsNoTracking()
                    .Where(visit => visit.PatientId == patientId)
                    .OrderByDescending(visit => visit.CreatedAt)
                    .Select(visit => visit.FacilityId)
                    .FirstOrDefaultAsync(ct);
            }
            if (facility is null)
                throw new ClinicalRecordException(400, "Facility ID is required.");

            EnsureFacilityScope(actor, facility);
            await EnsureConsentAsync(patientId, facility, actor, ct);

            var normalized = facility.ToLowerInvariant();
            var history = await db.FacilityHistories
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.PatientId == patientId && item.NormalizedFacilityId == normalized, ct);
            var visits = await db.Encounters
                .AsNoTracking()
                .Where(visit => visit.PatientId == patientId && visit.FacilityId.ToLower() == normalized)
                .ToListAsync(ct);
            visits = visits.OrderByDescending(visit => visit.CreatedAt).ToList();
            var visitIds = visits.Select(visit => visit.EncounterId).ToHashSet();
            var historyItems = await BuildHistoryItemsAsync(db, labDb, visitIds, visits, facility, null, null, null, null, ct);
            await AppendAuditAsync(db, ActorId(actor, "system"), "FacilityHistoryRead", patientId.ToString(), ip, "Success", Now(), ct);
            await db.SaveChangesAsync(ct);

            return new FacilityHistoryDto
            {
                PatientId = patientId,
                FacilityId = facility,
                HistoryId = history?.HistoryId,
                Exists = history is not null,
                CreatedAt = history?.CreatedAt,
                LastVisitAt = history?.LastVisitAt,
                Visits = visits.Select(visit => ToVisitDto(visit, false)).ToList(),
                History = historyItems
            };
        }, cancellationToken);

    public Task<VitalsDto> RecordVitals(Guid visitId, RecordVitalsRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default)
    {
        var effectiveActor = actor.WithConsent(request.ConsentGranted);
        return WriteAsync(async (db, ct) =>
        {
            EnsureRole(effectiveActor, "Nurse", "Doctor");
            var visit = await LockEncounterAsync(db, visitId, ct) ?? throw new ClinicalRecordException(404, "Visit not found.");
            EnsureNotSealed(visit, "record vitals for");
            var facilityId = visit.FacilityId;
            if (!string.IsNullOrWhiteSpace(request.FacilityId)
                && !request.FacilityId.Trim().Equals(facilityId, StringComparison.OrdinalIgnoreCase))
                throw new ClinicalRecordException(403, "Facility does not match this visit.");
            EnsureFacilityScope(effectiveActor, facilityId);
            await EnsureConsentAsync(visit.PatientId, facilityId, effectiveActor, ct);

            var (systolic, diastolic) = ResolveBloodPressure(request);
            ValidateRange(request.WeightKg, 0.1m, 500m, "Weight");
            ValidateRange(request.HeightCm, 10m, 300m, "Height");
            ValidateRange(request.TemperatureC, 25m, 45m, "Temperature");
            ValidateRange(request.PulseBpm, 20, 250, "Pulse");
            ValidateRange(request.OxygenSaturationPct, 50m, 100m, "Oxygen saturation");
            if (systolic.HasValue || diastolic.HasValue)
            {
                if (!systolic.HasValue || !diastolic.HasValue)
                    throw new ClinicalRecordException(400, "Both systolic and diastolic blood pressure are required.");
                if (systolic is < 50 or > 300 || diastolic is < 30 or > 200)
                    throw new ClinicalRecordException(400, "Blood pressure is out of range.");
                if (systolic <= diastolic)
                    throw new ClinicalRecordException(400, "Systolic blood pressure must exceed diastolic.");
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
                OxygenSaturationPct = request.OxygenSaturationPct,
                RecordedAt = Now()
            };
            vitals = vitals with
            {
                Hash = Hash(string.Join("|", vitals.VitalsId, vitals.VisitId, vitals.FacilityId, vitals.RecordedBy,
                    vitals.WeightKg, vitals.HeightCm, vitals.SystolicMmHg, vitals.DiastolicMmHg,
                    vitals.TemperatureC, vitals.PulseBpm, vitals.OxygenSaturationPct,
                    ClinicalAuditChain.FormatTimestamp(vitals.RecordedAt)))
            };
            db.Vitals.Add(vitals);
            await AppendAuditAsync(db, vitals.RecordedBy, "VitalsRecorded", vitals.VitalsId.ToString(), ip, "Success", vitals.RecordedAt, ct);
            await db.SaveChangesAsync(ct);
            return ToDto(vitals);
        }, cancellationToken);
    }

    public Task<VisitDto> RouteVisit(Guid visitId, RouteVisitRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default)
    {
        ValidateText(request.DoctorId, "Doctor ID");
        var effectiveActor = actor.WithConsent(request.ConsentGranted);
        return WriteAsync(async (db, ct) =>
        {
            EnsureRole(effectiveActor, "Nurse");
            var visit = await LockEncounterAsync(db, visitId, ct) ?? throw new ClinicalRecordException(404, "Visit not found.");
            EnsureNotSealed(visit, "route");
            EnsureFacilityScope(effectiveActor, visit.FacilityId);
            await EnsureConsentAsync(visit.PatientId, visit.FacilityId, effectiveActor, ct);

            var now = Now();
            visit.DoctorId = request.DoctorId.Trim();
            visit.Status = EncounterStatus.InQueue;
            visit.RoutedAt = now;
            visit.RoutedBy = ActorId(effectiveActor, request.RoutedBy);
            Notify(db, NotificationType.DoctorQueue, visit.DoctorId, visit.PatientId, visitId,
                request.Message?.Trim() ?? $"Patient routed to your queue for visit {visitId}.", now);
            await AppendAuditAsync(db, visit.RoutedBy, "VisitRouted", visitId.ToString(), ip, "Success", now, ct);
            await AppendAuditAsync(db, visit.DoctorId, "DoctorNotified", visitId.ToString(), ip, "Success", now, ct);
            await db.SaveChangesAsync(ct);
            return ToVisitDto(visit, false);
        }, cancellationToken);
    }

    public Task<IReadOnlyList<DoctorQueueItemDto>> GetDoctorQueue(string doctorId, ActorContext actor, string ip, CancellationToken cancellationToken = default)
    {
        ValidateText(doctorId, "Doctor ID");
        return WriteAsync(async (db, ct) =>
        {
            EnsureRole(actor, "Doctor");
            if (!string.IsNullOrWhiteSpace(actor.ActorId) && actor.IsRole("Doctor")
                && !actor.ActorId.Equals(doctorId.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new ClinicalRecordException(403, "A doctor may only view their own queue.");

            var doctorKey = doctorId.Trim().ToLowerInvariant();
            var visits = await db.Encounters
                .AsNoTracking()
                .Where(visit => visit.DoctorId.ToLower() == doctorKey
                    && visit.Status != EncounterStatus.Closed
                    && (visit.RoutedAt != null
                        || visit.Status == EncounterStatus.InQueue
                        || visit.Status == EncounterStatus.AwaitingDoctor))
                .ToListAsync(ct);
            visits = visits.OrderBy(visit => visit.RoutedAt ?? visit.CreatedAt).ToList();

            var visitIds = visits.Select(visit => visit.EncounterId).ToList();
            var vitals = visitIds.Count == 0
                ? []
                : await db.Vitals
                    .AsNoTracking()
                    .Where(item => visitIds.Contains(item.VisitId))
                    .OrderByDescending(item => item.RecordedAt)
                    .ToListAsync(ct);

            var items = new List<DoctorQueueItemDto>();
            foreach (var visit in visits)
            {
                var consent = await EffectiveConsentAsync(visit.PatientId, visit.FacilityId, actor, ct);
                if (consent == ConsentState.Denied || (FailClosed && consent == ConsentState.Unknown))
                    continue;

                var latest = vitals.FirstOrDefault(item => item.VisitId == visit.EncounterId);
                items.Add(new DoctorQueueItemDto
                {
                    VisitId = visit.EncounterId,
                    PatientId = visit.PatientId,
                    FacilityId = visit.FacilityId,
                    DoctorId = visit.DoctorId,
                    Reason = visit.Reason,
                    Status = visit.Status,
                    RoutedAt = visit.RoutedAt,
                    CreatedAt = visit.CreatedAt,
                    LatestVitals = latest is null ? null : ToDto(latest)
                });
            }

            await AppendAuditAsync(db, doctorId.Trim(), "DoctorQueueRead", doctorId.Trim(), ip, "Success", Now(), ct);
            await db.SaveChangesAsync(ct);
            return (IReadOnlyList<DoctorQueueItemDto>)items;
        }, cancellationToken);
    }

    public Task<VisitDetailDto> GetVisit(Guid visitId, ActorContext actor, string ip, CancellationToken cancellationToken = default)
        => WriteWithLabAsync(async (db, labDb, ct) =>
        {
            EnsureRole(actor, "Nurse", "Doctor", "LabTechnician");
            var visit = await RequireEncounterAsync(db, visitId, ct);
            EnsureFacilityScope(actor, visit.FacilityId);
            await EnsureConsentAsync(visit.PatientId, visit.FacilityId, actor, ct);

            var vitals = await db.Vitals.AsNoTracking().Where(item => item.VisitId == visitId).OrderBy(item => item.RecordedAt).ToListAsync(ct);
            var entries = await db.ClinicalEntries.AsNoTracking().Where(item => item.EncounterId == visitId).OrderBy(item => item.CreatedAt).ThenBy(item => item.Sequence).ToListAsync(ct);
            var attachments = await db.Attachments.AsNoTracking().Where(item => item.VisitId == visitId).OrderBy(item => item.UploadedAt).ToListAsync(ct);
            var labOrders = await labDb.LabOrders.AsNoTracking().Where(item => item.EncounterId == visitId).OrderBy(item => item.OrderedAt).ToListAsync(ct);
            var labResults = await labDb.LabResults.AsNoTracking().Where(item => item.EncounterId == visitId).OrderBy(item => item.RecordedAt).ToListAsync(ct);
            await AppendAuditAsync(db, ActorId(actor, "system"), "VisitRead", visitId.ToString(), ip, "Success", Now(), ct);
            await db.SaveChangesAsync(ct);

            return new VisitDetailDto
            {
                Visit = ToVisitDto(visit, false),
                Vitals = vitals.Select(ToDto).ToList(),
                Entries = entries.Select(ToDto).ToList(),
                LabOrders = labOrders.Select(ToDto).ToList(),
                LabResults = labResults.Select(item => ToLabResultDto(item, labResults)).ToList(),
                Attachments = attachments.Select(ToDto).ToList()
            };
        }, cancellationToken);

    // ---------------------------------------------------------------- clinical records

    public Task<ClinicalEntryDto> CreateEntry(Guid visitId, CreateClinicalEntryRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default)
    {
        ValidateRequired(visitId != Guid.Empty, "Visit ID is required.");
        ValidateText(request.Type, "Entry type");
        var effectiveActor = actor.WithConsent(request.ConsentGranted);
        var diagnosisCode = NormalizeDiagnosisCode(request.DiagnosisCode);
        var allergies = CleanList(request.Allergies).ToArray();
        var procedures = CleanList(request.Procedures).ToArray();
        if (string.IsNullOrWhiteSpace(request.Content) && string.IsNullOrWhiteSpace(diagnosisCode)
            && allergies.Length == 0 && procedures.Length == 0)
            throw new ClinicalRecordException(400, "Content, a coded diagnosis, allergies or procedures are required.");

        return WriteAsync(async (db, ct) =>
        {
            EnsureRole(effectiveActor, "Doctor");
            var visit = await LockEncounterAsync(db, visitId, ct) ?? throw new ClinicalRecordException(404, "Visit not found.");
            EnsureNotSealed(visit, "add a clinical entry to");
            var facilityId = FirstNonEmpty(request.FacilityId, effectiveActor.FacilityId, visit.FacilityId)!;
            if (!facilityId.Equals(visit.FacilityId, StringComparison.OrdinalIgnoreCase))
                throw new ClinicalRecordException(403, "Facility does not match this visit.");
            EnsureFacilityScope(effectiveActor, visit.FacilityId);
            await EnsureConsentAsync(visit.PatientId, visit.FacilityId, effectiveActor, ct);
            var authorId = ActorId(effectiveActor, request.AuthorId);
            ValidateText(authorId, "Author ID");

            await AcquireAdvisoryLockAsync(db, "entry-chain", ct);
            var previous = await db.ClinicalEntries
                .AsNoTracking()
                .OrderByDescending(item => item.Sequence)
                .Select(item => new { item.Sequence, item.Hash })
                .FirstOrDefaultAsync(ct);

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
                CreatedAt = Now(),
                PrevHash = previous?.Hash ?? string.Empty,
                Sequence = (previous?.Sequence ?? 0) + 1
            };
            entry = entry with { Hash = ClinicalAuditChain.EntryHash(entry) };
            db.ClinicalEntries.Add(entry);
            await AppendAuditAsync(db, entry.AuthorId, "ClinicalEntryCreated", entry.EntryId.ToString(), ip, "Success", entry.CreatedAt, ct);
            await db.SaveChangesAsync(ct);
            return ToDto(entry);
        }, cancellationToken);
    }

    public Task<AddendumDto> CreateAddendum(Guid entryId, CreateAddendumRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default)
    {
        ValidateText(request.Content, "Content");
        var effectiveActor = actor.WithConsent(request.ConsentGranted);
        return WriteAsync(async (db, ct) =>
        {
            EnsureRole(effectiveActor, "Doctor");
            var original = await RequireEntryAsync(db, entryId, ct);
            var visit = await RequireEncounterAsync(db, original.EncounterId, ct);
            var facilityId = FirstNonEmpty(request.FacilityId, effectiveActor.FacilityId, visit.FacilityId)!;
            if (!facilityId.Equals(visit.FacilityId, StringComparison.OrdinalIgnoreCase))
                throw new ClinicalRecordException(403, "Facility does not match this visit.");
            EnsureFacilityScope(effectiveActor, visit.FacilityId);
            await EnsureConsentAsync(visit.PatientId, visit.FacilityId, effectiveActor, ct);
            var authorId = ActorId(effectiveActor, request.AuthorId);
            ValidateText(authorId, "Author ID");

            var addendum = new Addendum
            {
                TargetEntryId = entryId,
                Content = request.Content.Trim(),
                Reason = request.Reason?.Trim() ?? "",
                AuthorId = authorId,
                FacilityId = facilityId,
                CreatedAt = Now()
            };
            db.Addenda.Add(addendum);
            await AppendAuditAsync(db, addendum.AuthorId, "AddendumCreated", addendum.AddendumId.ToString(), ip, "Success", addendum.CreatedAt, ct);
            await db.SaveChangesAsync(ct);
            return ToDto(addendum);
        }, cancellationToken);
    }

    public Task<VisitDto> SealVisit(Guid visitId, SealVisitRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default)
    {
        var effectiveActor = actor.WithConsent(request.ConsentGranted);
        return WriteAsync(async (db, ct) =>
        {
            EnsureRole(effectiveActor, "Doctor");
            var visit = await LockEncounterAsync(db, visitId, ct) ?? throw new ClinicalRecordException(404, "Visit not found.");
            EnsureFacilityScope(effectiveActor, visit.FacilityId);
            await EnsureConsentAsync(visit.PatientId, visit.FacilityId, effectiveActor, ct);
            if (visit.Status == EncounterStatus.Closed)
                throw new ClinicalRecordException(409, "Visit is already sealed.");
            var sealedBy = ActorId(effectiveActor, request.SealedBy, request.AuthorId);
            ValidateText(sealedBy, "Sealing doctor");
            if (!string.IsNullOrWhiteSpace(visit.DoctorId)
                && !visit.DoctorId.Equals(sealedBy, StringComparison.OrdinalIgnoreCase)
                && effectiveActor.IsRole("Doctor")
                && !string.IsNullOrWhiteSpace(effectiveActor.ActorId))
                throw new ClinicalRecordException(403, "Only the visit's doctor may seal it.");

            var now = Now();
            visit.Status = EncounterStatus.Closed;
            visit.SealedAt = now;
            visit.SealedBy = sealedBy;
            await AppendAuditAsync(db, sealedBy, "VisitSealed", visitId.ToString(), ip, "Success", now, ct);
            await db.SaveChangesAsync(ct);
            return ToVisitDto(visit, false);
        }, cancellationToken);
    }

    public Task<PagedResult<PatientHistoryItemDto>> GetPatientHistory(
        Guid patientId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        string? facility,
        string? type,
        string? author,
        int page,
        int pageSize,
        ActorContext actor,
        string ip,
        CancellationToken cancellationToken = default)
    {
        ValidateDates(from, to);
        (page, pageSize) = NormalizePage(page, pageSize);
        return WriteWithLabAsync(async (db, labDb, ct) =>
        {
            EnsureRole(actor, "Nurse", "Doctor", "LabTechnician", "Admin");
            await RequirePatientAsync(patientId, ct);
            var isAdmin = actor.IsRole("Admin");
            if (!isAdmin)
            {
                if (actor.Consent == ConsentState.Denied)
                    throw new ClinicalRecordException(403, "Patient consent has been refused for this access.");
                if (!string.IsNullOrWhiteSpace(facility))
                {
                    await EnsureConsentAsync(patientId, facility.Trim(), actor, ct);
                }
                else if (FailClosed && actor.Consent != ConsentState.Granted
                    && !await HasActiveConsentAnyAsync(patientId, ct))
                {
                    throw new ClinicalRecordException(403, "Valid patient consent is required to read history across facilities.");
                }
            }

            HashSet<string>? allowedFacilities = null;
            if (!isAdmin && actor.Consent != ConsentState.Granted
                && await consentChecker.HasAnyConsentRecordAsync(patientId, ct))
            {
                var activeFacilityIds = await consentChecker.ListActiveFacilityIdsAsync(patientId, ct);
                allowedFacilities = activeFacilityIds.Select(id => id.ToString()).ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (!string.IsNullOrWhiteSpace(facility) && !allowedFacilities.Contains(facility.Trim()))
                    throw new ClinicalRecordException(403, "Consent for this facility is required (FR-420).");
            }

            var visits = await db.Encounters.AsNoTracking().Where(visit => visit.PatientId == patientId).ToListAsync(ct);
            var visitIds = visits.Select(visit => visit.EncounterId).ToHashSet();
            var items = await BuildHistoryItemsAsync(db, labDb, visitIds, visits, facility, type, author, from, to, ct);
            items = items
                .Where(item => allowedFacilities is null || allowedFacilities.Contains(item.FacilityId))
                .OrderByDescending(item => item.CreatedAt)
                .ThenBy(item => item.RecordId)
                .ToList();
            await AppendAuditAsync(db, ActorId(actor, "system"),
                isAdmin ? "AdminHistoryRead" : "PatientHistoryRead",
                patientId.ToString(), ip, "Success", Now(), ct);
            await db.SaveChangesAsync(ct);
            return new PagedResult<PatientHistoryItemDto>
            {
                Items = items.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = items.Count
            };
        }, cancellationToken);
    }

    // ---------------------------------------------------------------- attachments

    public Task<AttachmentDto> AddAttachment(Guid visitId, string fileName, string? contentType, byte[] content, string? uploadedBy, ActorContext actor, string ip, CancellationToken cancellationToken = default)
    {
        ValidateText(fileName, "File name");
        if (content is null || content.Length == 0)
            throw new ClinicalRecordException(400, "Attachment content is required.");
        if (content.Length > MaxAttachmentBytes)
            throw new ClinicalRecordException(400, "Attachment exceeds the 10 MB limit.");

        return WriteAsync(async (db, ct) =>
        {
            EnsureRole(actor, "Doctor", "LabTechnician");
            var visit = await LockEncounterAsync(db, visitId, ct) ?? throw new ClinicalRecordException(404, "Visit not found.");
            EnsureNotSealed(visit, "attach a file to");
            EnsureFacilityScope(actor, visit.FacilityId);
            await EnsureConsentAsync(visit.PatientId, visit.FacilityId, actor, ct);

            var attachment = new VisitAttachment
            {
                VisitId = visitId,
                FileName = Path.GetFileName(fileName.Trim()),
                ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim(),
                SizeBytes = content.Length,
                Sha256 = HashBytes(content),
                UploadedBy = ActorId(actor, uploadedBy, "system"),
                FacilityId = visit.FacilityId,
                UploadedAt = Now(),
                Content = content
            };
            db.Attachments.Add(attachment);
            await AppendAuditAsync(db, attachment.UploadedBy, "AttachmentCreated", attachment.AttachmentId.ToString(), ip, "Success", attachment.UploadedAt, ct);
            await db.SaveChangesAsync(ct);
            return ToDto(attachment);
        }, cancellationToken);
    }

    public Task<VisitAttachment> GetAttachmentContent(Guid attachmentId, ActorContext actor, string ip, CancellationToken cancellationToken = default)
        => WriteAsync(async (db, ct) =>
        {
            EnsureRole(actor, "Doctor", "LabTechnician");
            var attachment = await db.Attachments
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.AttachmentId == attachmentId, ct)
                ?? throw new ClinicalRecordException(404, "Attachment not found.");
            var visit = await RequireEncounterAsync(db, attachment.VisitId, ct);
            EnsureFacilityScope(actor, visit.FacilityId);
            await EnsureConsentAsync(visit.PatientId, visit.FacilityId, actor, ct);
            await AppendAuditAsync(db, ActorId(actor, "system"), "AttachmentRead", attachmentId.ToString(), ip, "Success", Now(), ct);
            await db.SaveChangesAsync(ct);
            return attachment;
        }, cancellationToken);

    // ---------------------------------------------------------------- laboratory (PostgreSQL `laboratory` schema)

    public Task<LabOrderDto> CreateLabOrder(Guid visitId, CreateLabOrderRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default)
    {
        ValidateText(request.Test, "Test");
        var effectiveActor = actor.WithConsent(request.ConsentGranted);
        return WriteWithLabAsync(async (db, labDb, ct) =>
        {
            EnsureRole(effectiveActor, "Doctor");
            var visit = await LockEncounterAsync(db, visitId, ct) ?? throw new ClinicalRecordException(404, "Visit not found.");
            EnsureNotSealed(visit, "order laboratory tests for");
            var doctorId = FirstNonEmpty(request.DoctorId, effectiveActor.ActorId)
                ?? throw new ClinicalRecordException(400, "Doctor ID is required.");
            if (!string.IsNullOrWhiteSpace(visit.DoctorId)
                && !visit.DoctorId.Equals(doctorId, StringComparison.OrdinalIgnoreCase))
                throw new ClinicalRecordException(403, "Doctor is not assigned to this visit.");
            EnsureFacilityScope(effectiveActor, visit.FacilityId);
            await EnsureConsentAsync(visit.PatientId, visit.FacilityId, effectiveActor, ct);

            var order = new LabOrder
            {
                EncounterId = visitId,
                DoctorId = doctorId,
                FacilityId = visit.FacilityId,
                Test = request.Test.Trim(),
                TestCode = request.TestCode?.Trim() ?? "",
                Priority = string.IsNullOrWhiteSpace(request.Priority) ? "Routine" : request.Priority.Trim(),
                OrderedAt = Now()
            };
            labDb.LabOrders.Add(order);
            await AppendAuditAsync(db, order.DoctorId, "LabOrderCreated", order.OrderId.ToString(), ip, "Success", order.OrderedAt, ct);
            await labDb.SaveChangesAsync(ct);
            await db.SaveChangesAsync(ct);
            return ToDto(order);
        }, cancellationToken);
    }

    public Task<IReadOnlyList<LabOrderDto>> GetLabOrders(LabOrderStatus? status, ActorContext actor, string ip, CancellationToken cancellationToken = default)
        => WriteWithLabAsync(async (db, labDb, ct) =>
        {
            EnsureRole(actor, "LabTechnician");
            var orders = await labDb.LabOrders
                .AsNoTracking()
                .Where(order => status == null || order.Status == status)
                .OrderBy(order => order.OrderedAt)
                .ToListAsync(ct);
            var visits = await db.Encounters.AsNoTracking().ToListAsync(ct);
            var visitMap = visits.ToDictionary(visit => visit.EncounterId);
            var result = new List<LabOrderDto>();
            foreach (var order in orders)
            {
                if (!visitMap.TryGetValue(order.EncounterId, out var visit)) continue;
                var consent = await EffectiveConsentAsync(visit.PatientId, visit.FacilityId, actor, ct);
                if (consent != ConsentState.Denied)
                    result.Add(ToDto(order));
            }
            await AppendAuditAsync(db, ActorId(actor, "system"), "LabWorklistRead", "lab-orders", ip, "Success", Now(), ct);
            await db.SaveChangesAsync(ct);
            return (IReadOnlyList<LabOrderDto>)result;
        }, cancellationToken);

    public Task<IReadOnlyList<LabResultDto>> GetVisitLabResults(Guid visitId, ActorContext actor, string ip, CancellationToken cancellationToken = default)
        => WriteWithLabAsync(async (db, labDb, ct) =>
        {
            EnsureRole(actor, "Doctor", "LabTechnician");
            var visit = await RequireEncounterAsync(db, visitId, ct);
            EnsureFacilityScope(actor, visit.FacilityId);
            await EnsureConsentAsync(visit.PatientId, visit.FacilityId, actor, ct);
            var results = await labDb.LabResults
                .AsNoTracking()
                .Where(result => result.EncounterId == visitId)
                .OrderBy(result => result.RecordedAt)
                .ToListAsync(ct);
            await AppendAuditAsync(db, ActorId(actor, "system"), "LabResultsRead", visitId.ToString(), ip, "Success", Now(), ct);
            await db.SaveChangesAsync(ct);
            return (IReadOnlyList<LabResultDto>)results
                .Select(result => ToLabResultDto(result, results))
                .ToList();
        }, cancellationToken);

    public Task<LabResultDto> SubmitLabResult(Guid orderId, SubmitLabResultRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default)
    {
        ValidateText(request.Value, "Value");
        var effectiveActor = actor.WithConsent(request.ConsentGranted);
        return WriteWithLabAsync(async (db, labDb, ct) =>
        {
            EnsureRole(effectiveActor, "LabTechnician");
            var orderRef = await labDb.LabOrders
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.OrderId == orderId, ct)
                ?? throw new ClinicalRecordException(404, "Lab order not found.");
            var visit = await LockEncounterAsync(db, orderRef.EncounterId, ct)
                ?? throw new ClinicalRecordException(404, "Visit not found.");
            var order = await LockLabOrderAsync(labDb, orderId, ct)
                ?? throw new ClinicalRecordException(404, "Lab order not found.");
            EnsureNotSealed(visit, "attach a laboratory result to");
            EnsureFacilityScope(effectiveActor, visit.FacilityId);
            await EnsureConsentAsync(visit.PatientId, visit.FacilityId, effectiveActor, ct);
            if (order.Status == LabOrderStatus.Cancelled)
                throw new ClinicalRecordException(409, "Cancelled lab orders cannot receive results.");
            if (await labDb.LabResults.AnyAsync(result => result.OrderId == orderId && result.CorrectionOfResultId == null, ct))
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
                ReportUri = request.ReportUri?.Trim(),
                RecordedAt = Now()
            };
            result = result with { Hash = Hash(JsonSerializer.Serialize(result)) };
            labDb.LabResults.Add(result);
            order.Status = LabOrderStatus.Completed;

            var orders = await labDb.LabOrders
                .AsNoTracking()
                .Where(item => item.EncounterId == order.EncounterId)
                .ToListAsync(ct);
            var allDone = orders.All(item => item.OrderId == order.OrderId
                ? true
                : item.Status is LabOrderStatus.Completed or LabOrderStatus.Cancelled);
            if (allDone && visit.Status is EncounterStatus.Open or EncounterStatus.InQueue)
                visit.Status = EncounterStatus.AwaitingDoctor;

            Notify(db, NotificationType.LabResultReady, visit.DoctorId, visit.PatientId, visit.EncounterId,
                $"Laboratory result ready for visit {visit.EncounterId}.", result.RecordedAt);
            await AppendAuditAsync(db, result.TechnicianId, "LabResultCreated", result.LabId.ToString(), ip, "Success", result.RecordedAt, ct);
            await labDb.SaveChangesAsync(ct);
            await db.SaveChangesAsync(ct);
            var encounterResults = await labDb.LabResults
                .AsNoTracking()
                .Where(item => item.EncounterId == result.EncounterId)
                .ToListAsync(ct);
            return ToLabResultDto(result, encounterResults);
        }, cancellationToken);
    }

    public Task<LabResultDto> CreateLabResultCorrection(Guid resultId, CreateLabResultCorrectionRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default)
    {
        ValidateText(request.Value, "Value");
        ValidateText(request.Unit, "Unit");
        ValidateText(request.RefRange, "Reference range");
        var effectiveActor = actor.WithConsent(request.ConsentGranted);
        return WriteWithLabAsync(async (db, labDb, ct) =>
        {
            EnsureRole(effectiveActor, "LabTechnician");
            var originalRef = await labDb.LabResults
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.LabId == resultId, ct)
                ?? throw new ClinicalRecordException(404, "Lab result not found.");
            var visit = await LockEncounterAsync(db, originalRef.EncounterId, ct)
                ?? throw new ClinicalRecordException(404, "Visit not found.");
            var original = await LockLabResultAsync(labDb, resultId, ct)
                ?? throw new ClinicalRecordException(404, "Lab result not found.");
            if (await labDb.LabResults.AnyAsync(item => item.CorrectionOfResultId == resultId, ct))
                throw new ClinicalRecordException(409, "This result has already been corrected. Correct the latest result instead.");
            EnsureFacilityScope(effectiveActor, visit.FacilityId);
            await EnsureConsentAsync(visit.PatientId, visit.FacilityId, effectiveActor, ct);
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
                CorrectionReason = request.Reason?.Trim() ?? "",
                RecordedAt = Now()
            };
            correction = correction with { Hash = Hash(JsonSerializer.Serialize(correction)) };
            labDb.LabResults.Add(correction);
            await AppendAuditAsync(db, correction.TechnicianId, "LabResultCorrected", correction.LabId.ToString(), ip, "Success", correction.RecordedAt, ct);
            await labDb.SaveChangesAsync(ct);
            await db.SaveChangesAsync(ct);
            var encounterResults = await labDb.LabResults
                .AsNoTracking()
                .Where(item => item.EncounterId == correction.EncounterId)
                .ToListAsync(ct);
            return ToLabResultDto(correction, encounterResults);
        }, cancellationToken);
    }

    // ---------------------------------------------------------------- FHIR read models

    public Task<PatientDto> FhirGetPatient(Guid patientId, ActorContext actor, string ip, CancellationToken cancellationToken = default)
        => WriteAsync(async (db, ct) =>
        {
            var patient = await FhirPatientCheckedAsync(db, patientId, actor, ip, "PatientRead", ct);
            await db.SaveChangesAsync(ct);
            return ToDto(patient);
        }, cancellationToken);

    public Task<IReadOnlyList<VisitDto>> FhirGetEncounters(Guid patientId, ActorContext actor, string ip, CancellationToken cancellationToken = default)
        => WriteAsync(async (db, ct) =>
        {
            await FhirPatientCheckedAsync(db, patientId, actor, ip, "EncounterRead", ct);
            var visits = await db.Encounters
                .AsNoTracking()
                .Where(visit => visit.PatientId == patientId)
                .OrderByDescending(visit => visit.CreatedAt)
                .ToListAsync(ct);
            await db.SaveChangesAsync(ct);
            return (IReadOnlyList<VisitDto>)visits.Select(visit => ToVisitDto(visit, false)).ToList();
        }, cancellationToken);

    public Task<IReadOnlyList<FhirObservationDto>> FhirGetObservations(Guid patientId, ActorContext actor, string ip, CancellationToken cancellationToken = default)
        => WriteWithLabAsync(async (db, labDb, ct) =>
        {
            await FhirPatientCheckedAsync(db, patientId, actor, ip, "ObservationRead", ct);
            var visitIds = await db.Encounters
                .AsNoTracking()
                .Where(visit => visit.PatientId == patientId)
                .Select(visit => visit.EncounterId)
                .ToListAsync(ct);
            var vitals = visitIds.Count == 0
                ? []
                : await db.Vitals.AsNoTracking().Where(item => visitIds.Contains(item.VisitId)).ToListAsync(ct);
            var labResults = visitIds.Count == 0
                ? []
                : await labDb.LabResults.AsNoTracking().Where(item => visitIds.Contains(item.EncounterId)).ToListAsync(ct);
            var observations = new List<FhirObservationDto>();
            foreach (var item in vitals)
            {
                void Add(string code, string display, decimal? value, string unit)
                {
                    if (value.HasValue)
                    {
                        observations.Add(new FhirObservationDto
                        {
                            Kind = "Vital",
                            Code = code,
                            Display = display,
                            Value = value,
                            Unit = unit,
                            VisitId = item.VisitId,
                            EffectiveAt = item.RecordedAt
                        });
                    }
                }
                Add("29463-7", "Body weight", item.WeightKg, "kg");
                Add("8302-2", "Body height", item.HeightCm, "cm");
                Add("8480-6", "Systolic blood pressure", item.SystolicMmHg, "mmHg");
                Add("8462-4", "Diastolic blood pressure", item.DiastolicMmHg, "mmHg");
                Add("8310-5", "Body temperature", item.TemperatureC, "Cel");
                Add("8867-4", "Heart rate", item.PulseBpm, "/min");
                Add("59408-5", "Oxygen saturation", item.OxygenSaturationPct, "%");
            }
            observations.AddRange(labResults
                .Select(result => new FhirObservationDto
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
            await db.SaveChangesAsync(ct);
            return (IReadOnlyList<FhirObservationDto>)observations.OrderByDescending(item => item.EffectiveAt).ToList();
        }, cancellationToken);

    public Task<IReadOnlyList<FhirMedicationRequestDto>> FhirGetMedicationRequests(Guid patientId, ActorContext actor, string ip, CancellationToken cancellationToken = default)
        => WriteAsync(async (db, ct) =>
        {
            await FhirPatientCheckedAsync(db, patientId, actor, ip, "MedicationRequestRead", ct);
            var requests = await medicationReadService.GetRequestsAsync(patientId, ct);
            await db.SaveChangesAsync(ct);
            return (IReadOnlyList<FhirMedicationRequestDto>)requests.Select(item => new FhirMedicationRequestDto
            {
                PrescriptionId = item.PrescriptionId,
                ItemId = item.ItemId,
                PatientId = item.PatientId,
                VisitId = item.VisitId,
                DoctorId = item.DoctorId,
                DrugName = item.DrugName,
                Strength = item.Strength,
                Dose = item.Dose,
                Frequency = item.Frequency,
                DurationDays = item.DurationDays,
                Quantity = item.Quantity,
                Instructions = item.Instructions,
                Status = item.Status,
                IssuedAt = item.IssuedAtUtc
            }).ToList();
        }, cancellationToken);

    public Task<IReadOnlyList<FhirMedicationDispenseDto>> FhirGetMedicationDispenses(Guid patientId, ActorContext actor, string ip, CancellationToken cancellationToken = default)
        => WriteAsync(async (db, ct) =>
        {
            await FhirPatientCheckedAsync(db, patientId, actor, ip, "MedicationDispenseRead", ct);
            var dispenses = await medicationReadService.GetDispensesAsync(patientId, ct);
            await db.SaveChangesAsync(ct);
            return (IReadOnlyList<FhirMedicationDispenseDto>)dispenses.Select(item => new FhirMedicationDispenseDto
            {
                DispensationItemId = item.DispensationItemId,
                PrescriptionId = item.PrescriptionId,
                PrescriptionItemId = item.PrescriptionItemId,
                PatientId = item.PatientId,
                VisitId = item.VisitId,
                DrugName = item.DrugName,
                Strength = item.Strength,
                Quantity = item.Quantity,
                BatchNumber = item.BatchNumber,
                IsSubstitution = item.IsSubstitution,
                PharmacistId = item.PharmacistId,
                DispensedAt = item.DispensedAtUtc,
                PrescriptionStatus = item.PrescriptionStatus
            }).ToList();
        }, cancellationToken);

    // ---------------------------------------------------------------- helpers

    private async Task<Patient> FhirPatientCheckedAsync(
        ClinicalDbContext db,
        Guid patientId,
        ActorContext actor,
        string ip,
        string action,
        CancellationToken cancellationToken)
    {
        EnsureRole(actor, "SystemIntegration", "Admin");
        var patient = await RequirePatientAsync(patientId, cancellationToken);
        if (actor.Consent == ConsentState.Denied)
            throw new ClinicalRecordException(403, "Patient consent has been refused for this access.");
        if (await consentChecker.HasAnyConsentRecordAsync(patientId, cancellationToken)
            && actor.Consent != ConsentState.Granted
            && !await HasActiveConsentAnyAsync(patientId, cancellationToken))
            throw new ClinicalRecordException(403, "Valid patient consent is required for FHIR access.");
        await AppendAuditAsync(db, ActorId(actor, "system-integration"), action, patientId.ToString(), ip, "Success", Now(), cancellationToken);
        return patient;
    }

    private async Task<Patient> ResolveIntakePatientAsync(OpenVisitRequest request, CancellationToken cancellationToken)
    {
        if (request.PatientId is { } patientId)
        {
            if (patientId == Guid.Empty) throw new ClinicalRecordException(400, "Patient ID is required.");
            return await RequirePatientAsync(patientId, cancellationToken);
        }
        if (!string.IsNullOrWhiteSpace(request.FaydaId))
        {
            return await patientStore.FindByFaydaIdAsync(request.FaydaId, cancellationToken)
                ?? throw new ClinicalRecordException(404, "Patient not found.");
        }
        throw new ClinicalRecordException(400, "Patient ID or Fayda ID is required.");
    }

    private async Task<bool> HasActiveConsentAnyAsync(Guid patientId, CancellationToken cancellationToken)
    {
        var facilities = await consentChecker.ListActiveFacilityIdsAsync(patientId, cancellationToken);
        return facilities.Count > 0;
    }

    private async Task<ConsentState> EffectiveConsentAsync(
        Guid patientId,
        string facilityId,
        ActorContext actor,
        CancellationToken cancellationToken)
    {
        if (Guid.TryParse(facilityId?.Trim(), out var facilityGuid)
            && await consentChecker.HasAnyConsentRecordForFacilityAsync(patientId, facilityGuid, cancellationToken))
        {
            return await consentChecker.HasActiveConsentForFacilityAsync(patientId, facilityGuid, cancellationToken)
                ? ConsentState.Granted
                : ConsentState.Denied;
        }
        return actor.Consent;
    }

    private async Task EnsureConsentAsync(
        Guid patientId,
        string facilityId,
        ActorContext actor,
        CancellationToken cancellationToken)
    {
        var consent = await EffectiveConsentAsync(patientId, facilityId, actor, cancellationToken);
        if (consent == ConsentState.Denied || (consent == ConsentState.Unknown && FailClosed))
            throw new ClinicalRecordException(403, "Valid patient consent for this facility is required.");
    }

    private static void EnsureRole(ActorContext actor, params string[] allowedRoles)
    {
        if (actor.NormalizedRoles.Count == 0)
            throw new ClinicalRecordException(403, "A staff role is required for this operation.");
        if (!actor.IsRole(allowedRoles))
            throw new ClinicalRecordException(403, $"Role '{actor.NormalizedRole}' may not perform this operation.");
    }

    private async Task EnsureLegacyReadAccessAsync(
        Encounter encounter,
        ActorContext actor,
        CancellationToken cancellationToken)
    {
        if (actor.IsRole("Admin")) return;
        EnsureFacilityScope(actor, encounter.FacilityId);
        await EnsureConsentAsync(encounter.PatientId, encounter.FacilityId, actor, cancellationToken);
    }

    private static void EnsureFacilityScope(ActorContext actor, string facilityId)
    {
        if (actor.IsRole("Admin")) return;
        if (string.IsNullOrWhiteSpace(actor.FacilityId) || string.IsNullOrWhiteSpace(facilityId))
            throw new ClinicalRecordException(403, "A facility claim is required for this operation.");
        if (!actor.FacilityId.Trim().Equals(facilityId.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new ClinicalRecordException(403, "Staff may only access records for their own facility.");
    }

    private static void EnsureNotSealed(Encounter visit, string action)
    {
        if (visit.Status == EncounterStatus.Closed)
            throw new ClinicalRecordException(409, $"Visit is sealed; cannot {action} a sealed visit. Corrections must be new addenda.");
    }

    private async Task<List<PatientHistoryItemDto>> BuildHistoryItemsAsync(
        ClinicalDbContext db,
        LaboratoryDbContext labDb,
        HashSet<Guid> visitIds,
        IReadOnlyCollection<Encounter> visits,
        string? facility,
        string? type,
        string? author,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken)
    {
        if (visitIds.Count == 0) return [];
        var entries = await db.ClinicalEntries
            .AsNoTracking()
            .Where(entry => visitIds.Contains(entry.EncounterId))
            .ToListAsync(cancellationToken);
        var entryIds = entries.Select(entry => entry.EntryId).ToHashSet();
        var addenda = entryIds.Count == 0
            ? []
            : await db.Addenda
                .AsNoTracking()
                .Where(addendum => entryIds.Contains(addendum.TargetEntryId))
                .ToListAsync(cancellationToken);
        var vitals = await db.Vitals
            .AsNoTracking()
            .Where(item => visitIds.Contains(item.VisitId))
            .ToListAsync(cancellationToken);
        var labResults = await labDb.LabResults
            .AsNoTracking()
            .Where(result => visitIds.Contains(result.EncounterId))
            .ToListAsync(cancellationToken);
        return HistoryItems(visitIds, entries, addenda, vitals, visits, labResults, facility, type, author, from, to);
    }

    private List<PatientHistoryItemDto> HistoryItems(
        HashSet<Guid> visitIds,
        IReadOnlyCollection<ClinicalEntry> entries,
        IReadOnlyCollection<Addendum> addenda,
        IReadOnlyCollection<VisitVitals> vitals,
        IReadOnlyCollection<Encounter> visits,
        IReadOnlyCollection<LabResult> labResults,
        string? facility,
        string? type,
        string? author,
        DateTimeOffset? from,
        DateTimeOffset? to)
    {
        var items = new List<PatientHistoryItemDto>();
        bool TypeMatches(string recordType, string? entryType = null) =>
            string.IsNullOrWhiteSpace(type)
            || type.Trim().Equals(recordType, StringComparison.OrdinalIgnoreCase)
            || (entryType is not null && type.Trim().Equals(entryType, StringComparison.OrdinalIgnoreCase)
                && false);
        bool FacilityMatches(string value) => string.IsNullOrWhiteSpace(facility)
            || value.Equals(facility.Trim(), StringComparison.OrdinalIgnoreCase);
        bool AuthorMatches(string value) => string.IsNullOrWhiteSpace(author)
            || value.Equals(author.Trim(), StringComparison.OrdinalIgnoreCase);
        bool Range(DateTimeOffset value) => InRange(value, from, to);

        var entryMap = entries.ToDictionary(entry => entry.EntryId);
        if (TypeMatches("ClinicalEntry") || TypeMatches("Note", "Note"))
        {
            foreach (var entry in entries.Where(entry => visitIds.Contains(entry.EncounterId)
                && FacilityMatches(entry.FacilityId)
                && AuthorMatches(entry.AuthorId)
                && Range(entry.CreatedAt)))
            {
                if (!string.IsNullOrWhiteSpace(type) && !TypeMatches("ClinicalEntry")
                    && !type.Trim().Equals(entry.Type, StringComparison.OrdinalIgnoreCase))
                    continue;
                items.Add(new PatientHistoryItemDto
                {
                    RecordType = entry.Type,
                    RecordId = entry.EntryId,
                    VisitId = entry.EncounterId,
                    FacilityId = entry.FacilityId,
                    AuthorId = entry.AuthorId,
                    CreatedAt = entry.CreatedAt,
                    Record = ToDto(entry)
                });
            }
        }
        if (TypeMatches("Addendum"))
        {
            foreach (var addendum in addenda.Where(item => FacilityMatches(item.FacilityId)
                && AuthorMatches(item.AuthorId)
                && Range(item.CreatedAt)))
            {
                if (!entryMap.TryGetValue(addendum.TargetEntryId, out var entry) || !visitIds.Contains(entry.EncounterId))
                    continue;
                items.Add(new PatientHistoryItemDto
                {
                    RecordType = "Addendum",
                    RecordId = addendum.AddendumId,
                    VisitId = entry.EncounterId,
                    FacilityId = addendum.FacilityId,
                    AuthorId = addendum.AuthorId,
                    CreatedAt = addendum.CreatedAt,
                    Record = ToDto(addendum)
                });
            }
        }
        if (TypeMatches("LabResult"))
        {
            var visitMap = visits.ToDictionary(visit => visit.EncounterId);
            foreach (var result in labResults.Where(result => visitIds.Contains(result.EncounterId) && Range(result.RecordedAt)))
            {
                if (!visitMap.TryGetValue(result.EncounterId, out var visit) || !FacilityMatches(visit.FacilityId))
                    continue;
                if (!AuthorMatches(result.TechnicianId) && !AuthorMatches(result.DoctorId))
                    continue;
                items.Add(new PatientHistoryItemDto
                {
                    RecordType = "LabResult",
                    RecordId = result.LabId,
                    VisitId = result.EncounterId,
                    FacilityId = visit.FacilityId,
                    AuthorId = result.TechnicianId,
                    CreatedAt = result.RecordedAt,
                    Record = ToLabResultDto(result, labResults)
                });
            }
        }
        if (TypeMatches("Vitals"))
        {
            foreach (var item in vitals.Where(item => visitIds.Contains(item.VisitId)
                && FacilityMatches(item.FacilityId)
                && AuthorMatches(item.RecordedBy)
                && Range(item.RecordedAt)))
            {
                items.Add(new PatientHistoryItemDto
                {
                    RecordType = "Vitals",
                    RecordId = item.VitalsId,
                    VisitId = item.VisitId,
                    FacilityId = item.FacilityId,
                    AuthorId = item.RecordedBy,
                    CreatedAt = item.RecordedAt,
                    Record = ToDto(item)
                });
            }
        }
        return items;
    }

    private static void Notify(
        ClinicalDbContext db,
        NotificationType type,
        string recipientId,
        Guid patientId,
        Guid visitId,
        string message,
        DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(recipientId)) return;
        db.ClinicalNotifications.Add(new ClinicalNotification
        {
            Type = type,
            RecipientId = recipientId.Trim(),
            PatientId = patientId,
            VisitId = visitId,
            Message = message,
            CreatedAt = createdAt
        });
    }

    private static (int?, int?) ResolveBloodPressure(RecordVitalsRequest request)
    {
        if (request.BpSystolic.HasValue || request.BpDiastolic.HasValue)
            return (request.BpSystolic, request.BpDiastolic);
        if (string.IsNullOrWhiteSpace(request.BloodPressure)) return (null, null);
        var parts = request.BloodPressure.Split('/');
        if (parts.Length != 2 || !int.TryParse(parts[0].Trim(), out var systolic)
            || !int.TryParse(parts[1].Trim(), out var diastolic))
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
        values?.Select(value => value?.Trim() ?? "").Where(value => value.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList() ?? [];

    private static string? FirstNonEmpty(params string?[] values) =>
        values.Select(value => string.IsNullOrWhiteSpace(value) ? null : value.Trim()).FirstOrDefault(value => value is not null);

    private static string ActorId(ActorContext actor, params string?[] fallbacks)
    {
        var values = new List<string?> { actor.ActorId };
        values.AddRange(fallbacks);
        return FirstNonEmpty(values.ToArray()) ?? "";
    }

    private async Task<Patient> RequirePatientAsync(Guid id, CancellationToken cancellationToken) =>
        await patientStore.GetAsync(id, cancellationToken)
        ?? throw new ClinicalRecordException(404, "Patient not found.");

    private static async Task<Encounter> RequireEncounterAsync(ClinicalDbContext db, Guid id, CancellationToken cancellationToken) =>
        await db.Encounters.FirstOrDefaultAsync(item => item.EncounterId == id, cancellationToken)
        ?? throw new ClinicalRecordException(404, "Visit not found.");

    private static async Task<ClinicalEntry> RequireEntryAsync(ClinicalDbContext db, Guid id, CancellationToken cancellationToken) =>
        await db.ClinicalEntries.FirstOrDefaultAsync(item => item.EntryId == id, cancellationToken)
        ?? throw new ClinicalRecordException(404, "Clinical entry not found.");

    private static string Hash(string value) => ClinicalAuditChain.Hash(value);
    private static string HashBytes(byte[] value) => ClinicalAuditChain.HashBytes(value);

    private static void ValidateText(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ClinicalRecordException(400, $"{name} is required.");
    }

    private static void ValidateRequired(bool valid, string message)
    {
        if (!valid) throw new ClinicalRecordException(400, message);
    }

    private static void ValidateDates(DateTimeOffset? from, DateTimeOffset? to)
    {
        if (from.HasValue && to.HasValue && from > to)
            throw new ClinicalRecordException(400, "Start date must not be after end date.");
    }

    private static (int, int) NormalizePage(int page, int pageSize)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            throw new ClinicalRecordException(400, "Page must be positive and page size must be between 1 and 100.");
        return (page, pageSize);
    }

    private static bool Match(string value, string? filter) =>
        string.IsNullOrWhiteSpace(filter) || value.Equals(filter.Trim(), StringComparison.OrdinalIgnoreCase);

    private static bool InRange(DateTimeOffset value, DateTimeOffset? from, DateTimeOffset? to) =>
        (!from.HasValue || value >= from) && (!to.HasValue || value <= to);

    private static LabResultDto ToLabResultDto(LabResult item, IEnumerable<LabResult> allResults) => new()
    {
        LabId = item.LabId,
        OrderId = item.OrderId,
        EncounterId = item.EncounterId,
        DoctorId = item.DoctorId,
        TechnicianId = item.TechnicianId,
        Test = item.Test,
        Value = item.Value,
        Unit = item.Unit,
        RefRange = item.RefRange,
        Status = item.Status,
        ReportUri = item.ReportUri,
        CorrectionOfResultId = item.CorrectionOfResultId,
        CorrectionReason = item.CorrectionReason,
        IsSuperseded = allResults.Any(other => other.CorrectionOfResultId == item.LabId),
        Hash = item.Hash,
        RecordedAt = item.RecordedAt
    };

    private static EncounterDto ToDto(Encounter item) => new()
    {
        EncounterId = item.EncounterId,
        PatientId = item.PatientId,
        DoctorId = item.DoctorId,
        FacilityId = item.FacilityId,
        Status = item.Status,
        CreatedAt = item.CreatedAt
    };

    private static VisitDto ToVisitDto(Encounter item, bool isNewHistory) => new()
    {
        VisitId = item.EncounterId,
        PatientId = item.PatientId,
        FacilityId = item.FacilityId,
        DoctorId = item.DoctorId,
        Reason = item.Reason,
        IntakeBy = item.IntakeBy,
        Status = item.Status,
        FacilityHistoryId = item.FacilityHistoryId,
        IsNewFacilityHistory = isNewHistory,
        FaydaVerified = item.FaydaVerified,
        OtpVerified = item.OtpVerified,
        ConsentVerified = item.ConsentVerified,
        RoutedAt = item.RoutedAt,
        SealedAt = item.SealedAt,
        SealedBy = item.SealedBy,
        CreatedAt = item.CreatedAt
    };

    private static PatientDto ToDto(Patient item) => new()
    {
        PatientId = item.Id,
        FaydaId = item.FaydaId,
        FullName = item.FullName,
        DateOfBirth = item.DateOfBirth,
        Sex = item.Sex,
        Phone = item.Phone,
        Region = item.Region,
        CreatedAt = item.CreatedAt
    };

    private static VitalsDto ToDto(VisitVitals item) => new()
    {
        VitalsId = item.VitalsId,
        VisitId = item.VisitId,
        FacilityId = item.FacilityId,
        RecordedBy = item.RecordedBy,
        WeightKg = item.WeightKg,
        HeightCm = item.HeightCm,
        SystolicMmHg = item.SystolicMmHg,
        DiastolicMmHg = item.DiastolicMmHg,
        TemperatureC = item.TemperatureC,
        PulseBpm = item.PulseBpm,
        OxygenSaturationPct = item.OxygenSaturationPct,
        RecordedAt = item.RecordedAt,
        Hash = item.Hash
    };

    private static ClinicalEntryDto ToDto(ClinicalEntry item) => new()
    {
        EntryId = item.EntryId,
        EncounterId = item.EncounterId,
        Type = item.Type,
        Content = item.Content,
        DiagnosisCode = item.DiagnosisCode,
        DiagnosisDescription = item.DiagnosisDescription,
        Allergies = item.Allergies,
        Procedures = item.Procedures,
        AuthorId = item.AuthorId,
        FacilityId = item.FacilityId,
        CreatedAt = item.CreatedAt,
        PrevHash = item.PrevHash,
        Hash = item.Hash
    };

    private static AddendumDto ToDto(Addendum item) => new()
    {
        AddendumId = item.AddendumId,
        TargetEntryId = item.TargetEntryId,
        Content = item.Content,
        Reason = item.Reason,
        AuthorId = item.AuthorId,
        FacilityId = item.FacilityId,
        CreatedAt = item.CreatedAt
    };

    private static AttachmentDto ToDto(VisitAttachment item) => new()
    {
        AttachmentId = item.AttachmentId,
        VisitId = item.VisitId,
        FileName = item.FileName,
        ContentType = item.ContentType,
        SizeBytes = item.SizeBytes,
        Sha256 = item.Sha256,
        UploadedBy = item.UploadedBy,
        FacilityId = item.FacilityId,
        UploadedAt = item.UploadedAt
    };

    private static LabOrderDto ToDto(LabOrder item) => new()
    {
        OrderId = item.OrderId,
        EncounterId = item.EncounterId,
        DoctorId = item.DoctorId,
        FacilityId = item.FacilityId,
        Test = item.Test,
        TestCode = item.TestCode,
        Priority = item.Priority,
        Status = item.Status,
        OrderedAt = item.OrderedAt
    };

    private static AuditLogDto ToDto(AuditLog item) => new()
    {
        AuditId = item.AuditId,
        Actor = item.Actor,
        Action = item.Action,
        Resource = item.Resource,
        Timestamp = item.Timestamp,
        IP = item.IP,
        Result = item.Result,
        PrevHash = item.PrevHash,
        Hash = item.Hash
    };
}
