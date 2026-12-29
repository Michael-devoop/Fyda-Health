namespace FaydaHealth.Prescriptions.DTOs;

// ============================================================================
// Dispensing (FR-602..FR-604, FR-606..FR-608), dose schedules (FR-605) and the
// medication history view (FR-504) DTOs — this module's own copy, shared with nobody.
// ============================================================================

/// <summary>
/// One dispense act against a prescription ITEM (POST /api/v1/prescription-items/{itemId}/dispenses).
/// Quantity, batch, pharmacist and time are recorded WITHOUT changing the prescription
/// (FR-602). quantity omitted/0 → dispense the full remaining amount (FR-603 partial
/// keeps the rest open). FR-607: substitution records the generic + reason while the
/// original drug stays on the item.
/// </summary>
public record DispenseItemBody(
    int? Quantity = null,
    string? BatchNumber = null,
    Guid? SubstituteDrugId = null,
    string? SubstitutionReason = null);

public record DispenseRecordDto(
    Guid Id,
    Guid PrescriptionItemId,
    Guid PrescriptionId,
    Guid PrescribedDrugId,
    string PrescribedDrugName,
    string PrescribedStrength,
    Guid DispensedDrugId,
    string DispensedDrugName,
    bool IsSubstitution,
    string? SubstitutionReason,
    int Quantity,
    string BatchNumber,
    Guid PharmacistId,
    string? PharmacistName,
    DateTime DispensedAtUtc,
    int ItemRemainingQuantity,
    string PrescriptionStatus);       // Open | PartiallyDispensed | Completed (post-dispense state)

/// <summary>FR-605 dose schedule: times per day, gap, duration, food instructions.</summary>
public record ScheduleDto(
    Guid Id,
    Guid PrescriptionItemId,
    Guid PrescriptionId,
    Guid PatientId,
    string DrugName,
    string Strength,
    string PrescribedDose,
    int TimesPerDay,
    int GapHours,
    int DurationDays,
    DateTime StartDateUtc,
    DateTime EndDateUtc,
    string FoodInstructions,
    string? Notes,
    Guid CreatedById,
    string? CreatedByName,
    bool IsActive,
    DateTime CreatedAtUtc);

public record PutScheduleRequest(
    int TimesPerDay,
    int GapHours,
    int DurationDays,
    string FoodInstructions,
    DateTime? StartDateUtc = null,
    string? Notes = null);

// ---------- GET /api/v1/patients/{patientId}/medications (FR-504) ----------

public record MedicationHistoryItemDto(
    Guid ItemId,
    Guid DrugId,
    string DrugName,
    string Strength,
    string AtcCode,
    string Dose,
    string Frequency,
    int DurationDays,
    int PrescribedQuantity,
    int DispensedQuantity,
    int RemainingQuantity,
    string? Instructions,
    int MaxRefills,
    int RefillsUsed,
    List<ScheduleDto> Schedules);

public record MedicationHistoryPrescriptionDto(
    Guid PrescriptionId,
    Guid VisitId,
    Guid? FacilityId,
    Guid DoctorId,
    string? DoctorName,
    string Status,
    DateTime IssuedAtUtc,
    DateTime ExpiresAtUtc,
    DateTime? CompletedAtUtc,
    DateTime? CancelledAtUtc,
    string? CancellationReason,
    string? Notes,
    string? Warnings,
    List<MedicationHistoryItemDto> Items,
    List<DispenseRecordDto> Dispensations);

public record PatientMedicationHistoryDto(
    Guid PatientId,
    string? PatientName,
    List<MedicationHistoryPrescriptionDto> Prescriptions,
    List<ScheduleDto> ActiveSchedules);
