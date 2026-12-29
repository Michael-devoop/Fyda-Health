namespace FydaHealth.Api.Modules.ClinicalRecords.Models;

public sealed record Addendum
{
    public Guid AddendumId { get; init; } = Guid.NewGuid();
    public Guid TargetEntryId { get; init; }
    public string Content { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public string AuthorId { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
