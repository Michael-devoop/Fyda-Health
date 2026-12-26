namespace FydaHealth.Api.Modules.Audit.Models;

/// <summary>
/// Persisted metadata for a requested audit export in audit.audit_exports.
/// </summary>
public sealed class AuditExportRecord
{
    public Guid ExportId { get; init; } = Guid.NewGuid();
    public string Status { get; set; } = "Pending";
    public string? DownloadUrl { get; set; }
    public int EventCount { get; set; }
    public DateTimeOffset RequestedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
