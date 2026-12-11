namespace FaydaHealth.Prescriptions.Models;

/// <summary>
/// Prescription lifecycle — FR-503: Open, Partially dispensed, Completed, Cancelled.
/// Rule 2 + FR-507: only Open and PartiallyDispensed can be dispensed; Completed and
/// Cancelled are terminal. A prescription past its ExpiresAtUtc is auto-cancelled by
/// the expiry sweeper (status change audited, FR-606) so the four statuses stay truthful.
/// </summary>
public enum PrescriptionStatus
{
    Open = 0,
    PartiallyDispensed = 1,
    Completed = 2,
    Cancelled = 3
}
