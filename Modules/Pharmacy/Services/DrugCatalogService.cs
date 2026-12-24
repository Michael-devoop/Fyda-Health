using FaydaHealth.Pharmacy.Services;
using FaydaHealth.Pharmacy.Models;
using FaydaHealth.Pharmacy.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FaydaHealth.Pharmacy.Services;

/// <summary>
/// Drug catalog — FR-505 (super-admin managed: name, strength, form, codes), FR-506
/// (refill rules + maximum quantities), FR-608 (recall blocks future dispensing) and
/// FR-803 (every catalog change is versioned; DrugVersion rows are immutable).
///
/// Also owns the two INTERNAL INGEST commands the Prescription module calls over HTTP
/// (it never touches this module's tables — modules talk through APIs only):
///   POST /api/v1/drugs/{id}/stock-issue   — authoritative "hand out N units"; 409 on
///                                           insufficient stock or a non-Active drug;
///   POST /api/v1/drugs/{id}/stock-release — compensation when the caller's own
///                                           transaction failed after a successful issue.
/// Shape validation lives inline here (the module keeps only controller + service —
/// no separate validator layer).
/// </summary>
public interface IDrugCatalogService
{
    /// <summary>GET /api/v1/drugs — doctors, pharmacists and super admins; ?status= filters.</summary>
    Task<List<DrugDto>> GetDrugsAsync(string? status, string? search);

    /// <summary>POST /api/v1/drugs — super admin (FR-505). Creates version 1.</summary>
    Task<DrugDto> CreateAsync(CreateDrugRequest request, string ip);

    /// <summary>PUT /api/v1/drugs/{drugId} — super admin (FR-505/506/803). Catalog changes bump the version.</summary>
    Task<DrugDto> UpdateAsync(Guid drugId, UpdateDrugRequest request, string ip);

    /// <summary>POST /api/v1/drugs/{drugId}/recall — super admin (FR-608). Versioned.</summary>
    Task<DrugDto> RecallAsync(Guid drugId, RecallDrugRequest request, string ip);

    /// <summary>GET /api/v1/drugs/{drugId}/versions — super admin (FR-803).</summary>
    Task<List<DrugVersionDto>> GetVersionsAsync(Guid drugId);

    // ---- internal ingest (Prescription module → this module, over HTTP) ----

    /// <summary>GET /api/v1/drugs/{drugId} — single drug snapshot (validate / substitute / display).</summary>
    Task<DrugDto> GetDrugAsync(Guid drugId);

    /// <summary>POST /api/v1/drugs/{drugId}/stock-issue — decrement stock atomically; 409 refusals leave it untouched.</summary>
    Task<StockResultDto> IssueStockAsync(Guid drugId, StockIssueRequest request);

    /// <summary>POST /api/v1/drugs/{drugId}/stock-release — give stock back (compensation), best-effort.</summary>
    Task<StockResultDto> ReleaseStockAsync(Guid drugId, StockReleaseRequest request);
}

public class DrugCatalogService(
    PharmacyDbContext db,
    IAuditApiClient audit,
    IHubPusher hub,
    ICurrentUser me) : IDrugCatalogService
{
    public async Task<List<DrugDto>> GetDrugsAsync(string? status, string? search)
    {
        var query = db.Drugs.AsNoTracking().AsQueryable();

        if (string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(d => d.Status == DrugStatus.Active);   // default: prescribable drugs only
        }
        else if (!status.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            if (!Enum.TryParse<DrugStatus>(status.Trim(), ignoreCase: true, out var parsed))
                throw new BadRequestError("Unknown status filter — use active (default), expired, recalled or all.");
            query = query.Where(d => d.Status == parsed);
        }
        // status=all → the full catalog (documented contract), no filter.

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(d => d.Name.Contains(search.Trim()));

        var drugs = await query.OrderBy(d => d.Name).ToListAsync();
        return drugs.Select(ToDto).ToList();
    }

    public async Task<DrugDto> GetDrugAsync(Guid drugId)
    {
        var drug = await db.Drugs.AsNoTracking().FirstOrDefaultAsync(d => d.Id == drugId)
            ?? throw new NotFoundException("Drug");
        return ToDto(drug);
    }

    public async Task<DrugDto> CreateAsync(CreateDrugRequest request, string ip)
    {
        ValidateCreate(request);

        var duplicate = await db.Drugs.AnyAsync(d =>
            d.Name == request.Name.Trim()
            && d.Strength == request.Strength.Trim()
            && d.Form == request.Form.Trim());
        if (duplicate)
            throw new ConflictError(
                $"A drug '{request.Name.Trim()} {request.Strength.Trim()} ({request.Form.Trim()})' already exists in the catalog.");

        var drug = new Drug
        {
            Name = request.Name.Trim(),
            Strength = request.Strength.Trim(),
            Form = request.Form.Trim(),
            AtcCode = request.AtcCode.Trim(),
            Status = DrugStatus.Active,
            PriceEtb = request.PriceEtb,
            StockQuantity = request.StockQuantity,
            LowStockThreshold = request.LowStockThreshold,
            RefillLimit = request.RefillLimit,
            MaxQuantityPerLine = request.MaxQuantityPerLine,
            Version = 1
        };

        db.Drugs.Add(drug);
        db.DrugVersions.Add(new DrugVersion
        {
            DrugId = drug.Id,
            VersionNumber = 1,
            Name = drug.Name,
            Strength = drug.Strength,
            Form = drug.Form,
            AtcCode = drug.AtcCode,
            Status = drug.Status.ToString(),
            PriceEtb = drug.PriceEtb,
            RefillLimit = drug.RefillLimit,
            MaxQuantityPerLine = drug.MaxQuantityPerLine,
            ChangeReason = "Initial catalog entry",
            ChangedByUserId = me.UserId
        });
        await db.SaveChangesAsync();

        await audit.LogAsync(me.UserId, me.Role, "CreatedDrug",
            $"Added drug '{drug.Name} {drug.Strength} ({drug.Form})', ATC {drug.AtcCode}, version 1", ip);

        return ToDto(drug);
    }

    public async Task<DrugDto> UpdateAsync(Guid drugId, UpdateDrugRequest request, string ip)
    {
        ValidateUpdate(request);

        await using var transaction = await db.Database.BeginTransactionAsync();
        var drug = await LoadDrugForUpdateAsync(drugId)
            ?? throw new NotFoundException("Drug");

        var stockBefore = drug.StockQuantity;
        var catalogChanged = false;

        if (!string.IsNullOrWhiteSpace(request.Name) && request.Name.Trim() != drug.Name)
        {
            drug.Name = request.Name.Trim();
            catalogChanged = true;
        }
        if (!string.IsNullOrWhiteSpace(request.Strength) && request.Strength.Trim() != drug.Strength)
        {
            drug.Strength = request.Strength.Trim();
            catalogChanged = true;
        }
        if (!string.IsNullOrWhiteSpace(request.Form) && request.Form.Trim() != drug.Form)
        {
            drug.Form = request.Form.Trim();
            catalogChanged = true;
        }
        if (!string.IsNullOrWhiteSpace(request.AtcCode) && request.AtcCode.Trim() != drug.AtcCode)
        {
            drug.AtcCode = request.AtcCode.Trim();
            catalogChanged = true;
        }
        if (request.PriceEtb.HasValue && request.PriceEtb.Value != drug.PriceEtb)
        {
            drug.PriceEtb = request.PriceEtb.Value;
            catalogChanged = true;
        }
        if (request.LowStockThreshold.HasValue && request.LowStockThreshold.Value != drug.LowStockThreshold)
        {
            drug.LowStockThreshold = request.LowStockThreshold.Value;
            catalogChanged = true;
        }
        if (request.RefillLimit.HasValue && request.RefillLimit.Value != drug.RefillLimit)
        {
            drug.RefillLimit = request.RefillLimit.Value;
            catalogChanged = true;
        }
        if (request.MaxQuantityPerLine.HasValue && request.MaxQuantityPerLine.Value != drug.MaxQuantityPerLine)
        {
            drug.MaxQuantityPerLine = request.MaxQuantityPerLine.Value;
            catalogChanged = true;
        }

        // Stock is operational (moves on every dispense) — corrected here but NOT versioned.
        if (request.StockQuantity.HasValue && request.StockQuantity.Value != drug.StockQuantity)
            drug.StockQuantity = request.StockQuantity.Value;

        if (catalogChanged)
        {
            drug.Version += 1;
            drug.UpdatedAtUtc = DateTime.UtcNow;
            db.DrugVersions.Add(new DrugVersion
            {
                DrugId = drug.Id,
                VersionNumber = drug.Version,
                Name = drug.Name,
                Strength = drug.Strength,
                Form = drug.Form,
                AtcCode = drug.AtcCode,
                Status = drug.Status.ToString(),
                PriceEtb = drug.PriceEtb,
                RefillLimit = drug.RefillLimit,
                MaxQuantityPerLine = drug.MaxQuantityPerLine,
                ChangeReason = request.Reason.Trim(),
                ChangedByUserId = me.UserId
            });
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        var stockNote = drug.StockQuantity == stockBefore
            ? ""
            : $" stock {stockBefore} → {drug.StockQuantity}";
        await audit.LogAsync(me.UserId, me.Role, "UpdatedDrug",
            $"Updated drug '{drug.Name} {drug.Strength}' (v{drug.Version}): {request.Reason.Trim()}{stockNote}", ip);

        if (drug.StockQuantity < drug.LowStockThreshold)
            await hub.PushToGroupAsync("pharmacists", PharmacyEvents.LowStockAlert,
                new { warnings = new[] { $"{drug.Name} {drug.Strength}: {drug.StockQuantity} left (threshold {drug.LowStockThreshold})" }, atUtc = DateTime.UtcNow });

        return ToDto(drug);
    }

    public async Task<DrugDto> RecallAsync(Guid drugId, RecallDrugRequest request, string ip)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new BadRequestError("A recall reason is required (FR-608).");
        if (request.Reason.Length > 500)
            throw new BadRequestError("Recall reason must be at most 500 characters.");

        await using var transaction = await db.Database.BeginTransactionAsync();
        var drug = await LoadDrugForUpdateAsync(drugId)
            ?? throw new NotFoundException("Drug");

        if (drug.Status == DrugStatus.Recalled)
            throw new ConflictError($"Drug '{drug.Name} {drug.Strength}' is already recalled.");

        drug.Status = DrugStatus.Recalled;
        drug.Version += 1;
        drug.UpdatedAtUtc = DateTime.UtcNow;

        db.DrugVersions.Add(new DrugVersion
        {
            DrugId = drug.Id,
            VersionNumber = drug.Version,
            Name = drug.Name,
            Strength = drug.Strength,
            Form = drug.Form,
            AtcCode = drug.AtcCode,
            Status = drug.Status.ToString(),
            PriceEtb = drug.PriceEtb,
            RefillLimit = drug.RefillLimit,
            MaxQuantityPerLine = drug.MaxQuantityPerLine,
            ChangeReason = request.Reason.Trim(),
            ChangedByUserId = me.UserId
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        await audit.LogAsync(me.UserId, me.Role, "RecalledDrug",
            $"Recalled drug '{drug.Name} {drug.Strength}' (v{drug.Version}): {request.Reason.Trim()}", ip);

        // Pharmacists must hear about a recall immediately.
        await hub.PushToGroupAsync("pharmacists", PharmacyEvents.DrugRecalled,
            new { drugId = drug.Id, drugName = drug.Name, strength = drug.Strength, reason = request.Reason.Trim() });

        return ToDto(drug);
    }

    public async Task<List<DrugVersionDto>> GetVersionsAsync(Guid drugId)
    {
        _ = await db.Drugs.AsNoTracking().FirstOrDefaultAsync(d => d.Id == drugId)
            ?? throw new NotFoundException("Drug");

        var versions = await db.DrugVersions
            .AsNoTracking()
            .Where(v => v.DrugId == drugId)
            .OrderByDescending(v => v.VersionNumber)
            .ToListAsync();

        return versions.Select(v => new DrugVersionDto(
            v.VersionNumber, v.Name, v.Strength, v.Form, v.AtcCode,
            v.Status, v.PriceEtb, v.RefillLimit, v.MaxQuantityPerLine,
            v.ChangeReason, v.ChangedByUserId, v.CreatedAtUtc)).ToList();
    }

    // ------------------------------------------------------------------
    // internal ingest — stock commands (called by the Prescription module)
    // ------------------------------------------------------------------

    public async Task<StockResultDto> IssueStockAsync(Guid drugId, StockIssueRequest request)
    {
        if (request.Quantity is < 1 or > 1_000_000)
            throw new BadRequestError("Stock issue quantity must be between 1 and 1,000,000 units.");

        // Row lock + transaction: concurrent issues for the same drug wait for this one,
        // so the stock check and decrement are a single atomic step (never oversell).
        await using var transaction = await db.Database.BeginTransactionAsync();
        var drug = await LoadDrugForUpdateAsync(drugId)
            ?? throw new NotFoundException("Drug");

        // FR-608: expired or recalled drugs can never be handed out.
        if (drug.Status != DrugStatus.Active)
            throw new ConflictError(
                $"Cannot issue '{drug.Name} {drug.Strength}': catalog status is {drug.Status} (FR-608).");

        // Refuse BEFORE mutating — a refusal leaves the stock untouched.
        if (drug.StockQuantity < request.Quantity)
            throw new ConflictError(
                $"Insufficient stock: '{drug.Name} {drug.Strength}' needs {request.Quantity}, has {drug.StockQuantity}.");

        drug.StockQuantity -= request.Quantity;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        await audit.LogAsync(me.UserId, me.Role, "StockIssued",
            $"{request.Quantity} unit(s) of '{drug.Name} {drug.Strength}' issued"
            + (string.IsNullOrWhiteSpace(request.Reason) ? "" : $" — {request.Reason.Trim()}"), ip: null);

        if (drug.StockQuantity < drug.LowStockThreshold)
            await hub.PushToGroupAsync("pharmacists", PharmacyEvents.LowStockAlert,
                new { warnings = new[] { $"{drug.Name} {drug.Strength}: {drug.StockQuantity} left (threshold {drug.LowStockThreshold})" }, atUtc = DateTime.UtcNow });

        return new StockResultDto(drug.Id, drug.StockQuantity, drug.StockQuantity < drug.LowStockThreshold);
    }

    public async Task<StockResultDto> ReleaseStockAsync(Guid drugId, StockReleaseRequest request)
    {
        if (request.Quantity is < 1 or > 1_000_000)
            throw new BadRequestError("Stock release quantity must be between 1 and 1,000,000 units.");

        await using var transaction = await db.Database.BeginTransactionAsync();
        var drug = await LoadDrugForUpdateAsync(drugId)
            ?? throw new NotFoundException("Drug");

        drug.StockQuantity += request.Quantity;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        await audit.LogAsync(me.UserId, me.Role, "StockReleased",
            $"{request.Quantity} unit(s) of '{drug.Name} {drug.Strength}' returned to stock"
            + (string.IsNullOrWhiteSpace(request.Reason) ? "" : $" — {request.Reason.Trim()}"), ip: null);

        return new StockResultDto(drug.Id, drug.StockQuantity, drug.StockQuantity < drug.LowStockThreshold);
    }

    /// <summary>
    /// Loads the drug row with a PostgreSQL row lock (SELECT ... FOR UPDATE). Must be called
    /// inside a transaction; concurrent writers serialize on the row instead of losing updates.
    /// </summary>
    private Task<Drug?> LoadDrugForUpdateAsync(Guid drugId) =>
        db.Drugs
            .FromSqlInterpolated($"SELECT * FROM pharmacy.drugs WHERE id = {drugId} FOR UPDATE")
            .FirstOrDefaultAsync();

    // ------------------------------------------------------------------
    // inline shape validation (module keeps only controller + service)
    // ------------------------------------------------------------------

    private static void ValidateCreate(CreateDrugRequest request)
    {
        var error = Required("Name", request.Name, 200)
                    ?? Required("Strength", request.Strength, 50)
                    ?? Required("Form", request.Form, 50)
                    ?? Required("AtcCode", request.AtcCode, 20,
                        "AtcCode is required (FR-505: the drug list carries codes).")
                    ?? Range("PriceEtb", request.PriceEtb, 0, 1_000_000)
                    ?? Range("StockQuantity", request.StockQuantity, 0, 1_000_000)
                    ?? Range("LowStockThreshold", request.LowStockThreshold, 0, 100_000)
                    ?? Range("RefillLimit", request.RefillLimit, 0, 12, "RefillLimit must be between 0 and 12 (FR-506).")
                    ?? Range("MaxQuantityPerLine", request.MaxQuantityPerLine, 1, 10_000,
                        "MaxQuantityPerLine must be between 1 and 10,000 (FR-506).");
        if (error is not null) throw new BadRequestError(error);
    }

    private static void ValidateUpdate(UpdateDrugRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new BadRequestError("A change reason is required for every catalog update (FR-803 versioning).");
        if (request.Reason.Length > 500)
            throw new BadRequestError("Change reason must be at most 500 characters.");

        var touched =
            request.Name is not null || request.Strength is not null || request.Form is not null ||
            request.AtcCode is not null || request.PriceEtb.HasValue || request.StockQuantity.HasValue ||
            request.LowStockThreshold.HasValue || request.RefillLimit.HasValue || request.MaxQuantityPerLine.HasValue;
        if (!touched)
            throw new BadRequestError("Nothing to update — send at least one field.");

        var error = MaxLen("Name", request.Name, 200)
                    ?? MaxLen("Strength", request.Strength, 50)
                    ?? MaxLen("Form", request.Form, 50)
                    ?? MaxLen("AtcCode", request.AtcCode, 20)
                    ?? (request.PriceEtb is { } price ? Range("PriceEtb", price, 0, 1_000_000) : null)
                    ?? (request.StockQuantity is { } stock ? Range("StockQuantity", stock, 0, 1_000_000) : null)
                    ?? (request.LowStockThreshold is { } low ? Range("LowStockThreshold", low, 0, 100_000) : null)
                    ?? (request.RefillLimit is { } refills
                        ? Range("RefillLimit", refills, 0, 12, "RefillLimit must be between 0 and 12 (FR-506).")
                        : null)
                    ?? (request.MaxQuantityPerLine is { } max
                        ? Range("MaxQuantityPerLine", max, 1, 10_000, "MaxQuantityPerLine must be between 1 and 10,000 (FR-506).")
                        : null);
        if (error is not null) throw new BadRequestError(error);
    }

    private static string? Required(string field, string? value, int maxLength, string? message = null) =>
        string.IsNullOrWhiteSpace(value)
            ? message ?? $"{field} is required."
            : value.Length > maxLength
                ? $"{field} must be at most {maxLength} characters."
                : null;

    private static string? MaxLen(string field, string? value, int maxLength) =>
        value is not null && value.Length > maxLength
            ? $"{field} must be at most {maxLength} characters."
            : null;

    private static string? Range(string field, decimal value, decimal min, decimal max, string? message = null) =>
        value < min || value > max ? message ?? $"{field} must be between {min} and {max}." : null;

    private static string? Range(string field, int value, int min, int max, string? message = null) =>
        value < min || value > max ? message ?? $"{field} must be between {min} and {max}." : null;

    private static DrugDto ToDto(Drug d) => new(
        d.Id,
        d.Name,
        d.Strength,
        d.Form,
        d.AtcCode,
        d.Status.ToString(),
        d.PriceEtb,
        d.StockQuantity,
        d.LowStockThreshold,
        d.StockQuantity < d.LowStockThreshold,
        d.RefillLimit,
        d.MaxQuantityPerLine,
        d.Version,
        d.CreatedAtUtc,
        d.UpdatedAtUtc);
}
