namespace FaydHealth.Api.Modules.IdentityConsent.Models;

public class Patient
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string FaydaId { get; set; }
    /// <summary>Digits-only copy of FaydaId, used for indexed exact lookups.</summary>
    public string NormalizedFaydaId { get; set; } = string.Empty;
    public required string FullName { get; set; }
    public required DateOnly DateOfBirth { get; set; }
    public required string Sex { get; set; }
    public required string Phone { get; set; }
    public required string Region { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
