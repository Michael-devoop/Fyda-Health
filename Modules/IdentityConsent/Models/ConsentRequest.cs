using FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;
using FaydHealth.Api.Shared.Authorization.Consent;

namespace FaydHealth.Api.Modules.IdentityConsent.Models;

public sealed record ConsentRequest(
    Guid Id,
    Guid StaffId,
    Guid FacilityId,
    ConsentScope Scope,
    string Purpose,
    DateTimeOffset ExpiresAt,
    string State,
    string Nonce,
    ConsentRequestStatus Status,
    FaydaIdentity? Identity = null,
    string? ApprovalTokenHash = null,
    DateTimeOffset? ApprovalExpiresAt = null,
    Guid? PatientId = null,
    Guid? OtpChallengeId = null,
    bool Standing = false);
