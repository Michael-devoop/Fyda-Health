using FaydHealth.Api.Modules.IdentityConsent.Models;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public interface ITokenService
{
    IssuedToken CreateStaffToken(StaffUser user);
    IssuedToken CreatePatientToken(Guid patientId, string fullName);
}

public sealed record IssuedToken(string AccessToken, DateTimeOffset ExpiresAt);
