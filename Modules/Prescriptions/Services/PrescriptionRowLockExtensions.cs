using FaydaHealth.Prescriptions.Models;
using Microsoft.EntityFrameworkCore;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// Row-level lock helper for state-changing operations on a prescription. All writers
/// (dispense, cancel, schedule PUT, expiry sweeper) lock the prescription row first so
/// concurrent writes serialize on one row and cannot lose counters/status updates.
/// Must be called inside a database transaction; the lock is held until commit/rollback.
/// </summary>
internal static class PrescriptionRowLockExtensions
{
    public static Task<Prescription?> LockPrescriptionAsync(
        this PrescriptionDbContext db, Guid prescriptionId, CancellationToken ct = default) =>
        db.Prescriptions
            .FromSqlInterpolated(
                $"SELECT * FROM prescriptions.prescriptions WHERE id = {prescriptionId} FOR UPDATE")
            .FirstOrDefaultAsync(ct);
}
