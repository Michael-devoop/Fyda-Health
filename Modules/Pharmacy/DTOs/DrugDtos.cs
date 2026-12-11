namespace FaydaHealth.Pharmacy.DTOs;

// ============================================================================
// /api/v1 drug catalog DTOs (FR-505, FR-506, FR-608, FR-803).
// Field names are camelCase in JSON, enum-like values as strings.
// ============================================================================

public record DrugDto(
    Guid Id,
    string Name,
    string Strength,
    string Form,
    string AtcCode,
    string Status,                // Active | Expired | Recalled
    decimal PriceEtb,
    int StockQuantity,
    int LowStockThreshold,
    bool IsLowStock,
    int RefillLimit,              // FR-506
    int MaxQuantityPerLine,       // FR-506
    int Version,                  // FR-803
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public record CreateDrugRequest(
    string Name,
    string Strength,
    string Form,
    string AtcCode,
    decimal PriceEtb = 0m,
    int StockQuantity = 0,
    int LowStockThreshold = 10,
    int RefillLimit = 0,
    int MaxQuantityPerLine = 500);

public record UpdateDrugRequest(
    string? Name = null,
    string? Strength = null,
    string? Form = null,
    string? AtcCode = null,
    decimal? PriceEtb = null,
    int? StockQuantity = null,    // operational stock correction — audited, not versioned
    int? LowStockThreshold = null,
    int? RefillLimit = null,
    int? MaxQuantityPerLine = null,
    string Reason = "");          // required — every catalog change carries a reason (FR-803)

public record RecallDrugRequest(string Reason);   // FR-608 — blocks future dispensing

public record DrugVersionDto(
    int VersionNumber,
    string Name,
    string Strength,
    string Form,
    string AtcCode,
    string Status,
    decimal PriceEtb,
    int RefillLimit,
    int MaxQuantityPerLine,
    string ChangeReason,
    Guid ChangedByUserId,
    DateTime CreatedAtUtc);

// ---------- internal ingest contracts (consumed by the Prescription module over HTTP) ----------

/// <summary>Body of POST /api/v1/drugs/{drugId}/stock-issue — the authoritative
/// "hand out N units" command; refuses (409) on insufficient stock or a non-Active drug.</summary>
public record StockIssueRequest(int Quantity, string? Reason = null);

/// <summary>Body of POST /api/v1/drugs/{drugId}/stock-release — compensation command
/// (returns stock when the caller's own transaction failed after a successful issue).</summary>
public record StockReleaseRequest(int Quantity, string? Reason = null);

/// <summary>Response of both stock commands: stock after the operation.</summary>
public record StockResultDto(Guid DrugId, int RemainingStock, bool IsLowStock);
