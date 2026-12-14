namespace FaydHealth.Api.Shared.Authorization;

public static class AuthorizationPolicies
{
    public const string Staff = "Staff";
    public const string Patient = "Patient";
}

public static class AuthorizationRoles
{
    public const string Patient = "Patient";
    public const string Doctor = "Doctor";
    public const string Nurse = "Nurse";
    public const string LabTechnician = "LabTechnician";
    public const string Pharmacist = "Pharmacist";
    public const string FacilityAdmin = "FacilityAdmin";
    public const string Admin = "Admin";

    public static readonly string[] Staff =
    [
        Doctor,
        Nurse,
        LabTechnician,
        Pharmacist,
        FacilityAdmin,
        Admin
    ];
}
