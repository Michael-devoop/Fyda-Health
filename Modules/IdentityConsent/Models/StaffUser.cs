namespace FaydHealth.Api.Modules.IdentityConsent.Models;

public sealed class StaffUser
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string FullName { get; init; }
    public required string PhoneNumber { get; init; }
    public required string PasswordHash { get; set; }
    public required string Role { get; init; }
    public required Guid FacilityId { get; init; }
    public bool IsActive { get; init; } = true;
}
