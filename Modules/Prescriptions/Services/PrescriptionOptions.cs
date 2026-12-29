namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// Strongly-typed prescription settings, bound from the "Prescription" config section.
/// </summary>
public class PrescriptionOptions
{
    public const string Section = "Prescription";

    /// <summary>Default prescription validity window (Expiry = issued + N days).</summary>
    public int DefaultPrescriptionDays { get; set; } = 30;

    /// <summary>Maximum drug lines per prescription (shape guard, FR-501).</summary>
    public int MaxItemsPerPrescription { get; set; } = 10;
}

/// <summary>
/// Base addresses for the optional out-of-process HTTP peer clients. The single-host
/// deployment wires in-process adapters instead (Program.cs) and does not depend on these
/// URLs; the HTTP clients remain available for splitting a module into its own service.
/// </summary>
public class PrescriptionServiceClientsOptions
{
    public const string Section = "Prescription:ServiceClients";

    public string ConsentBaseUrl { get; set; } = "http://localhost:5000";        // Dev 1 — consent checks
    public string VisitsBaseUrl { get; set; } = "http://localhost:5000";         // Dev 3 — visits + allergies
    public string AuditBaseUrl { get; set; } = "http://localhost:5000";          // Dev 5 — audit ingest
    public string NotificationsBaseUrl { get; set; } = "http://localhost:5000";  // Dev 5 — notifications
    public string DrugsBaseUrl { get; set; } = "http://localhost:5101";          // PHARMACY MODULE — catalog + stock
    public int TimeoutSeconds { get; set; } = 10;

    /// <summary>
    /// Privacy default: if the consent API cannot be reached, DENY patient-scoped reads
    /// (fail closed). Only loosen after an explicit risk decision.
    /// </summary>
    public bool ConsentFailClosed { get; set; } = true;
}
