namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// v1 API permission names for the prescription/dispensing/schedule routes (role strings
/// must match the host's UserRole enum names). The Pharmacy module has its OWN copy of
/// its permissions — the two modules share nothing, not even this list.
/// </summary>
public static class PrescriptionPermissions
{
    // POST /api/v1/prescriptions/check, POST /api/v1/visits/{visitId}/prescriptions — Doctor
    public const string PrescriptionsWrite = "prescriptions.write";

    // GET /api/v1/prescriptions/{id}, GET /api/v1/patients/{id}/medications — Doctor, Pharmacist
    public const string PrescriptionsRead = "prescriptions.read";

    // POST /api/v1/prescriptions/{id}/cancel — Doctor
    public const string PrescriptionsCancel = "prescriptions.cancel";

    // GET /api/v1/patients/{id}/prescriptions?status=active — Pharmacist
    public const string WorklistRead = "pharmacy.prescriptions.read";

    // POST /api/v1/prescription-items/{itemId}/dispenses — Pharmacist
    public const string DispenseCreate = "pharmacy.dispense";

    // GET /api/v1/prescription-items/{itemId}/dispenses — Pharmacist, Doctor
    public const string DispenseRead = "pharmacy.dispense.read";

    // PUT /api/v1/prescription-items/{itemId}/schedule — Pharmacist, Doctor
    public const string ScheduleWrite = "pharmacy.schedule.write";
}
