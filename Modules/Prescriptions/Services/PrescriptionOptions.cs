namespace FaydaHealth.Prescriptions.Services;

/// <summary>Strongly-typed prescription settings, bound from the "Prescription" config section.</summary>
public class PrescriptionOptions
{
    public const string Section = "Prescription";

    /// <summary>Default prescription validity window (Expiry = issued + N days).</summary>
    public int DefaultPrescriptionDays { get; set; } = 30;

    /// <summary>Maximum drug lines per prescription (shape guard, FR-501).</summary>
    public int MaxItemsPerPrescription { get; set; } = 10;
}

/// <summary>
/// Base addresses of the OTHER modules' APIs that this module consumes. The two modules
/// talk to each other ONLY through REST: the Prescription module reads drug data and
/// moves stock through the PHARMACY MODULE's internal ingest endpoints (DrugsBaseUrl) —
/// it never touches the pharmacy tables.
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

/// <summary>
/// Standalone-demo switches: replace each peer API client with an in-process fake so the
/// module runs WITHOUT Dev 1/3/5 (and, for Drugs, without the Pharmacy module). Every
/// flag defaults to true except Drugs — drug data and stock are the Pharmacy module's
/// domain, so by default they flow over HTTP from http://localhost:5101. Set
/// PeerStubs:Drugs=true to demo this module completely alone (a small in-memory fake
/// catalog is used). Allergies seeds the visit-stub's allergy history (FR-410 demo).
/// </summary>
public class PeerStubsOptions
{
    public const string Section = "PeerStubs";

    public bool Consent { get; set; } = true;
    public bool Visits { get; set; } = true;
    public bool Audit { get; set; } = true;
    public bool Notifications { get; set; } = true;
    public bool Drugs { get; set; } = false;
    public List<string> Allergies { get; set; } = ["Penicillin"];
}
