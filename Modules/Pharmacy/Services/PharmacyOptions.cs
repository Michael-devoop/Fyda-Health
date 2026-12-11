namespace FaydaHealth.Pharmacy.Services;

/// <summary>Strongly-typed pharmacy settings, bound from the "Pharmacy" config section.</summary>
public class PharmacyOptions
{
    public const string Section = "Pharmacy";
}

/// <summary>
/// Base addresses of the OTHER modules' APIs this module consumes. The Pharmacy module
/// is a pure catalog: its only peer is Dev 5's audit ingest. (The Prescription module's
/// client set is its own private copy and is larger.)
/// </summary>
public class PharmacyServiceClientsOptions
{
    public const string Section = "Pharmacy:ServiceClients";

    public string AuditBaseUrl { get; set; } = "http://localhost:5000";
    public int TimeoutSeconds { get; set; } = 10;
}
