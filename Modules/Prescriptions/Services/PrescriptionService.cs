using System.Text.Json;
using FaydaHealth.Prescriptions.Services;
using FaydaHealth.Prescriptions.Models;
using FaydaHealth.Prescriptions.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// Dev 4 — prescribing, safety checks, cancellation, pharmacist work list and the
/// medication-history views.
///
/// CROSS-MODULE COMMUNICATION GOES THROUGH PEER CLIENT CONTRACTS
/// (in-process adapters in the single-host deployment; optional HTTP clients for split deployment):
///   consent   → IConsentApiClient    (Dev 1)            — checked on every Consent=Yes route, never cached (FR-905)
///   visits    → IVisitApiClient      (Dev 3)            — GET /api/v1/visits/{id} (FR-502 link)
///   allergies → IVisitApiClient      (Dev 3)            — FR-410 advisory warnings
///   audit     → IAuditApiClient      (Dev 5)            — every access and status change (FR-105/FR-606)
///   events    → IHubPusher           (host)             — FR-508 prescription created / cancelled (+ portal realtime)
///   drugs     → IDrugApiClient       (PHARMACY MODULE)  — catalog snapshots, FR-506 caps, stock movements
/// Patient/doctor/facility identity travels as GUIDs; the FAN never appears in URLs.
/// Shape validation lives inline here (the module keeps only controller + service).
/// </summary>
public interface IPrescriptionService
{
    /// <summary>POST /api/v1/prescriptions/check — FR-410 advisory warnings, never blocking.</summary>
    Task<PrescriptionCheckResponse> CheckAsync(PrescriptionCheckRequest request, string ip);

    /// <summary>POST /api/v1/visits/{visitId}/prescriptions — FR-501, FR-502, FR-506, FR-508.</summary>
    Task<PrescriptionDto> CreateForVisitAsync(Guid visitId, CreateVisitPrescriptionRequest request, string ip);

    /// <summary>GET /api/v1/prescriptions/{prescriptionId} — FR-502, FR-503.</summary>
    Task<PrescriptionDto> GetAsync(Guid prescriptionId, string ip);

    /// <summary>POST /api/v1/prescriptions/{prescriptionId}/cancel — FR-503, FR-507, FR-508.</summary>
    Task<PrescriptionDto> CancelAsync(Guid prescriptionId, CancelPrescriptionRequest request, string ip);

    /// <summary>GET /api/v1/patients/{patientId}/medications — FR-504 full history (doctor/pharmacist, consented).</summary>
    Task<PatientMedicationHistoryDto> MedicationsForPatientAsync(Guid patientId, string ip);

    /// <summary>GET /api/v1/patients/{patientId}/prescriptions?status=active — FR-601 pharmacist work list.</summary>
    Task<List<PrescriptionDto>> ForPatientAsync(Guid patientId, string? status, string ip);

    // ---- patient-portal reads consumed by Dev 5 (in-process service, same host) ----
    Task<List<PrescriptionDto>> ListMineAsync();
    Task<List<ScheduleDto>> MySchedulesAsync();
    Task<PatientMedicationHistoryDto> HistoryForMeAsync();
}

public class PrescriptionService(
    PrescriptionDbContext db,
    IConsentApiClient consents,
    IVisitApiClient visits,
    IAuditApiClient audit,
    INotificationApiClient notifications,
    IDrugApiClient drugs,
    IHubPusher hub,
    ICurrentUser me,
    IDrugInteractionChecker interactionChecker,
    IOptions<PrescriptionOptions> options) : IPrescriptionService
{
    // ==================================================================
    // POST /api/v1/prescriptions/check  (FR-410)
    // ==================================================================

    public async Task<PrescriptionCheckResponse> CheckAsync(PrescriptionCheckRequest request, string ip)
    {
        ValidateCheckRequest(request);

        // Consent=Yes per the endpoint contract — the doctor must have consent even to run the check.
        await consents.EnsureAccessAsync(request.PatientId, me.UserId, "prescriptions.check");

        var names = await ResolveDrugNamesAsync(request.Items);
        var (warnings, allergyAvailable, interactionAvailable) =
            await interactionChecker.CheckAsync(request.PatientId, names);

        await audit.LogAsync(me.UserId, me.Role, "CheckedPrescriptionSafety", request.PatientId,
            $"Safety check for {names.Count} drug(s): {warnings.Count} warning(s)", ip);

        return new PrescriptionCheckResponse(request.PatientId, warnings, allergyAvailable, interactionAvailable);
    }

    // ==================================================================
    // POST /api/v1/visits/{visitId}/prescriptions  (FR-501, FR-502, FR-506, FR-508)
    // ==================================================================

    public async Task<PrescriptionDto> CreateForVisitAsync(
        Guid visitId, CreateVisitPrescriptionRequest request, string ip)
    {
        ValidateCreateRequest(request);

        // 1. The visit must exist (404) and must not be cancelled (409) — Dev 3 owns visits, we call the API.
        var visit = await visits.GetVisitAsync(visitId)
            ?? throw new NotFoundException("Visit");

        if (visit.IsCancelled)
            throw new ConflictError("Visit is cancelled — prescriptions can no longer be written against it.");

        // 2. Only the visit's doctor may prescribe (403). Identity comes from the token.
        if (visit.DoctorId != Guid.Empty && visit.DoctorId != me.UserId)
            throw new ForbiddenError("Only the doctor assigned to this visit can write its prescription.");

        // 3. Optional patient integrity check in the body must match the visit's patient (400).
        if (request.PatientId.HasValue && request.PatientId.Value != visit.PatientId)
            throw new BadRequestError("PatientId does not match the patient of this visit.");

        // 4. Rule 1 — no consent, no prescription (403). Checked every time, never cached (FR-905).
        await consents.EnsureAccessAsync(visit.PatientId, me.UserId, "prescriptions.create");

        // 5. One OPEN prescription per visit (409) — a new one is allowed after completion, cancellation or expiry.
        var openExists = await db.Prescriptions.AnyAsync(p => p.VisitId == visitId
            && (p.Status == PrescriptionStatus.Open || p.Status == PrescriptionStatus.PartiallyDispensed));
        if (openExists)
            throw new ConflictError("An open prescription already exists for this visit — complete or cancel it first.");

        // 6. Resolve every item against the PHARMACY MODULE's catalog (over its API — we hold
        //    no drug table): FR-505 (managed list), FR-608 (expired/recalled drugs cannot be
        //    prescribed), FR-506 (quantity cap + refill limit).
        var items = request.Items!;
        var resolved = new List<(CreateVisitPrescriptionItemRequest Request, DrugSnapshot Drug)>(items.Count);
        foreach (var item in items)
        {
            var drug = await drugs.GetDrugAsync(item.DrugId)
                ?? throw new NotFoundException($"Drug {item.DrugId}");

            if (!drug.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
                throw new ConflictError(
                    $"Drug '{drug.Name} {drug.Strength}' cannot be prescribed because its catalog status is {drug.Status} (FR-608).");

            if (item.Quantity > drug.MaxQuantityPerLine)
                throw new ConflictError(
                    $"Quantity {item.Quantity} exceeds the maximum of {drug.MaxQuantityPerLine} units per line for '{drug.Name} {drug.Strength}' (FR-506).");

            if (item.MaxRefills.HasValue && item.MaxRefills.Value > drug.RefillLimit)
                throw new ConflictError(
                    $"MaxRefills {item.MaxRefills.Value} exceeds the refill limit of {drug.RefillLimit} allowed for '{drug.Name} {drug.Strength}' (FR-506).");

            resolved.Add((item, drug));
        }

        // 7. FR-410 — allergy + interaction warnings. Advisory only: care is never blocked.
        var drugNames = resolved.Select(r => r.Drug.Name).ToList();
        var (warnings, _, _) = await interactionChecker.CheckAsync(visit.PatientId, drugNames);

        // 8. Build the prescription. FR-502: visit + patient + doctor + facility all linked.
        var now = DateTime.UtcNow;
        var prescription = new Prescription
        {
            PatientId = visit.PatientId,
            DoctorId = me.UserId,
            VisitId = visit.Id,
            FacilityId = visit.FacilityId,
            PatientName = visit.PatientName,
            DoctorName = me.FullName,
            Status = PrescriptionStatus.Open,
            IssuedAtUtc = now,
            ExpiresAtUtc = now.AddDays(options.Value.DefaultPrescriptionDays),
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            WarningsJson = warnings.Count > 0 ? JsonSerializer.Serialize(warnings, JsonOptions) : null
        };

        foreach (var (req, drug) in resolved)
        {
            prescription.Items.Add(new PrescriptionItem
            {
                DrugId = drug.Id,
                DrugName = drug.Name,          // FR-501 snapshots — the record outlives catalog changes
                Strength = drug.Strength,
                Form = drug.Form,
                AtcCode = drug.AtcCode,
                Dose = req.Dose.Trim(),
                Frequency = req.Frequency.Trim(),
                DurationDays = req.DurationDays,
                Quantity = req.Quantity,
                DispensedQuantity = 0,
                Instructions = string.IsNullOrWhiteSpace(req.Instructions) ? null : req.Instructions.Trim(),
                MaxRefills = req.MaxRefills ?? drug.RefillLimit,   // FR-506 default from the catalog
                RefillsUsed = 0
            });
        }

        db.Prescriptions.Add(prescription);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "ux_prescriptions_visit_id_active"
        })
        {
            // Two concurrent create requests both saw no open prescription; the partial
            // unique index let exactly one win and this one is reported as a normal 409.
            throw new ConflictError("An open prescription already exists for this visit — complete or cancel it first.");
        }

        // 9. FR-606 audit + FR-904 notification + FR-508 event (prescription created).
        await audit.LogAsync(me.UserId, me.Role, "CreatedPrescription", prescription.PatientId,
            $"Prescribed {string.Join(", ", drugNames)} for visit {visit.Id} " +
            (warnings.Count > 0 ? $"({warnings.Count} safety warning(s))" : "(no safety warnings)"), ip);

        await notifications.PushAsync(prescription.PatientId, "InApp",
            "New prescription",
            $"Dr. {me.FullName} issued you a prescription ({string.Join(", ", drugNames)}).");

        await hub.PushToUserAsync(prescription.PatientId, PrescriptionMapper.Events.PrescriptionCreated,
            new { prescriptionId = prescription.Id, visitId = visit.Id, issuedAtUtc = prescription.IssuedAtUtc, items = drugNames });

        return PrescriptionMapper.ToDto(prescription, warnings);
    }

    // ==================================================================
    // GET /api/v1/prescriptions/{prescriptionId}  (FR-502, FR-503)
    // ==================================================================

    public async Task<PrescriptionDto> GetAsync(Guid prescriptionId, string ip)
    {
        var prescription = await LoadAsync(prescriptionId)
            ?? throw new NotFoundException("Prescription");

        await consents.EnsureAccessAsync(prescription.PatientId, me.UserId, "prescriptions.read");

        await audit.LogAsync(me.UserId, me.Role, "ViewedPrescription", prescription.PatientId,
            $"Viewed prescription {prescription.Id} ({prescription.Status})", ip);

        return PrescriptionMapper.ToDto(prescription);
    }

    // ==================================================================
    // POST /api/v1/prescriptions/{prescriptionId}/cancel  (FR-503, FR-507, FR-508)
    // ==================================================================

    public async Task<PrescriptionDto> CancelAsync(
        Guid prescriptionId, CancelPrescriptionRequest request, string ip)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new BadRequestError("A cancellation reason is required.");
        if (request.Reason.Length > 500)
            throw new BadRequestError("Cancellation reason must be at most 500 characters.");

        // Lock the prescription row so concurrent dispense/cancel/schedule writes serialize
        // and a cancel cannot overwrite a dispense that completed the prescription.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var prescription = await db.LockPrescriptionAsync(prescriptionId)
            ?? throw new NotFoundException("Prescription");
        await db.Entry(prescription).Collection(p => p.Items).LoadAsync();
        await db.Entry(prescription).Collection(p => p.Schedules).LoadAsync();

        // Only the prescribing doctor cancels (403).
        if (prescription.DoctorId != me.UserId)
            throw new ForbiddenError("Only the prescribing doctor can cancel this prescription.");

        // FR-507: Completed or Cancelled prescriptions can no longer change state (409).
        if (prescription.Status is PrescriptionStatus.Completed or PrescriptionStatus.Cancelled)
            throw new ConflictError($"Prescription is already {prescription.Status} and cannot be cancelled.");

        await consents.EnsureAccessAsync(prescription.PatientId, me.UserId, "prescriptions.cancel");

        var now = DateTime.UtcNow;
        prescription.Status = PrescriptionStatus.Cancelled;
        prescription.CancelledAtUtc = now;
        prescription.CancellationReason = request.Reason.Trim();
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        await audit.LogAsync(me.UserId, me.Role, "CancelledPrescription", prescription.PatientId,
            $"Cancelled prescription {prescription.Id}: {prescription.CancellationReason}", ip);

        await notifications.PushAsync(prescription.PatientId, "InApp",
            "Prescription cancelled",
            $"Dr. {me.FullName} cancelled a prescription ({prescription.CancellationReason}).");

        await hub.PushToUserAsync(prescription.PatientId, PrescriptionMapper.Events.PrescriptionCancelled,
            new { prescriptionId = prescription.Id, cancelledAtUtc = now, reason = prescription.CancellationReason });

        return PrescriptionMapper.ToDto(prescription);
    }

    // ==================================================================
    // GET /api/v1/patients/{patientId}/medications  (FR-504)
    // ==================================================================

    public async Task<PatientMedicationHistoryDto> MedicationsForPatientAsync(Guid patientId, string ip)
    {
        // FR-504: authorized doctors AND pharmacists — both need valid consent (Consent=Yes).
        await consents.EnsureAccessAsync(patientId, me.UserId, "medications.history");

        var prescriptions = await LoadHistoryAsync(patientId);

        await audit.LogAsync(me.UserId, me.Role, "ViewedMedicationHistory", patientId,
            $"Viewed medication history ({prescriptions.Count} prescription(s))", ip);

        // Patient display name comes from the snapshot taken when the first prescription was issued.
        var patientName = prescriptions.FirstOrDefault()?.PatientName;
        return PrescriptionMapper.ToHistoryDto(patientId, patientName, prescriptions, DateTime.UtcNow);
    }

    // ==================================================================
    // GET /api/v1/patients/{patientId}/prescriptions?status=active  (FR-601)
    // ==================================================================

    public async Task<List<PrescriptionDto>> ForPatientAsync(Guid patientId, string? status, string ip)
    {
        var filter = ParseStatusFilter(status);

        // FR-601: the pharmacist sees active prescriptions ONLY with valid consent.
        await consents.EnsureAccessAsync(patientId, me.UserId, "pharmacy.worklist");

        var now = DateTime.UtcNow;
        var query = db.Prescriptions
            .AsNoTracking()
            .Include(p => p.Items)
            .Where(p => p.PatientId == patientId);

        query = filter switch
        {
            StatusFilter.Active => query.Where(p =>
                (p.Status == PrescriptionStatus.Open || p.Status == PrescriptionStatus.PartiallyDispensed)
                && p.ExpiresAtUtc > now),
            StatusFilter.Open => query.Where(p => p.Status == PrescriptionStatus.Open && p.ExpiresAtUtc > now),
            StatusFilter.PartiallyDispensed => query.Where(p => p.Status == PrescriptionStatus.PartiallyDispensed),
            StatusFilter.Completed => query.Where(p => p.Status == PrescriptionStatus.Completed),
            StatusFilter.Cancelled => query.Where(p => p.Status == PrescriptionStatus.Cancelled),
            _ => query
        };

        var prescriptions = await query
            .OrderBy(p => p.ExpiresAtUtc)
            .ToListAsync();

        await audit.LogAsync(me.UserId, me.Role, "ViewedActivePrescriptions", patientId,
            $"Viewed {prescriptions.Count} prescription(s) (status={status ?? "active"})", ip);

        return prescriptions.Select(p => PrescriptionMapper.ToDto(p)).ToList();
    }

    // ==================================================================
    // Patient portal reads (Dev 5 consumes these service methods in-process)
    // ==================================================================

    public async Task<List<PrescriptionDto>> ListMineAsync()
    {
        var prescriptions = await LoadHistoryAsync(me.UserId);
        return prescriptions.Select(p => PrescriptionMapper.ToDto(p)).ToList();
    }

    public async Task<List<ScheduleDto>> MySchedulesAsync()
    {
        var now = DateTime.UtcNow;
        var schedules = await db.MedicationSchedules
            .AsNoTracking()
            .Where(s => s.PatientId == me.UserId && s.SupersededAtUtc == null)
            .Include(s => s.PrescriptionItem)
            .OrderByDescending(s => s.CreatedAtUtc)
            .ToListAsync();

        return schedules.Select(s => PrescriptionMapper.ToScheduleDto(s, now)).ToList();
    }

    public async Task<PatientMedicationHistoryDto> HistoryForMeAsync()
    {
        var prescriptions = await LoadHistoryAsync(me.UserId);
        return PrescriptionMapper.ToHistoryDto(me.UserId, me.FullName, prescriptions, DateTime.UtcNow);
    }

    // ------------------------------------------------------------------
    // helpers
    // ------------------------------------------------------------------

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private enum StatusFilter { Active, Open, PartiallyDispensed, Completed, Cancelled, All }

    private static StatusFilter ParseStatusFilter(string? status)
    {
        if (string.IsNullOrWhiteSpace(status) || status.Equals("active", StringComparison.OrdinalIgnoreCase))
            return StatusFilter.Active;

        return status.Trim().ToLowerInvariant() switch
        {
            "active" => StatusFilter.Active,
            "open" => StatusFilter.Open,
            "partial" or "partiallydispensed" or "partially dispensed" => StatusFilter.PartiallyDispensed,
            "completed" => StatusFilter.Completed,
            "cancelled" => StatusFilter.Cancelled,
            "all" => StatusFilter.All,
            _ => throw new BadRequestError(
                "Unknown status filter — use active (default), open, partial, completed, cancelled or all.")
        };
    }

    private async Task<List<string>> ResolveDrugNamesAsync(List<PrescriptionCheckItemRequest> items)
    {
        var names = new List<string>();
        foreach (var item in items)
        {
            if (item.DrugId.HasValue)
            {
                // Resolve through the PHARMACY MODULE's API; fall back to the free-name field
                // when the catalog has no such drug (decision support before picking an entry).
                var name = (await drugs.GetDrugAsync(item.DrugId.Value))?.Name ?? item.DrugName;
                if (!string.IsNullOrWhiteSpace(name)) names.Add(name.Trim());
            }
            else if (!string.IsNullOrWhiteSpace(item.DrugName))
            {
                names.Add(item.DrugName.Trim());
            }
        }

        return names
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private Task<Prescription?> LoadAsync(Guid prescriptionId) =>
        db.Prescriptions
            .Include(p => p.Items)
            .Include(p => p.Schedules)
            .FirstOrDefaultAsync(p => p.Id == prescriptionId);

    private Task<List<Prescription>> LoadHistoryAsync(Guid patientId) =>
        db.Prescriptions
            .AsNoTracking()
            .Where(p => p.PatientId == patientId)
            .Include(p => p.Items)   // drug name/strength/ATC are FR-501 snapshots on the item
            .Include(p => p.Dispensations).ThenInclude(d => d.DispensationItems)
            .Include(p => p.Schedules)
            .OrderByDescending(p => p.IssuedAtUtc)
            .AsSplitQuery()
            .ToListAsync();

    // ------------------------------------------------------------------
    // inline shape validation (module keeps only controller + service)
    // ------------------------------------------------------------------

    private void ValidateCheckRequest(PrescriptionCheckRequest request)
    {
        if (request.PatientId == Guid.Empty)
            throw new BadRequestError("PatientId is required.");

        if (request.Items is null || request.Items.Count == 0)
            throw new BadRequestError("At least one drug is required for a safety check.");

        if (request.Items.Count > options.Value.MaxItemsPerPrescription)
            throw new BadRequestError($"A check supports at most {options.Value.MaxItemsPerPrescription} drugs.");

        foreach (var item in request.Items)
        {
            if (!item.DrugId.HasValue && string.IsNullOrWhiteSpace(item.DrugName))
                throw new BadRequestError("Each item needs drugId or drugName.");
        }
    }

    private void ValidateCreateRequest(CreateVisitPrescriptionRequest request)
    {
        if (request.PatientId.HasValue && request.PatientId.Value == Guid.Empty)
            throw new BadRequestError("PatientId cannot be an empty GUID.");

        if (!string.IsNullOrWhiteSpace(request.Notes) && request.Notes.Length > 1000)
            throw new BadRequestError("Notes must be at most 1000 characters.");

        if (request.Items is null || request.Items.Count == 0)
            throw new BadRequestError("A prescription needs at least one item.");

        if (request.Items.Count > options.Value.MaxItemsPerPrescription)
            throw new BadRequestError(
                $"A prescription may carry at most {options.Value.MaxItemsPerPrescription} items.");

        foreach (var item in request.Items)
        {
            if (item.DrugId == Guid.Empty)
                throw new BadRequestError("DrugId is required — pick from GET /api/v1/drugs.");
            if (string.IsNullOrWhiteSpace(item.Dose))
                throw new BadRequestError("Dose is required (e.g. \"1 tablet\").");
            if (item.Dose.Length > 50)
                throw new BadRequestError("Dose must be at most 50 characters.");
            if (string.IsNullOrWhiteSpace(item.Frequency))
                throw new BadRequestError("Frequency is required (e.g. \"3 times a day\").");
            if (item.Frequency.Length > 50)
                throw new BadRequestError("Frequency must be at most 50 characters.");
            if (item.DurationDays is < 1 or > 365)
                throw new BadRequestError("DurationDays must be between 1 and 365.");
            if (item.Quantity is < 1 or > 500)
                throw new BadRequestError(
                    "Quantity must be between 1 and 500 units (the drug's MaxQuantityPerLine rule is checked against the pharmacy catalog).");
            if (item.Instructions is not null && item.Instructions.Length > 500)
                throw new BadRequestError("Instructions must be at most 500 characters.");
            if (item.MaxRefills is < 0 or > 12)
                throw new BadRequestError("MaxRefills must be between 0 and 12.");
        }
    }
}
