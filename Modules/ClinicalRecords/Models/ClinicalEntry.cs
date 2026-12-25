namespace FydaHealth.Api.Modules.ClinicalRecords.Models;

public sealed record ClinicalEntry
{
    public Guid EntryId { get; init; } = Guid.NewGuid();
    public Guid EncounterId { get; init; }
    public Guid VisitId => EncounterId;
    public string Type { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public string DiagnosisCode { get; init; } = string.Empty;
    public string DiagnosisDescription { get; init; } = string.Empty;
    public string[] Allergies { get; init; } = [];
    public string[] Procedures { get; init; } = [];
    public string AuthorId { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public string PrevHash { get; init; } = string.Empty;
    public string Hash { get; init; } = string.Empty;
    public long Sequence { get; init; }
}
