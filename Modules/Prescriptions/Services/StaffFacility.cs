using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// Reads the staff member's facility claim from the token (rule: "check role, facility and
/// patient consent"). Module-local so the host's contracts do not have to change; add the
/// claim to the token, or swap the implementation, when facility routing goes live.
/// </summary>
public interface IFacilityResolver
{
    Guid? GetCurrentFacilityId();
}

public class StaffFacilityResolver(IHttpContextAccessor http) : IFacilityResolver
{
    public Guid? GetCurrentFacilityId()
    {
        var user = http.HttpContext?.User;
        if (user is null) return null;

        foreach (var claimType in new[] { "facility_id", "facilityId", "facility" })
        {
            var value = user.FindFirst(claimType)?.Value;
            if (Guid.TryParse(value, out var id)) return id;
        }
        return null;
    }
}
