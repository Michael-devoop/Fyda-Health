namespace FydaHealth.Api.Modules.PatientPortal.DTOs;

public sealed class PortalProfileDto
{
    public Guid PatientId { get; init; }
    public string FaydaId { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public DateOnly DateOfBirth { get; init; }
    public string Sex { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public string Region { get; init; } = string.Empty;
}

public sealed class UpdateContactRequest
{
    public string NewPhone { get; set; } = string.Empty;
}

public sealed class RequestContactVerifyRequest
{
    public string NewPhone { get; set; } = string.Empty;
}

public sealed class RequestContactVerifyResponse
{
    public Guid ChallengeId { get; init; }
    public DateTimeOffset ExpiresAtUtc { get; init; }
}

public sealed class ConfirmContactVerifyRequest
{
    public Guid ChallengeId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NewPhone { get; set; } = string.Empty;
}

public sealed class PortalPreferencesDto
{
    public string Language { get; init; } = "en";
    public bool SmsNotifications { get; init; }
    public bool EmailNotifications { get; init; }
    public bool InAppNotifications { get; init; }
    public string? Timezone { get; init; }
    public DateTimeOffset UpdatedAtUtc { get; init; }
}

public sealed class UpdatePreferencesRequest
{
    public string? Language { get; set; }
    public bool? SmsNotifications { get; set; }
    public bool? EmailNotifications { get; set; }
    public bool? InAppNotifications { get; set; }
    public string? Timezone { get; set; }
}

public sealed class RegisterDeviceRequest
{
    public string DeviceToken { get; set; } = string.Empty;
    public string Platform { get; set; } = "unknown";
    public string? Label { get; set; }
}

public sealed class DeviceDto
{
    public Guid DeviceId { get; init; }
    public string Platform { get; init; } = string.Empty;
    public string? Label { get; init; }
    public DateTimeOffset RegisteredAtUtc { get; init; }
}

public sealed class PortalTimelineItemDto
{
    public Guid VisitId { get; init; }
    public string FacilityId { get; init; } = string.Empty;
    public string DoctorId { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;      // Open | InQueue | AwaitingDoctor | Closed
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? RoutedAt { get; init; }
    public DateTimeOffset? SealedAt { get; init; }
}

public sealed class PortalVisitVitalsDto
{
    public Guid VitalsId { get; init; }
    public decimal? WeightKg { get; init; }
    public decimal? HeightCm { get; init; }
    public int? SystolicMmHg { get; init; }
    public int? DiastolicMmHg { get; init; }
    public decimal? TemperatureC { get; init; }
    public int? PulseBpm { get; init; }
    public decimal? OxygenSaturationPct { get; init; }
    public DateTimeOffset RecordedAt { get; init; }
}

public sealed class PortalClinicalEntryDto
{
    public Guid EntryId { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public string DiagnosisCode { get; init; } = string.Empty;
    public string DiagnosisDescription { get; init; } = string.Empty;
    public IReadOnlyList<string> Allergies { get; init; } = [];
    public IReadOnlyList<string> Procedures { get; init; } = [];
    public string AuthorId { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
}

public sealed class PortalVisitDetailDto
{
    public Guid VisitId { get; init; }
    public Guid PatientId { get; init; }
    public string FacilityId { get; init; } = string.Empty;
    public string DoctorId { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? RoutedAt { get; init; }
    public DateTimeOffset? SealedAt { get; init; }
    public IReadOnlyList<PortalVisitVitalsDto> Vitals { get; init; } = [];
    public IReadOnlyList<PortalClinicalEntryDto> Entries { get; init; } = [];
}

public sealed class PortalAccessLogDto
{
    public Guid Id { get; init; }
    public DateTimeOffset OccurredAt { get; init; }
    public string Action { get; init; } = string.Empty;
    public string Outcome { get; init; } = string.Empty;
    public Guid? ActorId { get; init; }
    public string? ActorRole { get; init; }
    public Guid? FacilityId { get; init; }
    public Guid? ConsentId { get; init; }
    public string? Details { get; init; }
}

// ---- Prescriptions + Schedule + Summary ----

public sealed class PortalPrescriptionItemDto
{
    public Guid ItemId { get; init; }
    public string DrugName { get; init; } = string.Empty;
    public string Strength { get; init; } = string.Empty;
    public string Form { get; init; } = string.Empty;
    public string Dose { get; init; } = string.Empty;
    public string Frequency { get; init; } = string.Empty;
    public int DurationDays { get; init; }
    public int Quantity { get; init; }
    public int DispensedQuantity { get; init; }
    public int RemainingQuantity { get; init; }
    public string? Instructions { get; init; }
}

public sealed class PortalPrescriptionDto
{
    public Guid PrescriptionId { get; init; }
    public Guid VisitId { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime IssuedAtUtc { get; init; }
    public DateTime ExpiresAtUtc { get; init; }
    public DateTime? CompletedAtUtc { get; init; }
    public DateTime? CancelledAtUtc { get; init; }
    public string? DoctorName { get; init; }
    public string? FacilityId { get; init; }
    public string? Notes { get; init; }
    public IReadOnlyList<PortalPrescriptionItemDto> Items { get; init; } = [];
}

public sealed class PortalScheduleDto
{
    public Guid Id { get; init; }
    public Guid PrescriptionItemId { get; init; }
    public Guid PrescriptionId { get; init; }
    public string DrugName { get; init; } = string.Empty;
    public string Strength { get; init; } = string.Empty;
    public string PrescribedDose { get; init; } = string.Empty;
    public int TimesPerDay { get; init; }
    public int GapHours { get; init; }
    public int DurationDays { get; init; }
    public DateTime StartDateUtc { get; init; }
    public DateTime EndDateUtc { get; init; }
    public string FoodInstructions { get; init; } = string.Empty;
    public string? Notes { get; init; }
    public bool IsActive { get; init; }
}

public sealed class PortalSummaryDto
{
    public Guid PatientId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public DateOnly DateOfBirth { get; init; }
    public string Sex { get; init; } = string.Empty;
    public int VisitCount { get; init; }
    public int PrescriptionCount { get; init; }
    public int ActiveScheduleCount { get; init; }
    public DateTimeOffset GeneratedAtUtc { get; init; }
    public string Content { get; init; } = string.Empty;   // human-readable text summary
}