using System.Text.Json;
using FaydaHealth.Prescriptions.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// THE seam to the PHARMACY MODULE. The two modules share no code and no tables — drug
/// catalog data and stock movements cross this boundary as HTTP only, through the
/// pharmacy module's internal ingest endpoints:
///   GET  api/v1/drugs/{drugId}            — drug snapshot (validate + FR-501 snapshots)
///   POST api/v1/drugs/{drugId}/stock-issue   — authoritative stock decrement on dispense
///   POST api/v1/drugs/{drugId}/stock-release — compensation when our own save fails
/// The caller's Authorization header is forwarded, so the pharmacy module re-checks the
/// pharmacist role on its side. This is the ONLY file to touch if those endpoints move.
/// </summary>
public interface IDrugApiClient
{
    /// <summary>Drug snapshot, or null when the catalog has no such drug (404).</summary>
    Task<DrugSnapshot?> GetDrugAsync(Guid drugId);

    /// <summary>Authoritative "hand out N units". 409 (insufficient stock / non-Active drug)
    /// and 404 surface as ConflictError / NotFoundException; stock stays untouched on refusal.</summary>
    Task<StockResult> IssueStockAsync(Guid drugId, int quantity, string? reason);

    /// <summary>Compensation — give issued units back. Best-effort: never throws, failures are logged.</summary>
    Task ReleaseStockAsync(Guid drugId, int quantity, string? reason);
}

public class DrugApiClient : PrescriptionApiClientBase, IDrugApiClient
{
    private readonly ILogger<DrugApiClient> _logger;

    public DrugApiClient(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        IOptions<PrescriptionServiceClientsOptions> options,
        ILogger<DrugApiClient> logger)
        : base(httpClientFactory, httpContextAccessor, options)
    {
        _logger = logger;
    }

    protected override string BaseUrlConfigKey => "Drugs";

    public async Task<DrugSnapshot?> GetDrugAsync(Guid drugId)
    {
        try
        {
            using var response = await SendAsync(HttpMethod.Get, $"api/v1/drugs/{drugId}");
            if ((int)response.StatusCode == 404) return null;
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Drug API returned HTTP {Status} for drug {DrugId}",
                    (int)response.StatusCode, drugId);
                throw new InvalidOperationException($"Drug API returned HTTP {(int)response.StatusCode} for drug {drugId}.");
            }

            var body = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            return new DrugSnapshot(
                GuidOf(root, "id") ?? drugId,
                StringOf(root, "name") ?? "",
                StringOf(root, "strength") ?? "",
                StringOf(root, "form") ?? "",
                StringOf(root, "atcCode") ?? "",
                StringOf(root, "status") ?? "",
                DecimalOf(root, "priceEtb"),
                IntOf(root, "stockQuantity"),
                IntOf(root, "lowStockThreshold"),
                BoolOf(root, "isLowStock"),
                IntOf(root, "refillLimit"),
                IntOf(root, "maxQuantityPerLine"),
                IntOf(root, "version"));
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Drug API returned an unparsable payload for drug {DrugId}", drugId);
            throw new InvalidOperationException($"Drug API returned an unparsable payload for drug {drugId}.");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Drug API (pharmacy module) unreachable for drug {DrugId}", drugId);
            throw new InvalidOperationException(
                "The pharmacy module is unreachable — drug data cannot be verified. Is it running (default http://localhost:5101)?");
        }
    }

    public async Task<StockResult> IssueStockAsync(Guid drugId, int quantity, string? reason)
    {
        try
        {
            using var response = await SendAsync(HttpMethod.Post, $"api/v1/drugs/{drugId}/stock-issue",
                new { quantity, reason });

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(body);
                var root = doc.RootElement;
                return new StockResult(
                    GuidOf(root, "drugId") ?? drugId,
                    IntOf(root, "remainingStock"),
                    BoolOf(root, "isLowStock"));
            }

            // Refusals carry the reason in the ProblemDetails body — surface them as-is.
            var message = await MessageOf(response);
            throw (int)response.StatusCode switch
            {
                404 => new NotFoundException("Drug"),
                409 => new ConflictError(message),
                _ => new InvalidOperationException($"Stock issue failed: HTTP {(int)response.StatusCode} — {message}")
            };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Drug API (pharmacy module) unreachable while issuing stock for {DrugId}", drugId);
            throw new InvalidOperationException(
                "The pharmacy module is unreachable — stock cannot be moved. Is it running (default http://localhost:5101)?");
        }
    }

    public async Task ReleaseStockAsync(Guid drugId, int quantity, string? reason)
    {
        try
        {
            using var response = await SendAsync(HttpMethod.Post, $"api/v1/drugs/{drugId}/stock-release",
                new { quantity, reason });
            if (!response.IsSuccessStatusCode)
                _logger.LogWarning("Stock release returned HTTP {Status} for drug {DrugId}",
                    (int)response.StatusCode, drugId);
        }
        catch (Exception ex)
        {
            // Compensation must never mask the original failure — log and move on.
            _logger.LogError(ex,
                "STOCK DRIFT RISK — could not release {Quantity} unit(s) of drug {DrugId} back to the pharmacy module",
                quantity, drugId);
        }
    }

    private static async Task<string> MessageOf(HttpResponseMessage response)
    {
        try
        {
            var body = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("message", out var message) &&
                message.ValueKind == JsonValueKind.String)
                return message.GetString() ?? $"HTTP {(int)response.StatusCode}";
            return body.Length > 200 ? body[..200] : body;
        }
        catch (JsonException)
        {
            return $"HTTP {(int)response.StatusCode}";
        }
    }

    private static string? StringOf(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static Guid? GuidOf(JsonElement e, string name)
    {
        if (!e.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.String) return null;
        var raw = v.GetString();
        return Guid.TryParse(raw?.Trim('{', '}'), out var g) ? g : null;
    }

    private static int IntOf(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : 0;

    private static decimal DecimalOf(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetDecimal(out var d) ? d : 0m;

    private static bool BoolOf(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;
}
