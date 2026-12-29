using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Shared.Authorization.Consent;

namespace FaydHealth.Api.Modules.IdentityConsent.DTOs;

public sealed class ConsentGrantResponseDTO
{
    public required Guid Id { get; init; }
    public required Guid FacilityId { get; init; }
    public required ConsentScope Scope { get; init; }
    public required string Purpose { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
    public required ConsentStatus Status { get; init; }
    public required bool IsStanding { get; init; }
    public required bool IsEmergency { get; init; }

    public static ConsentGrantResponseDTO FromGrant(ConsentGrant grant, DateTimeOffset now) => new()
    {
        Id = grant.Id,
        FacilityId = grant.FacilityId,
        Scope = grant.Scope,
        Purpose = grant.Purpose,
        ExpiresAt = grant.ExpiresAt,
        Status = grant.Status == ConsentStatus.Active && grant.ExpiresAt <= now
            ? ConsentStatus.Expired
            : grant.Status,
        IsStanding = grant.IsStanding,
        IsEmergency = grant.IsEmergency
    };
}
