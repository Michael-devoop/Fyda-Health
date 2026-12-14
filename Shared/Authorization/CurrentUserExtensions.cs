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
}
