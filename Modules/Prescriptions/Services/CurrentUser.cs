using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// The staff/patient identity behind the current request, read from the JWT
/// (module-local copy — in the host app this contract is owned by the host's
/// Common/CurrentUser.cs and the module would consume that one instead).
/// </summary>
public interface ICurrentUser
{
    Guid UserId { get; }
    string Role { get; }
    string FullName { get; }
}

public sealed class HttpCurrentUser(IHttpContextAccessor http) : ICurrentUser
{
    private ClaimsPrincipal? Principal => http.HttpContext?.User;

    public Guid UserId =>
        Guid.TryParse(Find("sub") ?? Find(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

    public string Role => Find(ClaimTypes.Role) ?? Find("role") ?? "";

    public string FullName => Find("name") ?? "";

    private string? Find(string claimType) =>
        Principal?.FindFirst(claimType)?.Value is { Length: > 0 } value ? value : null;
}
