using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FaydaHealth.Prescriptions.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// Shared plumbing for THIS module's cross-module API clients (module-local copy — the
/// Pharmacy module carries its own, the two share no file):
///  - base address and timeout come from PrescriptionServiceClientsOptions (one URL per peer);
///  - the caller's Authorization header is FORWARDED, so the downstream API sees the same
///    staff identity and can re-apply its own role/facility checks (defence in depth);
///  - system calls (hosted workers) have no HttpContext and simply run without a token.
/// </summary>
public abstract class PrescriptionApiClientBase
{
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly PrescriptionServiceClientsOptions _options;

    protected PrescriptionApiClientBase(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        IOptions<PrescriptionServiceClientsOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _httpContextAccessor = httpContextAccessor;
        _options = options.Value;
    }

    /// <summary>Identifies which configured base URL this client targets.</summary>
    protected abstract string BaseUrlConfigKey { get; }

    protected PrescriptionServiceClientsOptions Options => _options;

    private Uri BaseAddress
    {
        get
        {
            var url = BaseUrlConfigKey switch
            {
                "Consent" => _options.ConsentBaseUrl,
                "Visits" => _options.VisitsBaseUrl,
                "Audit" => _options.AuditBaseUrl,
                "Notifications" => _options.NotificationsBaseUrl,
                "Drugs" => _options.DrugsBaseUrl,
                _ => throw new InvalidOperationException($"Unknown prescription peer '{BaseUrlConfigKey}'.")
            };

            if (string.IsNullOrWhiteSpace(url))
                throw new InvalidOperationException(
                    $"Prescription:ServiceClients:{BaseUrlConfigKey} is not configured — the module cannot reach its peer APIs.");

            return new Uri(url.TrimEnd('/') + "/");   // trailing slash so relative paths append
        }
    }

    private HttpClient NewClient()
    {
        var client = _httpClientFactory.CreateClient("prescription-internal");
        client.BaseAddress = BaseAddress;
        client.Timeout = TimeSpan.FromSeconds(Math.Max(1, _options.TimeoutSeconds));

        var token = _httpContextAccessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(token) && client.DefaultRequestHeaders.Authorization is null)
            client.DefaultRequestHeaders.Authorization = AuthenticationHeaderValue.Parse(token);

        return client;
    }

    protected async Task<HttpResponseMessage> SendAsync(HttpMethod method, string requestUri, object? body = null)
    {
        using var request = new HttpRequestMessage(method, requestUri);
        if (body is not null)
            request.Content = JsonContent.Create(body, options: Json);

        return await NewClient().SendAsync(request);
    }
}

// ---------- peer read models (tolerant shapes) ----------

public sealed record VisitSnapshot(
    Guid Id,
    Guid PatientId,
    Guid DoctorId,
    Guid? FacilityId,
    string Status,
    string? PatientName,
    string? DoctorName)
{
    public bool IsCancelled => Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase);
}

public sealed record AllergySnapshot(string Name, string? Severity, string? Notes);

public sealed record AllergyLookup(IReadOnlyList<AllergySnapshot> Allergies, bool Available);

/// <summary>
/// The Pharmacy module's drug data, seen from THIS module (read via its API — this
/// module has no Drug entity and no FK into the pharmacy tables).
/// </summary>
public sealed record DrugSnapshot(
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
    int RefillLimit,
    int MaxQuantityPerLine,
    int Version);

/// <summary>Stock state after a successful stock-issue in the Pharmacy module.</summary>
public sealed record StockResult(Guid DrugId, int RemainingStock, bool IsLowStock);
