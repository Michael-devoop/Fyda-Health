using FaydaHealth.Prescriptions.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FaydaHealth.Prescriptions.Services;

// ============================================================================
// IN-PROCESS PEER STUBS — standalone-demo doubles for Dev 1 (consent), Dev 3 (visits +
// allergies), Dev 5 (audit + notifications) and optionally the PHARMACY MODULE (drugs +
// stock). Selected per client by the PeerStubs:* config flags; see appsettings.json.
// They mimic the real clients' semantics exactly (fail-closed consent, 409 stock
// refusals, advisory allergies) so switching a flag to false and pointing the matching
// BaseUrl at the real service changes nothing else.
// ============================================================================

/// <summary>Consent stub: always permits (a REAL consent check is the safer default — turn PeerStubs:Consent off).</summary>
public class StubConsentApi : IConsentApiClient
{
    public Task EnsureAccessAsync(Guid patientId, Guid staffId, string purpose) => Task.CompletedTask;
}

/// <summary>Visits stub: any GUID resolves to a demo visit; the doctor is the caller so
/// the prescribing flow works end-to-end. Allergies come from PeerStubs:Allergies.</summary>
public class StubVisitApi(ICurrentUser me, IOptions<PeerStubsOptions> options) : IVisitApiClient
{
    public const string DemoPatientId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    public const string DemoFacilityId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";

    public Task<VisitSnapshot?> GetVisitAsync(Guid visitId)
    {
        var isDoctor = me.Role.Equals("Doctor", StringComparison.OrdinalIgnoreCase);
        return Task.FromResult<VisitSnapshot?>(new VisitSnapshot(
            visitId,
            Guid.Parse(DemoPatientId),
            isDoctor ? me.UserId : Guid.Parse("00000000-0000-0000-0000-000000000002"),
            Guid.Parse(DemoFacilityId),
            "Finalized",
            "Abebe Kebede",
            isDoctor ? me.FullName : "Dr. Sara Tesfaye"));
    }

    public Task<AllergyLookup> GetAllergiesAsync(Guid patientId)
    {
        var allergies = options.Value.Allergies
            .Where(a => !string.IsNullOrWhiteSpace(a))
            .Select(a => new AllergySnapshot(a.Trim(), "major", "Stub allergy history (PeerStubs:Allergies)."))
            .ToList();
        return Task.FromResult(new AllergyLookup(allergies, true));
    }
}

/// <summary>Audit stub: events go to the log instead of Dev 5's API (no outbox needed).</summary>
public class StubAuditApi(ILogger<StubAuditApi> logger) : IAuditApiClient
{
    public Task LogAsync(Guid? actorId, string? actorRole, string action, Guid? patientUserId, string? detail, string? ip)
    {
        logger.LogInformation("[audit-stub] {Action} patient={PatientId} actor={ActorId}/{ActorRole} — {Detail}",
            action, patientUserId, actorId, actorRole, detail);
        return Task.CompletedTask;
    }
}

/// <summary>Notification stub: messages go to the log instead of Dev 5's API.</summary>
public class StubNotificationApi(ILogger<StubNotificationApi> logger) : INotificationApiClient
{
    public Task PushAsync(Guid recipientId, string channel, string title, string body)
    {
        logger.LogInformation("[notification-stub] → {RecipientId} ({Channel}) {Title}: {Body}",
            recipientId, channel, title, body);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Pharmacy-module stub: a small in-memory catalog mirroring the pharmacy seeder's demo
/// data, WITH the same stock semantics as the real stock-issue/stock-release endpoints
/// (409 on insufficient stock or non-Active drugs; refusals leave stock untouched).
/// Lets the whole prescribing→dispensing flow be demoed without the Pharmacy module
/// running (PeerStubs:Drugs=true). Deterministic ids are referenced by PrescriptionSeeder.
/// </summary>
public class StubDrugApi : IDrugApiClient
{
    public static readonly Guid ParacetamolId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid AmoxicillinId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid WarfarinId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public static readonly Guid MetforminId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    public static readonly Guid IbuprofenId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    public static readonly Guid AmpicillinId = Guid.Parse("66666666-6666-6666-6666-666666666666");

    private readonly object _gate = new();
    private readonly Dictionary<Guid, (DrugSnapshot Drug, int Stock)> _catalog = [];

    public StubDrugApi()
    {
        Add(ParacetamolId, "Paracetamol", "500 mg", "tablet", "N02BE01", "Active", 5.00m, 120, 20, 2, 90);
        Add(AmoxicillinId, "Amoxicillin", "250 mg", "capsule", "J01CA04", "Active", 12.50m, 30, 10, 1, 60);
        Add(WarfarinId, "Warfarin", "5 mg", "tablet", "B01AA03", "Active", 8.00m, 50, 15, 0, 30);
        Add(MetforminId, "Metformin", "500 mg", "tablet", "A10BA02", "Active", 6.50m, 45, 12, 3, 120);
        Add(IbuprofenId, "Ibuprofen", "200 mg", "tablet", "M01AE01", "Active", 4.25m, 5, 10, 1, 60);
        Add(AmpicillinId, "Ampicillin", "500 mg", "capsule", "J01CA01", "Recalled", 9.00m, 20, 10, 0, 60);
    }

    public Task<DrugSnapshot?> GetDrugAsync(Guid drugId)
    {
        lock (_gate)
            return Task.FromResult(_catalog.TryGetValue(drugId, out var entry)
                ? WithStock(entry.Drug, entry.Stock)
                : null);
    }

    public Task<StockResult> IssueStockAsync(Guid drugId, int quantity, string? reason)
    {
        lock (_gate)
        {
            if (!_catalog.TryGetValue(drugId, out var entry))
                throw new NotFoundException("Drug");

            if (!entry.Drug.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
                throw new ConflictError(
                    $"Cannot issue '{entry.Drug.Name} {entry.Drug.Strength}': catalog status is {entry.Drug.Status} (FR-608).");

            if (entry.Stock < quantity)
                throw new ConflictError(
                    $"Insufficient stock: '{entry.Drug.Name} {entry.Drug.Strength}' needs {quantity}, has {entry.Stock}.");

            entry.Stock -= quantity;
            _catalog[drugId] = entry;
            return Task.FromResult(new StockResult(drugId, entry.Stock, entry.Stock < entry.Drug.LowStockThreshold));
        }
    }

    public Task ReleaseStockAsync(Guid drugId, int quantity, string? reason)
    {
        lock (_gate)
        {
            if (_catalog.TryGetValue(drugId, out var entry))
            {
                entry.Stock += quantity;
                _catalog[drugId] = entry;
            }
            return Task.CompletedTask;
        }
    }

    private void Add(Guid id, string name, string strength, string form, string atc,
        string status, decimal price, int stock, int lowThreshold, int refillLimit, int maxPerLine) =>
        _catalog[id] = (
            new DrugSnapshot(id, name, strength, form, atc, status, price, stock, lowThreshold, stock < lowThreshold, refillLimit, maxPerLine, 1),
            stock);

    private static DrugSnapshot WithStock(DrugSnapshot drug, int stock) =>
        drug with { StockQuantity = stock, IsLowStock = stock < drug.LowStockThreshold };
}
