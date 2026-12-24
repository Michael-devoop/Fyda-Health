using System.Text.Json;
using FaydaHealth.Prescriptions.Services;
using FaydaHealth.Prescriptions.Models;
using FaydaHealth.Prescriptions.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// RULE 2 + FR-602/FR-603/FR-604/FR-607/FR-608 — the dispensing engine.
/// v1 contract: dispensing happens PER PRESCRIPTION ITEM (POST /prescription-items/{itemId}/dispenses).
///
/// Status-code matrix for the route:
///   unknown item                    → 404
///   consent missing                 → 403
///   Completed / Cancelled           → 409 (FR-507)
///   past expiry                     → auto-cancelled first (status change audited, FR-606), then 409
///   expired/recalled drug           → 409 (FR-608) — unless an Active substitute is supplied (FR-607)
///   over-dispense                   → 409
///   insufficient stock              → 409 (decided by the PHARMACY MODULE's stock-issue), nothing mutated
///
/// Stock belongs to the Pharmacy module: the authoritative decrement is its
/// POST /api/v1/drugs/{id}/stock-issue. Order of operations (a two-service saga — the
/// original single SaveChanges transaction spans two modules now):
///   1. all reads and checks happen LOCALLY (nothing mutated);
///   2. stock-issue moves the stock in the pharmacy module (refusal → 409, nothing lost);
///   3. the local dispensation write happens; if OUR save fails the issued units are
///      given back via stock-release (compensation) so no stock drifts between modules.
///
/// Every dispense writes an immutable Dispensation + DispensationItem (quantity, batch,
/// pharmacist, drug snapshot, time — FR-602) and moves ONLY the item counter and the
/// prescription status (PartiallyDispensed keeps the rest open — FR-603; Completed when
/// fully dispensed — FR-604). There is no update or delete path.
/// </summary>
public interface IDispensingService
{
    Task<DispenseRecordDto> DispenseAsync(Guid prescriptionItemId, DispenseItemBody? body, string ip);
    Task<List<DispenseRecordDto>> ForItemAsync(Guid prescriptionItemId, string ip);
}

public class DispensingService(
    PrescriptionDbContext db,
    IConsentApiClient consents,
    IDrugApiClient drugs,
    IAuditApiClient audit,
    INotificationApiClient notifications,
    IHubPusher hub,
    ICurrentUser me,
    IFacilityResolver facility) : IDispensingService
{
    public async Task<DispenseRecordDto> DispenseAsync(Guid prescriptionItemId, DispenseItemBody? body, string ip)
    {
        ValidateBody(body);

        // 1. Resolve the item's prescription for the consent check (read-only), then lock
        //    the prescription row for the whole state change. Concurrent dispense/cancel/
        //    schedule requests for the same prescription wait here, so counters and status
        //    cannot be overwritten by a stale read.
        var itemRef = await db.PrescriptionItems
            .AsNoTracking()
            .Where(i => i.Id == prescriptionItemId)
            .Select(i => new { i.PrescriptionId })
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException("PrescriptionItem");

        var patientId = await db.Prescriptions
            .AsNoTracking()
            .Where(p => p.Id == itemRef.PrescriptionId)
            .Select(p => (Guid?)p.PatientId)
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException("Prescription");

        // 2. Consent=Yes on the dispense route (FR-601 discipline): no valid consent → 403.
        await consents.EnsureAccessAsync(patientId, me.UserId, "pharmacy.dispense");

        await using var transaction = await db.Database.BeginTransactionAsync();
        var prescription = await db.LockPrescriptionAsync(itemRef.PrescriptionId)
            ?? throw new NotFoundException("Prescription");
        await db.Entry(prescription).Collection(p => p.Items).LoadAsync();
        var item = prescription.Items.FirstOrDefault(i => i.Id == prescriptionItemId)
            ?? throw new NotFoundException("PrescriptionItem");

        // 3. FR-507: only Open / PartiallyDispensed prescriptions can be dispensed.
        if (prescription.Status is not (PrescriptionStatus.Open or PrescriptionStatus.PartiallyDispensed))
            throw new ConflictError(
                $"Prescription is {prescription.Status} — cancelled or completed prescriptions cannot be dispensed (FR-507).");

        // 4. Expiry: the prescription is auto-cancelled FIRST (status change permanently
        //    logged, FR-606) and then refused.
        var now = DateTime.UtcNow;
        if (prescription.ExpiresAtUtc <= now)
        {
            prescription.Status = PrescriptionStatus.Cancelled;
            prescription.CancelledAtUtc = now;
            prescription.CancellationReason = $"Auto-cancelled: expired on {prescription.ExpiresAtUtc:u} before dispensing";
            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            await audit.LogAsync(me.UserId, me.Role, "PrescriptionExpired", prescription.PatientId,
                $"Prescription {prescription.Id} expired at {prescription.ExpiresAtUtc:u} during a dispense attempt", ip);
            await hub.PushToUserAsync(prescription.PatientId, PrescriptionMapper.Events.PrescriptionExpired,
                new { prescriptionId = prescription.Id, expiredAtUtc = prescription.ExpiresAtUtc });

            throw new ConflictError("Prescription has expired and cannot be dispensed.");
        }

        // 5. Remaining quantity on the item — FR-603: partial dispensing keeps the rest open.
        var remaining = item.Quantity - item.DispensedQuantity;
        if (remaining <= 0)
            throw new ConflictError($"'{item.DrugName}' is already fully dispensed on this prescription.");

        var quantity = body?.Quantity ?? remaining;
        if (quantity > remaining)
            throw new ConflictError(
                $"Cannot dispense {quantity} unit(s) of '{item.DrugName}'; only {remaining} remaining.");

        // 6. Resolve the drug actually handed out (FR-607 substitution keeps the original on
        //    the item). Data comes from the PHARMACY MODULE — we hold no drug entity.
        var dispensedDrug = await drugs.GetDrugAsync(item.DrugId)
            ?? throw new NotFoundException($"Drug {item.DrugId}");

        var isSubstitution = false;
        string? substitutionReason = null;

        if (body?.SubstituteDrugId.HasValue == true && body.SubstituteDrugId.Value != item.DrugId)
        {
            if (string.IsNullOrWhiteSpace(body.SubstitutionReason))
                throw new BadRequestError("SubstitutionReason is required when substituting a generic drug (FR-607).");

            dispensedDrug = await drugs.GetDrugAsync(body.SubstituteDrugId.Value)
                ?? throw new NotFoundException($"Substitute drug {body.SubstituteDrugId.Value}");

            isSubstitution = true;
            substitutionReason = body.SubstitutionReason.Trim();
        }

        // 7. FR-608: expired or recalled drugs can never be handed out (pre-checked against
        //    the snapshot; the authoritative check repeats inside stock-issue).
        if (!dispensedDrug.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
            throw new ConflictError(
                $"Cannot dispense '{dispensedDrug.Name} {dispensedDrug.Strength}': catalog status is {dispensedDrug.Status} (FR-608).");

        // 8. Advisory stock check against the snapshot for a fast, precise refusal — the
        //    authoritative check-and-decrement is the pharmacy module's stock-issue below.
        if (dispensedDrug.StockQuantity < quantity)
            throw new ConflictError(
                $"Insufficient stock: '{dispensedDrug.Name} {dispensedDrug.Strength}' needs {quantity}, has {dispensedDrug.StockQuantity}.");

        // 9. THE saga: move stock in the pharmacy module FIRST (its 409 refusals leave both
        //    sides untouched), then write the local dispensation. If the local write fails,
        //    the issued units are released again — no stock is ever lost between modules.
        var batch = string.IsNullOrWhiteSpace(body?.BatchNumber) ? "DEFAULT" : body!.BatchNumber!.Trim();

        var issued = await drugs.IssueStockAsync(dispensedDrug.Id, quantity,
            $"dispense of prescription item {item.Id} (batch {batch})");

        Dispensation dispensation;
        PrescriptionStatus resultingStatus;
        try
        {
            item.DispensedQuantity += quantity;

            var lowStockWarning = issued.IsLowStock
                ? $"{dispensedDrug.Name} {dispensedDrug.Strength}: {issued.RemainingStock} left (threshold {dispensedDrug.LowStockThreshold})"
                : null;

            dispensation = new Dispensation
            {
                PrescriptionId = prescription.Id,
                PharmacistId = me.UserId,
                PharmacistName = me.FullName,
                FacilityId = facility.GetCurrentFacilityId(),
                BatchNumber = batch,
                DispensedAtUtc = now,
                ItemsJson = PrescriptionMapper.SerializeSnapshot(
                [
                    new PrescriptionMapper.DispensedSnapshotLine(
                        item.DrugName, item.Strength, quantity, batch,
                        isSubstitution, isSubstitution ? item.DrugName : null, substitutionReason)
                ]),
                LowStockWarnings = lowStockWarning
            };

            var dispenseItem = new DispensationItem
            {
                DispensationId = dispensation.Id,
                PrescriptionItemId = item.Id,
                DispensedDrugId = dispensedDrug.Id,
                DispensedDrugName = dispensedDrug.Name,     // FR-602 snapshot — readable forever
                DispensedStrength = dispensedDrug.Strength,
                Quantity = quantity,
                BatchNumber = batch,
                IsSubstitution = isSubstitution,
                SubstitutionReason = substitutionReason,
                DispensedAtUtc = now
            };

            dispensation.DispensationItems.Add(dispenseItem);
            prescription.Dispensations.Add(dispensation);
            db.Dispensations.Add(dispensation);

            var completed = prescription.Items.All(i => i.DispensedQuantity >= i.Quantity);
            if (completed)
            {
                prescription.Status = PrescriptionStatus.Completed;      // FR-604
                prescription.CompletedAtUtc = now;
            }
            else
            {
                prescription.Status = PrescriptionStatus.PartiallyDispensed;  // FR-603
            }

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            resultingStatus = prescription.Status;
        }
        catch
        {
            // Our write failed — roll back local state, then give the issued units back
            // so stock does not drift between modules.
            try { await transaction.RollbackAsync(); } catch { /* transaction already aborted */ }
            await drugs.ReleaseStockAsync(dispensedDrug.Id, quantity,
                $"compensation: local dispensation write failed for item {item.Id}");
            throw;
        }

        // 10. FR-606 permanent log + patient notification + FR-508/portal realtime events.
        var completed2 = resultingStatus == PrescriptionStatus.Completed;
        var modeLabel = completed2 ? "Completed" : "Partially dispensed";
        await audit.LogAsync(me.UserId, me.Role, "DispensedPrescription", prescription.PatientId,
            $"{modeLabel} prescription {prescription.Id}: {quantity} x {item.DrugName} {item.Strength} " +
            $"(batch {batch}, item {item.Id}, remaining {Math.Max(0, item.Quantity - item.DispensedQuantity)})", ip);

        await notifications.PushAsync(prescription.PatientId, "InApp",
            completed2 ? "Prescription dispensed" : "Prescription partially dispensed",
            completed2
                ? "Your prescription was dispensed in full at the pharmacy."
                : $"Part of your prescription was dispensed ({item.DrugName}); the remaining quantity stays open.");

        await hub.PushToUserAsync(prescription.PatientId, PrescriptionMapper.Events.PrescriptionDispensed,
            new
            {
                dispensationId = dispensation.Id,
                prescriptionItemId = item.Id,
                prescriptionId = prescription.Id,
                status = resultingStatus.ToString(),
                quantity,
                batch,
                dispensedAtUtc = now
            });

        if (completed2)
        {
            await hub.PushToUserAsync(prescription.PatientId, PrescriptionMapper.Events.PrescriptionCompleted,
                new { prescriptionId = prescription.Id, completedAtUtc = now });
        }

        if (issued.IsLowStock)
        {
            var warning = $"{dispensedDrug.Name} {dispensedDrug.Strength}: {issued.RemainingStock} left (threshold {dispensedDrug.LowStockThreshold})";
            await hub.PushToGroupAsync("pharmacists", PrescriptionMapper.Events.LowStockAlert,
                new { warnings = new[] { warning }, atUtc = DateTime.UtcNow });
        }

        // 11. Contract response.
        return new DispenseRecordDto(
            dispensation.DispensationItems[0].Id,
            item.Id,
            prescription.Id,
            item.DrugId,
            item.DrugName,
            item.Strength,
            dispensedDrug.Id,
            dispensedDrug.Name,
            isSubstitution,
            substitutionReason,
            quantity,
            batch,
            me.UserId,
            me.FullName,
            now,
            Math.Max(0, item.Quantity - item.DispensedQuantity),
            resultingStatus.ToString());
    }

    public async Task<List<DispenseRecordDto>> ForItemAsync(Guid prescriptionItemId, string ip)
    {
        var item = await db.PrescriptionItems
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == prescriptionItemId)
            ?? throw new NotFoundException("PrescriptionItem");

        var prescription = await db.Prescriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == item.PrescriptionId)
            ?? throw new NotFoundException("Prescription");

        // FR-602 read is patient-scoped → consent=Yes, Doctor or Pharmacist.
        await consents.EnsureAccessAsync(prescription.PatientId, me.UserId, "dispense.records");

        var records = await db.DispensationItems
            .AsNoTracking()
            .Where(di => di.PrescriptionItemId == prescriptionItemId)
            .Include(di => di.Dispensation)
            .OrderByDescending(di => di.DispensedAtUtc)
            .ToListAsync();

        await audit.LogAsync(me.UserId, me.Role, "ViewedDispenseRecords", prescription.PatientId,
            $"Viewed {records.Count} dispense record(s) for prescription item {prescriptionItemId}", ip);

        return records.Select(di =>
        {
            di.PrescriptionItem = item;
            if (di.Dispensation is not null) di.Dispensation.Prescription = prescription;
            return PrescriptionMapper.ToDto(di);
        }).ToList();
    }

    // ------------------------------------------------------------------
    // inline shape validation (module keeps only controller + service)
    // ------------------------------------------------------------------

    private static void ValidateBody(DispenseItemBody? body)
    {
        if (body is null) return;   // absent/empty body = dispense the full remaining amount

        if (body.Quantity.HasValue && body.Quantity is < 1 or > 500)
            throw new BadRequestError(
                "Dispense quantity must be between 1 and 500 units — omit it to dispense the full remaining amount.");

        if (body.BatchNumber is not null && body.BatchNumber.Length > 64)
            throw new BadRequestError("BatchNumber must be at most 64 characters.");

        if (body.SubstituteDrugId.HasValue && body.SubstituteDrugId.Value == Guid.Empty)
            throw new BadRequestError("SubstituteDrugId cannot be an empty GUID.");

        if (body.SubstituteDrugId.HasValue)
        {
            if (string.IsNullOrWhiteSpace(body.SubstitutionReason))
                throw new BadRequestError("SubstitutionReason is required when substituting a generic drug.");
            if (body.SubstitutionReason.Length > 500)
                throw new BadRequestError("SubstitutionReason must be at most 500 characters.");
        }
    }
}
