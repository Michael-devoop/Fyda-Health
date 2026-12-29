using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.Laboratory.Models;

namespace FydaHealth.Api.Modules.ClinicalRecords.DTOs;

public sealed class CreateEncounterRequest
{
    public Guid PatientId { get; set; }
    public string DoctorId { get; set; } = string.Empty;
    public string FacilityId { get; set; } = string.Empty;
}

public sealed class EncounterDto
{
    public Guid EncounterId { get; init; }
    public Guid VisitId => EncounterId;
    public Guid PatientId { get; init; }
    public string DoctorId { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
    public EncounterStatus Status { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

public sealed class CreateClinicalEntryRequest
{
    public string Type { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? DiagnosisCode { get; set; }
    public string? DiagnosisDescription { get; set; }
    public List<string>? Allergies { get; set; }
    public List<string>? Procedures { get; set; }
    public string AuthorId { get; set; } = string.Empty;
    public string FacilityId { get; set; } = string.Empty;
    // Explicit patient-consent assertion from the caller (Dev 1 check lands later):
    // true grants for this request, false refuses; null means "not asserted".
    public bool? ConsentGranted { get; set; }
}

public sealed class ClinicalEntryDto
{
    public Guid EntryId { get; init; }
    public Guid EncounterId { get; init; }
    public Guid VisitId => EncounterId;
    public string Type { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public string DiagnosisCode { get; init; } = string.Empty;
    public string DiagnosisDescription { get; init; } = string.Empty;
    public IReadOnlyList<string> Allergies { get; init; } = [];
    public IReadOnlyList<string> Procedures { get; init; } = [];
    public string AuthorId { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public string PrevHash { get; init; } = string.Empty;
    public string Hash { get; init; } = string.Empty;
}

public sealed class CreateAddendumRequest
{
    public string Content { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string AuthorId { get; set; } = string.Empty;
    public string FacilityId { get; set; } = string.Empty;
    public bool? ConsentGranted { get; set; }
}

public sealed class AddendumDto
{
    public Guid AddendumId { get; init; }
    public Guid TargetEntryId { get; init; }
    public string Content { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public string AuthorId { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
}

public sealed class CreateLabOrderRequest
{
    public string DoctorId { get; set; } = string.Empty;
    public string Test { get; set; } = string.Empty;
    public string? TestCode { get; set; }
    public string? Priority { get; set; }
    public bool? ConsentGranted { get; set; }
}

public sealed class SubmitLabResultRequest
{
    public string TechnicianId { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string RefRange { get; set; } = string.Empty;
    public string? ReportUri { get; set; }
    public bool? ConsentGranted { get; set; }
}

public sealed class CreateLabResultCorrectionRequest
{
    public string TechnicianId { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string RefRange { get; set; } = string.Empty;
    public string? ReportUri { get; set; }
    public string? Reason { get; set; }
    public bool? ConsentGranted { get; set; }
}

public sealed class LabOrderDto
{
    public Guid OrderId { get; init; }
    public Guid EncounterId { get; init; }
    public Guid VisitId => EncounterId;
    public string DoctorId { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
    public string Test { get; init; } = string.Empty;
    public string TestCode { get; init; } = string.Empty;
    public string Priority { get; init; } = "Routine";
    public LabOrderStatus Status { get; init; }
    public DateTimeOffset OrderedAt { get; init; }
}

public sealed class LabResultDto
{
    public Guid LabId { get; init; }
    public Guid OrderId { get; init; }
    public Guid EncounterId { get; init; }
    public string DoctorId { get; init; } = string.Empty;
    public string TechnicianId { get; init; } = string.Empty;
    public string Test { get; init; } = string.Empty;
    public string Value { get; init; } = string.Empty;
    public string Unit { get; init; } = string.Empty;
    public string RefRange { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? ReportUri { get; init; }
    public Guid? CorrectionOfResultId { get; init; }
    public string CorrectionReason { get; init; } = string.Empty;
    public bool IsSuperseded { get; init; }
    public string Hash { get; init; } = string.Empty;
    public DateTimeOffset RecordedAt { get; init; }
}

public sealed class AttachmentDto
{
    public Guid AttachmentId { get; init; }
    public Guid VisitId { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string ContentType { get; init; } = string.Empty;
    public long SizeBytes { get; init; }
    public string Sha256 { get; init; } = string.Empty;
    public string UploadedBy { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
    public DateTimeOffset UploadedAt { get; init; }
}

public sealed class PatientHistoryItemDto
{
    public string RecordType { get; init; } = string.Empty;
    public Guid RecordId { get; init; }
    public Guid VisitId { get; init; }
    public string FacilityId { get; init; } = string.Empty;
    public string AuthorId { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public object? Record { get; init; }
}

public sealed class AuditLogDto
{
    public Guid AuditId { get; init; }
    public string Actor { get; init; } = string.Empty;
    public string Action { get; init; } = string.Empty;
    public string Resource { get; init; } = string.Empty;
    public DateTimeOffset Timestamp { get; init; }
    public string IP { get; init; } = string.Empty;
    public string Result { get; init; } = string.Empty;
    public string PrevHash { get; init; } = string.Empty;
    public string Hash { get; init; } = string.Empty;
}

public sealed class FhirObservationDto
{
    public string Kind { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string Display { get; init; } = string.Empty;
    public decimal? Value { get; init; }
    public string? TextValue { get; init; }
    public string Unit { get; init; } = string.Empty;
    public string ReferenceRange { get; init; } = string.Empty;
    public Guid VisitId { get; init; }
    public string Status { get; init; } = "final";
    public DateTimeOffset EffectiveAt { get; init; }
}

public sealed class FhirMedicationRequestDto
{
    public Guid PrescriptionId { get; init; }
    public Guid ItemId { get; init; }
    public Guid PatientId { get; init; }
    public Guid VisitId { get; init; }
    public Guid DoctorId { get; init; }
    public string DrugName { get; init; } = string.Empty;
    public string Strength { get; init; } = string.Empty;
    public string Dose { get; init; } = string.Empty;
    public string Frequency { get; init; } = string.Empty;
    public int DurationDays { get; init; }
    public int Quantity { get; init; }
    public string? Instructions { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime IssuedAt { get; init; }
}

public sealed class FhirMedicationDispenseDto
{
    public Guid DispensationItemId { get; init; }
    public Guid PrescriptionId { get; init; }
    public Guid PrescriptionItemId { get; init; }
    public Guid PatientId { get; init; }
    public Guid VisitId { get; init; }
    public string DrugName { get; init; } = string.Empty;
    public string Strength { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public string BatchNumber { get; init; } = string.Empty;
    public bool IsSubstitution { get; init; }
    public Guid PharmacistId { get; init; }
    public DateTime DispensedAt { get; init; }
    public string PrescriptionStatus { get; init; } = string.Empty;
}

public sealed class RecordSearchResultDto
{
    public string RecordType { get; init; } = string.Empty;
    public Guid RecordId { get; init; }
    public Guid EncounterId { get; init; }
    public string FacilityId { get; init; } = string.Empty;
    public string AuthorId { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public object? Record { get; init; }
}
