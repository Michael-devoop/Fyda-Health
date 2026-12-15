namespace FaydaHealth.Prescriptions.DTOs;

// ============================================================================
// /api/v1 prescription DTOs (FR-410, FR-501..FR-504, FR-506..FR-508, FR-601).
// Status strings follow FR-503 exactly: Open | PartiallyDispensed | Completed | Cancelled.
// Patient identity travels as GUIDs — never a Fayda ID (FAN) in URLs or payloads.
// ============================================================================

/// <summary>FR-501: drug, strength, form, dose, frequency, duration, quantity, notes.</summary>
public record PrescriptionItemDto(
    Guid ItemId,
    Guid DrugId,
    string DrugName,
    string Strength,
    string Form,
    string Dose,
    string Frequency,
    int DurationDays,
    int Quantity,
    int DispensedQuantity,
    int RemainingQuantity,
    string? Instructions,
    int MaxRefills,
    int RefillsUsed,
    List<ScheduleDto>? Schedules = null);

public record PrescriptionDto(
    Guid PrescriptionId,
    Guid VisitId,                 // FR-502
    Guid PatientId,
    Guid DoctorId,
    Guid? FacilityId,
    string Status,                // FR-503
    DateTime IssuedAtUtc,
    DateTime ExpiresAtUtc,
    DateTime? CompletedAtUtc,     // FR-604
    DateTime? CancelledAtUtc,
    string? CancellationReason,
    string? Notes,
    string? PatientName,
    string? DoctorName,
    List<PrescriptionItemDto> Items,
    List<PrescriptionWarningDto>? Warnings = null);   // FR-410 advisory warnings captured at issue time

/// <summary>FR-410: one advisory warning. Care is NEVER blocked on a warning.</summary>
public record PrescriptionWarningDto(
    string Type,                  // "allergy" | "interaction"
    string Severity,              // e.g. "major" | "moderate" | "minor"
    string DrugA,
    string? DrugB,                // null for allergy warnings
    string Message);

// ---------- POST /api/v1/prescriptions/check (FR-410) ----------

public record PrescriptionCheckItemRequest(
    Guid? DrugId = null,          // canonical reference (preferred — resolved against the Pharmacy module's catalog)
    string? DrugName = null);     // free-name fallback for decision support before picking a catalog entry

public record PrescriptionCheckRequest(
    Guid PatientId,
    List<PrescriptionCheckItemRequest> Items,
    Guid? VisitId = null);

public record PrescriptionCheckResponse(
    Guid PatientId,
    List<PrescriptionWarningDto> Warnings,
    bool AllergyCheckAvailable,        // false when Dev 3's allergy API was unreachable
    bool InteractionCheckAvailable);   // false when the interaction rule set is degraded

// ---------- POST /api/v1/visits/{visitId}/prescriptions (FR-501, FR-502, FR-506, FR-508) ----------

public record CreateVisitPrescriptionItemRequest(
    Guid DrugId,
    string Dose,
    string Frequency,
    int DurationDays,
    int Quantity,
    string? Instructions = null,
    int? MaxRefills = null);      // defaults to the drug's refill limit (FR-506)

public record CreateVisitPrescriptionRequest(
    Guid? PatientId = null,       // optional integrity check — must match the visit's patient when sent
    List<CreateVisitPrescriptionItemRequest>? Items = null,
    string? Notes = null);

// ---------- POST /api/v1/prescriptions/{id}/cancel (FR-503, FR-507, FR-508) ----------

public record CancelPrescriptionRequest(string Reason);
