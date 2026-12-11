namespace FaydHealth.Api.Modules.IdentityConsent.Models;

public class Patient
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string FaydaId { get; set; }
    public required string FullName { get; set; }
    public required DateOnly DateOfBirth { get; set; }
    public required string Sex { get; set; }
    public required string Phone { get; set; }
    public required string Region { get; set; }
}
