using FaydaHealth.Prescriptions.Services;
using FaydaHealth.Prescriptions.Models;
using FaydaHealth.Prescriptions.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// FR-605 + FR-703 — dose schedules: times per day, gap between doses, duration and food
/// instructions, registered by the pharmacist (or doctor) as part of the patient's
/// centralized drug-taking history.
/// PUT /api/v1/prescription-items/{itemId}/schedule = UPSERT: the previously active
/// schedule for the item is superseded (SupersededAtUtc stamped — never deleted, the
/// drug-taking history is append-only) and the new schedule is returned.
/// Shape validation lives inline here (the module keeps only controller + service).
/// </summary>
public interface IMedicationScheduleService
{
    Task<ScheduleDto> PutAsync(Guid prescriptionItemId, PutScheduleRequest request, string ip);
    Task<List<ScheduleDto>> MySchedulesAsync();
}

public class MedicationScheduleService(
    PrescriptionDbContext db,
    IConsentApiClient consents,
    IAuditApiClient audit,
    INotificationApiClient notifications,
    IHubPusher hub,
    ICurrentUser me) : IMedicationScheduleService
{
    public async Task<ScheduleDto> PutAsync(
        Guid prescriptionItemId, PutScheduleRequest request, string ip)
    {
        ValidateRequest(request);

        var itemRef = await db.PrescriptionItems
            .AsNoTracking()
            .Where(i => i.Id == prescriptionItemId)
            .Select(i => new { i.PrescriptionId })
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException("PrescriptionItem");

        var patientId = await db.Prescriptions
            .AsNoTracking()
            .Where(p => p.Id == itemRef.PrescriptionId)
            .Select(p => (Guid?)p.PatientId)
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException("Prescription");

        // Consent=Yes on the route for BOTH pharmacist and doctor.
        await consents.EnsureAccessAsync(patientId, me.UserId, "schedules.write");

        // Lock the prescription row: concurrent PUTs on the same (or sibling) item
        // serialize, so only one schedule can end up active per item.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var prescription = await db.LockPrescriptionAsync(itemRef.PrescriptionId)
            ?? throw new NotFoundException("Prescription");
        await db.Entry(prescription).Collection(p => p.Schedules).LoadAsync();

        var item = await db.PrescriptionItems.FirstOrDefaultAsync(i => i.Id == prescriptionItemId)
            ?? throw new NotFoundException("PrescriptionItem");

        // A cancelled prescription can no longer receive schedules; a completed one can
        // (counselling after a full dispense is normal).
        if (prescription.Status == PrescriptionStatus.Cancelled)
            throw new ConflictError("Cannot register a dose schedule on a cancelled prescription.");

        var nowUtc = DateTime.UtcNow;
        var startUtc = request.StartDateUtc.HasValue
            ? DateTime.SpecifyKind(request.StartDateUtc.Value, DateTimeKind.Utc)
            : nowUtc;

        // Append-only history: supersede the active schedule(s) of this item, then add the new one.
        foreach (var active in prescription.Schedules.Where(s => s.SupersededAtUtc is null))
            active.SupersededAtUtc = nowUtc;

        var schedule = new MedicationSchedule
        {
            PrescriptionId = prescription.Id,
            PrescriptionItemId = item.Id,
            PatientId = prescription.PatientId,
            TimesPerDay = request.TimesPerDay,
            GapHours = request.GapHours,
            DurationDays = request.DurationDays,
            StartDateUtc = startUtc,
            EndDateUtc = startUtc.AddDays(request.DurationDays),
            FoodInstructions = request.FoodInstructions.Trim(),
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            CreatedById = me.UserId,
            CreatedByName = me.FullName,
            CreatedAtUtc = nowUtc
        };

        // Explicit DbSet.Add — a preset Guid key would otherwise be graph-discovered as
        // Modified (EF treats key-set entities as existing) and fail to save.
        db.MedicationSchedules.Add(schedule);
        schedule.Prescription = prescription;   // populate navigations for DTO mapping
        schedule.PrescriptionItem = item;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        var drugLabel = $"{item.DrugName} {item.Strength}".Trim();
        await audit.LogAsync(me.UserId, me.Role, "UpdatedMedicationSchedule", prescription.PatientId,
            $"Set schedule for {drugLabel}: {schedule.TimesPerDay}x/day, every {schedule.GapHours}h " +
            $"for {schedule.DurationDays}d ({schedule.FoodInstructions})", ip);

        await notifications.PushAsync(prescription.PatientId, "InApp",
            "Medication schedule updated",
            $"{drugLabel}: {schedule.TimesPerDay} time(s)/day, every {schedule.GapHours}h for " +
            $"{schedule.DurationDays} day(s) — {schedule.FoodInstructions}.");

        var dto = PrescriptionMapper.ToScheduleDto(schedule, nowUtc);
        await hub.PushToUserAsync(prescription.PatientId,
            PrescriptionMapper.Events.MedicationScheduleUpdated, dto);

        return dto;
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

    private static void ValidateRequest(PutScheduleRequest request)
    {
        if (request.TimesPerDay is < 1 or > 24)
            throw new BadRequestError("TimesPerDay must be between 1 and 24.");
        if (request.GapHours is < 1 or > 72)
            throw new BadRequestError("GapHours must be between 1 and 72.");
        if (request.DurationDays is < 1 or > 365)
            throw new BadRequestError("DurationDays must be between 1 and 365.");
        if (string.IsNullOrWhiteSpace(request.FoodInstructions))
            throw new BadRequestError("FoodInstructions is required (e.g., 'After meals').");
        if (request.FoodInstructions.Length > 200)
            throw new BadRequestError("FoodInstructions must be at most 200 characters.");
        if (request.Notes is not null && request.Notes.Length > 500)
            throw new BadRequestError("Notes must be at most 500 characters.");
    }
}
