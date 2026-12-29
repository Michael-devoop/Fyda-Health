using System.Security.Claims;

namespace FaydHealth.Api.Shared.Authorization;

public static class CurrentUserExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue("sub"), out var id) ? id : null;

    public static Guid? GetFacilityId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue("facility_id"), out var id) ? id : null;

    public static string? GetRole(this ClaimsPrincipal principal) =>
        principal.FindFirstValue("role");

    public static IReadOnlyList<string> GetRoles(this ClaimsPrincipal principal)
    {
        var values = principal.FindAll("role")
            .Concat(principal.FindAll(ClaimTypes.Role))
            .Select(claim => claim.Value)
            .SelectMany(value => value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(value => value.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        return values;
    }
}
