namespace FaydaHealth.Pharmacy.Services;

/// <summary>
/// v1 API permission names for the drug routes (role strings must match the host's
/// UserRole enum names). The Prescription module has its OWN copy of its permissions —
/// the two modules share nothing, not even this list.
/// </summary>
public static class PharmacyPermissions
{
    // GET /api/v1/drugs (and the internal GET /api/v1/drugs/{id} ingest) — Doctor, Pharmacist, Super admin
    public const string DrugsRead = "drugs.read";

    // POST/PUT /api/v1/drugs, POST /api/v1/drugs/{id}/recall, GET /api/v1/drugs/{id}/versions — Super admin
    public const string DrugsManage = "drugs.manage";

    // Internal ingest: stock-issue / stock-release — Pharmacist, Super admin (called by the Prescription module)
    public const string DrugsStock = "drugs.stock";
}
