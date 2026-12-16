namespace FydaHealth.Api.Modules.Audit.Models;

public sealed class AuditAlert
{
    public Guid AlertId { get; init; } = Guid.NewGuid();
    public string Severity { get; set; } = "Medium";   // Low | Medium | High
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "Open";       // Open | Acknowledged | Resolved
    public Guid? RelatedEventId { get; set; }
    public Guid? PatientUserId { get; set; }
    public string? AssignedTo { get; set; }
    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAtUtc { get; set; }
    public DateTimeOffset? ResolvedAtUtc { get; set; }
    public string? ResolutionNote { get; set; }
}