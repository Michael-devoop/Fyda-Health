using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FaydHealth.Api.Configuration;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public sealed class TokenService(
    IOptions<JwtOptions> options,
    TimeProvider timeProvider) : ITokenService
{
    private readonly JwtOptions _options = options.Value;

    public IssuedToken CreateStaffToken(StaffUser user)
    {
        return CreateToken(
        [
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Name, user.FullName),
            new Claim("role", user.Role),
            new Claim("facility_id", user.FacilityId.ToString())
        ]);
    }

    public IssuedToken CreatePatientToken(Guid patientId, string fullName)
    {
        return CreateToken(
        [
            new Claim(JwtRegisteredClaimNames.Sub, patientId.ToString()),
            new Claim(JwtRegisteredClaimNames.Name, fullName),
            new Claim("role", Shared.Authorization.AuthorizationRoles.Patient)
        ]);
    }

    private IssuedToken CreateToken(IEnumerable<Claim> claims)
    {
        var now = timeProvider.GetUtcNow();
        var expiresAt = now.AddMinutes(_options.TokenLifetimeMinutes);
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey)),
            SecurityAlgorithms.HmacSha256);

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = credentials
        };

        var handler = new JwtSecurityTokenHandler();
        var token = handler.CreateToken(descriptor);
        return new IssuedToken(handler.WriteToken(token), expiresAt);
    }
}
