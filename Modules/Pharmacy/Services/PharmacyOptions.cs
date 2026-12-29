namespace FaydaHealth.Pharmacy.Services;

/// <summary>Strongly-typed pharmacy settings, bound from the "Pharmacy" config section.</summary>
public class PharmacyOptions
{
    public const string Section = "Pharmacy";
}

/// <summary>
/// Base addresses for the optional out-of-process HTTP peer client. The single-host
/// deployment wires the in-process audit adapter instead (Program.cs) and does not depend
/// on this URL; the HTTP client remains available for splitting the module out.
/// </summary>
public class PharmacyServiceClientsOptions
{
    public const string Section = "Pharmacy:ServiceClients";

    public string AuditBaseUrl { get; set; } = "http://localhost:5000";
    public int TimeoutSeconds { get; set; } = 10;
}
