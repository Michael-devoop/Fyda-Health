using System.Text.Json;
using FaydaHealth.Prescriptions.Models;
using FaydaHealth.Prescriptions.DTOs;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// THIS module's mapper: the only place entities turn into DTOs (the response body is
/// never the entity). Also owns the SignalR event-name constants (names must match
/// exactly between publisher and portal). The Pharmacy module has its own event
/// constants — no shared file.
/// </summary>
public static class PrescriptionMapper
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>FR-508/FR-606 event names pushed over SignalR and to Dev 5.</summary>
    public static class Events
    {
        public const string PrescriptionCreated = "PrescriptionCreated";
        public const string PrescriptionDispensed = "PrescriptionDispensed";
        public const string PrescriptionCompleted = "PrescriptionCompleted";
        public const string PrescriptionCancelled = "PrescriptionCancelled";
        public const string PrescriptionExpired = "PrescriptionExpired";
        public const string MedicationScheduleUpdated = "MedicationScheduleUpdated";
        public const string LowStockAlert = "LowStockAlert";
    }

    public static PrescriptionItemDto ToItemDto(PrescriptionItem i, List<ScheduleDto>? schedules = null) => new(
        i.Id,
        i.DrugId,
        i.DrugName,
        i.Strength,
        i.Form,
        i.Dose,
        i.Frequency,
        i.DurationDays,
        i.Quantity,
        i.DispensedQuantity,
        Math.Max(0, i.Quantity - i.DispensedQuantity),
        i.Instructions,
        i.MaxRefills,
        i.RefillsUsed,
        schedules);

    public static PrescriptionDto ToDto(Prescription p, List<PrescriptionWarningDto>? warnings = null) => new(
        p.Id,
        p.VisitId,
        p.PatientId,
        p.DoctorId,
        p.FacilityId,
        p.Status.ToString(),
        p.IssuedAtUtc,
        p.ExpiresAtUtc,
        p.CompletedAtUtc,
        p.CancelledAtUtc,
        p.CancellationReason,
        p.Notes,
        p.PatientName,
        p.DoctorName,
        p.Items.Select(i => ToItemDto(i)).ToList(),
        warnings);

    public static ScheduleDto ToScheduleDto(MedicationSchedule s, DateTime nowUtc) => new(
        s.Id,
        s.PrescriptionItemId,
        s.PrescriptionId,
        s.PatientId,
        s.PrescriptionItem?.DrugName ?? "unknown",
        s.PrescriptionItem?.Strength ?? "",
        s.PrescriptionItem?.Dose ?? "",
        s.TimesPerDay,
        s.GapHours,
        s.DurationDays,
        s.StartDateUtc,
        s.EndDateUtc,
        s.FoodInstructions,
        s.Notes,
        s.CreatedById,
        s.CreatedByName,
        s.SupersededAtUtc is null && s.EndDateUtc > nowUtc,
        s.CreatedAtUtc);

    public static DispenseRecordDto ToDto(DispensationItem di)
    {
        var item = di.PrescriptionItem;
        return new DispenseRecordDto(
            di.Id,
            di.PrescriptionItemId,
            di.Dispensation?.PrescriptionId ?? Guid.Empty,
            item?.DrugId ?? Guid.Empty,
            item?.DrugName ?? "unknown",
            item?.Strength ?? "",
            di.DispensedDrugId,
            string.IsNullOrWhiteSpace(di.DispensedDrugName) ? "unknown" : di.DispensedDrugName,
            di.IsSubstitution,
            di.SubstitutionReason,
            di.Quantity,
            di.BatchNumber,
            di.Dispensation?.PharmacistId ?? Guid.Empty,
            di.Dispensation?.PharmacistName,
            di.DispensedAtUtc,
            item is null ? 0 : Math.Max(0, item.Quantity - item.DispensedQuantity),
            di.Dispensation?.Prescription?.Status.ToString() ?? "");
    }

    // ---------- immutable dispense snapshots (FR-606) ----------

    private sealed record SnapshotLine(string DrugName, string Strength, int Quantity,
        string BatchNumber, bool IsSubstitution, string? PrescribedDrugName, string? SubstitutionReason);

    public static string SerializeSnapshot(IEnumerable<DispensedSnapshotLine> lines) =>
        JsonSerializer.Serialize(lines.Select(l => new SnapshotLine(
            l.DrugName, l.Strength, l.Quantity, l.BatchNumber,
            l.IsSubstitution, l.PrescribedDrugName, l.SubstitutionReason)).ToList(), Json);

    public static List<DispensedSnapshotLine> ParseSnapshot(string itemsJson)
    {
        try
        {
            var rows = JsonSerializer.Deserialize<List<SnapshotLine>>(itemsJson, Json) ?? [];
            return rows.Select(r => new DispensedSnapshotLine(
                r.DrugName, r.Strength, r.Quantity, r.BatchNumber,
                r.IsSubstitution, r.PrescribedDrugName, r.SubstitutionReason)).ToList();
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public sealed record DispensedSnapshotLine(
        string DrugName,
        string Strength,
        int Quantity,
        string BatchNumber,
        bool IsSubstitution = false,
        string? PrescribedDrugName = null,
        string? SubstitutionReason = null);

    // ---------- FR-504 medication history ----------

    public static PatientMedicationHistoryDto ToHistoryDto(
        Guid patientId, string? patientName,
        List<Prescription> prescriptions, DateTime nowUtc)
    {
        var prescriptionDtos = prescriptions.Select(p =>
        {
            var schedulesByItem = p.Schedules
                .Where(s => s.SupersededAtUtc is null)
                .GroupBy(s => s.PrescriptionItemId)
                .ToDictionary(g => g.Key, g => g
                    .OrderByDescending(s => s.CreatedAtUtc)
                    .Select(s => ToScheduleDto(s, nowUtc))
                    .ToList());

            var itemDtos = p.Items.Select(i => new MedicationHistoryItemDto(
                i.Id, i.DrugId, i.DrugName, i.Strength, i.AtcCode,
                i.Dose, i.Frequency, i.DurationDays,
                i.Quantity, i.DispensedQuantity, Math.Max(0, i.Quantity - i.DispensedQuantity),
                i.Instructions, i.MaxRefills, i.RefillsUsed,
                schedulesByItem.TryGetValue(i.Id, out var list) ? list : [])).ToList();

            var dispenseDtos = p.Dispensations
                .SelectMany(d => d.DispensationItems)
                .OrderByDescending(di => di.DispensedAtUtc)
                .Select(ToDto)
                .ToList();

            return new MedicationHistoryPrescriptionDto(
                p.Id, p.VisitId, p.FacilityId, p.DoctorId, p.DoctorName,
                p.Status.ToString(), p.IssuedAtUtc, p.ExpiresAtUtc,
                p.CompletedAtUtc, p.CancelledAtUtc, p.CancellationReason,
                p.Notes, p.WarningsJson, itemDtos, dispenseDtos);
        }).ToList();

        var activeSchedules = prescriptions
            .Where(p => p.Status != PrescriptionStatus.Cancelled)
            .SelectMany(p => p.Schedules)
            .Where(s => s.SupersededAtUtc is null && s.EndDateUtc > nowUtc)
            .OrderBy(s => s.StartDateUtc)
            .Select(s => ToScheduleDto(s, nowUtc))
            .ToList();

        return new PatientMedicationHistoryDto(patientId, patientName, prescriptionDtos, activeSchedules);
    }
}
