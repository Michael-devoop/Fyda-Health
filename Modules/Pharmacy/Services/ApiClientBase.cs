using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FaydaHealth.Pharmacy.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace FaydaHealth.Pharmacy.Services;

/// <summary>
/// Shared plumbing for THIS module's cross-module API clients (module-local copy — the
/// Prescription module carries its own, the two share no file):
///  - base address and timeout come from PharmacyServiceClientsOptions;
///  - the caller's Authorization header is FORWARDED, so the downstream API sees the same
///    staff identity and can re-apply its own role checks (defence in depth);
///  - system calls have no HttpContext and simply run without a token.
/// </summary>
public abstract class PharmacyApiClientBase
{
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly PharmacyServiceClientsOptions _options;

    protected PharmacyApiClientBase(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        IOptions<PharmacyServiceClientsOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _httpContextAccessor = httpContextAccessor;
        _options = options.Value;
    }

    /// <summary>Identifies which configured base URL this client targets.</summary>
    protected abstract string BaseUrlConfigKey { get; }

    protected PharmacyServiceClientsOptions Options => _options;

    private Uri BaseAddress
    {
        get
        {
            var url = BaseUrlConfigKey switch
            {
                "Audit" => _options.AuditBaseUrl,
                _ => throw new InvalidOperationException($"Unknown pharmacy peer '{BaseUrlConfigKey}'.")
            };

            if (string.IsNullOrWhiteSpace(url))
                throw new InvalidOperationException(
                    $"Pharmacy:ServiceClients:{BaseUrlConfigKey} is not configured — the module cannot reach its peer APIs.");

            return new Uri(url.TrimEnd('/') + "/");   // trailing slash so relative paths append
        }
    }

    private HttpClient NewClient()
    {
        var client = _httpClientFactory.CreateClient("pharmacy-internal");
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
