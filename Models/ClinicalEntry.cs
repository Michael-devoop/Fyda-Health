namespace FydaHealth.Api.Models;

public sealed record ClinicalEntry
{
    public Guid EntryId { get; init; } = Guid.NewGuid();
    public Guid EncounterId { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public string AuthorId { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public string PrevHash { get; init; } = string.Empty;
    public string Hash { get; init; } = string.Empty;
}
