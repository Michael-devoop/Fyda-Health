using System.ComponentModel.DataAnnotations.Schema;
using FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;
using FaydHealth.Api.Shared.Authorization.Consent;

namespace FaydHealth.Api.Modules.IdentityConsent.Models;

public sealed class ConsentRequest
{
    public Guid Id { get; set; }
    public Guid StaffId { get; set; }
    public Guid FacilityId { get; set; }
    public ConsentScope Scope { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public string State { get; set; } = string.Empty;
    public string Nonce { get; set; } = string.Empty;
    public ConsentRequestStatus Status { get; set; }

    public string? IdentitySubject { get; set; }
    public string? IdentityFullName { get; set; }
    public string? IdentityPhone { get; set; }

    [NotMapped]
    public FaydaIdentity? Identity
    {
        get => IdentitySubject is null
            ? null
            : new FaydaIdentity(IdentitySubject, IdentityFullName ?? string.Empty, IdentityPhone);
        set
        {
            IdentitySubject = value?.Subject;
            IdentityFullName = value?.FullName;
            IdentityPhone = value?.Phone;
        }
    }

    public string? ApprovalTokenHash { get; set; }
    public DateTimeOffset? ApprovalExpiresAt { get; set; }
    public Guid? PatientId { get; set; }
    public Guid? OtpChallengeId { get; set; }
    public bool Standing { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
