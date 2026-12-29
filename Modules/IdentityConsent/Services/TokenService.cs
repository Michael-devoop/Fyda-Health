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
    private const string TokenTypeClaim = "token_type";
    private const string AccessTokenType = "access";
    private readonly JwtOptions _options = options.Value;

    public IssuedToken CreateStaffToken(
        StaffUser user,
        StaffFacilityMembership membership,
        string facilityName,
        string facilityType) =>
        CreateStaffToken(user, membership, timeProvider.GetUtcNow(), facilityName, facilityType);

    /// <summary>
    /// Creates a staff access token at an explicit issued-at instant so a refresh grace-window
    /// replay can reconstruct the exact same access/refresh pair that was already issued.
    /// </summary>
    public IssuedToken CreateStaffToken(
        StaffUser user,
        StaffFacilityMembership membership,
        DateTimeOffset issuedAt,
        string facilityName,
        string facilityType)
    {
        return CreateToken(
            StaffClaims(user, membership, facilityName, facilityType).Append(new Claim(TokenTypeClaim, AccessTokenType)),
            issuedAt,
            TimeSpan.FromMinutes(_options.TokenLifetimeMinutes));
    }

    public IssuedToken CreatePatientToken(Guid patientId, string fullName)
    {
        return CreateToken(
        [
            new Claim(JwtRegisteredClaimNames.Sub, patientId.ToString()),
            new Claim(JwtRegisteredClaimNames.Name, fullName),
            new Claim("role", Shared.Authorization.AuthorizationRoles.Patient),
            new Claim(TokenTypeClaim, AccessTokenType)
        ], timeProvider.GetUtcNow(), TimeSpan.FromMinutes(_options.TokenLifetimeMinutes));
    }

    private static IEnumerable<Claim> StaffClaims(
        StaffUser user,
        StaffFacilityMembership membership,
        string facilityName,
        string facilityType)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Name, user.FullName),
            new("membership_id", membership.Id.ToString()),
            new("facility_id", membership.FacilityId.ToString()),
            new("facility_name", facilityName),
            new("facility_type", facilityType)
        };

        // Emit one role claim per role so JwtBearer's RoleClaimType sees every role and
        // RequireRole policies pass when any facility role matches. Infrastructural
        // multiple claims become a JSON array in the access token.
        foreach (var role in Shared.Authorization.AuthorizationRoles.NormalizeStaffRoles(membership.Roles))
        {
            claims.Add(new Claim("role", role));
        }

        return claims;
    }

    private IssuedToken CreateToken(IEnumerable<Claim> claims, DateTimeOffset now, TimeSpan lifetime)
    {
        var expiresAt = now.Add(lifetime);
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
