namespace FydaHealth.Api.Modules.ClinicalRecords.Models;

public sealed record AuditLog
{
    public Guid AuditId { get; init; } = Guid.NewGuid();
    public string Actor { get; init; } = string.Empty;
    public string Action { get; init; } = string.Empty;
    public string Resource { get; init; } = string.Empty;
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    public string IP { get; init; } = string.Empty;
    public string Result { get; init; } = string.Empty;
    public string PrevHash { get; init; } = string.Empty;
    public string Hash { get; init; } = string.Empty;
    public long Sequence { get; init; }
}
