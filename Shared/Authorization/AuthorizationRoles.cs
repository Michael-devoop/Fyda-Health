namespace FaydHealth.Api.Shared.Authorization;

public static class AuthorizationPolicies
{
    public const string Staff = "Staff";
    public const string Patient = "Patient";
}

public static class AuthorizationRoles
{
    public const string Patient = "Patient";
    public const string Receptionist = "Receptionist";
    public const string Doctor = "Doctor";
    public const string Nurse = "Nurse";
    public const string LabTechnician = "LabTechnician";
    public const string Pharmacist = "Pharmacist";
    public const string FacilityAdmin = "FacilityAdmin";
    public const string Admin = "Admin";

    public static readonly string[] Staff =
    [
        Receptionist,
        Doctor,
        Nurse,
        LabTechnician,
        Pharmacist,
        FacilityAdmin,
        Admin
    ];

    public static bool IsStaffRole(string? role) =>
        role is not null && Staff.Contains(role, StringComparer.Ordinal);

    /// <summary>
    /// Returns only the canonical staff roles in the canonical order. Patient and unknown
    /// roles are never included in staff token/session snapshots.
    /// </summary>
    public static string[] NormalizeStaffRoles(IEnumerable<string>? roles)
    {
        if (roles is null)
        {
            return [];
        }

        var present = roles
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => role.Trim())
            .Where(IsStaffRole)
            .ToHashSet(StringComparer.Ordinal);
        return Staff.Where(present.Contains).ToArray();
    }

    public static string FormatRoleSnapshot(IEnumerable<string>? roles) =>
        string.Join(',', NormalizeStaffRoles(roles));
}
