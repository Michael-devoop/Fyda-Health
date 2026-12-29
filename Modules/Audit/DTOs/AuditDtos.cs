namespace FydaHealth.Api.Modules.Audit.DTOs;

// Ingest request from Dev 4 (Prescriptions + Pharmacy AuditApiClient)
public sealed class IngestAuditEventRequest
{
    public Guid? ActorId { get; set; }
    public string? ActorRole { get; set; }
    public string Action { get; set; } = string.Empty;
    public Guid? PatientUserId { get; set; }
    public string? Detail { get; set; }
    public string? IpAddress { get; set; }
    public string? Source { get; set; }
    public DateTimeOffset? OccurredAtUtc { get; set; }
}

// Unified view returned by GET /api/v1/audit/events — merges Dev 1, 3, 4 streams
public sealed class AuditEventDto
{
    public Guid Id { get; init; }
    public DateTimeOffset OccurredAt { get; init; }
    public string Source { get; init; } = string.Empty;   // "identity-consent" | "clinical-records" | "prescriptions" | "pharmacy"
    public string Action { get; init; } = string.Empty;
    public string Outcome { get; init; } = string.Empty;
    public Guid? ActorId { get; init; }
    public string? ActorRole { get; init; }
    public Guid? PatientId { get; init; }
    public Guid? FacilityId { get; init; }
    public Guid? ConsentId { get; init; }
    public string? Details { get; init; }
    public string? IpAddress { get; init; }
}

public sealed class AuditQueryResultDto
{
    public IReadOnlyList<AuditEventDto> Items { get; init; } = [];
    public int TotalCount { get; init; }
}

public sealed class IntegrityCheckResultDto
{
    public bool ClinicalAuditChainValid { get; init; }
    public int ClinicalAuditCount { get; init; }
    public int IdentityAuditCount { get; init; }
    public int IngestedAuditCount { get; init; }
    public DateTimeOffset CheckedAtUtc { get; init; }
}

public sealed class AuditAlertDto
{
    public Guid AlertId { get; init; }
    public string Severity { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public Guid? RelatedEventId { get; init; }
    public Guid? PatientUserId { get; init; }
    public string? AssignedTo { get; init; }
    public DateTimeOffset CreatedAtUtc { get; init; }
    public DateTimeOffset? UpdatedAtUtc { get; init; }
    public DateTimeOffset? ResolvedAtUtc { get; init; }
    public string? ResolutionNote { get; init; }
}

public sealed class UpdateAlertRequest
{
    public string Status { get; set; } = string.Empty;  // Acknowledged | Resolved
    public string? AssignedTo { get; set; }
    public string? ResolutionNote { get; set; }
}

public sealed class CreateAuditExportRequest
{
    public DateTimeOffset? FromUtc { get; set; }
    public DateTimeOffset? ToUtc { get; set; }
    public string? Source { get; set; }
    public string? Action { get; set; }
}

public sealed class AuditExportDto
{
    public Guid ExportId { get; init; }
    public string Status { get; init; } = "Pending";
    public string? DownloadUrl { get; init; }
    public int EventCount { get; init; }
    public DateTimeOffset RequestedAtUtc { get; init; }
}