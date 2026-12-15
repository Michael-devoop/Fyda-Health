namespace FydaHealth.Api.Modules.ClinicalRecords.Models;

/// <summary>Lab/image attachment for a visit (FR-409). Content is stored once, hashed,
/// and never changed; there is intentionally no update or delete operation.</summary>
public sealed record VisitAttachment
{
    public Guid AttachmentId { get; init; } = Guid.NewGuid();
    public Guid VisitId { get; init; }
    public Guid EncounterId => VisitId;
    public string FileName { get; init; } = string.Empty;
    public string ContentType { get; init; } = "application/octet-stream";
    public long SizeBytes { get; init; }
    public string Sha256 { get; init; } = string.Empty;
    public string UploadedBy { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
    public DateTimeOffset UploadedAt { get; init; } = DateTimeOffset.UtcNow;
    public byte[] Content { get; init; } = [];
}
