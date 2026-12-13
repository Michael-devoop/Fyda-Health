using FydaHealth.Api.Models;

namespace FydaHealth.Api.DTOs;

public sealed class CreateEncounterRequest
{
    public Guid PatientId { get; set; }
    public string DoctorId { get; set; } = string.Empty;
    public string FacilityId { get; set; } = string.Empty;
}

public sealed class EncounterDto
{
    public Guid EncounterId { get; init; }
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
    public string AuthorId { get; set; } = string.Empty;
    public string FacilityId { get; set; } = string.Empty;
}

public sealed class ClinicalEntryDto
{
    public Guid EntryId { get; init; }
    public Guid EncounterId { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public string AuthorId { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public string PrevHash { get; init; } = string.Empty;
    public string Hash { get; init; } = string.Empty;
}

public sealed class CreateAddendumRequest
{
    public string Content { get; set; } = string.Empty;
    public string AuthorId { get; set; } = string.Empty;
    public string FacilityId { get; set; } = string.Empty;
}

public sealed class AddendumDto
{
    public Guid AddendumId { get; init; }
    public Guid TargetEntryId { get; init; }
    public string Content { get; init; } = string.Empty;
    public string AuthorId { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
}

public sealed class CreateLabOrderRequest
{
    public string DoctorId { get; set; } = string.Empty;
    public string Test { get; set; } = string.Empty;
}

public sealed class SubmitLabResultRequest
{
    public string TechnicianId { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string RefRange { get; set; } = string.Empty;
    public string? ReportUri { get; set; }
}

public sealed class LabOrderDto
{
    public Guid OrderId { get; init; }
    public Guid EncounterId { get; init; }
    public string DoctorId { get; init; } = string.Empty;
    public string Test { get; init; } = string.Empty;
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
    public string Hash { get; init; } = string.Empty;
    public DateTimeOffset RecordedAt { get; init; }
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
