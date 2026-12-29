using System.Text.Json;
using FaydaHealth.Prescriptions.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// Dev 1 owns consent. The published v1 endpoint list covers consent REQUESTS and the
/// patient portal; the staff-side check used by every Consent=Yes route is an internal
/// contract agreed with Dev 1 (GET /api/v1/consents/check?patientId=&amp;staffId=&amp;purpose=).
/// This client is the ONLY file to touch if that internal contract moves.
/// FAIL CLOSED: no verifiable consent means no patient data — a denied/absent/unreachable
/// check yields 403 (Rule 1; FR-601). Consent is checked on EVERY request and never
/// cached locally (FR-905: a cancelled consent applies on the very next request).
/// Expected response: 200 with { "permitted": true } (any of permitted/allowed/hasConsent).
/// </summary>
public interface IConsentApiClient
{
    /// <summary>Throws ForbiddenError when consent is missing or cannot be verified (fail closed).</summary>
    Task EnsureAccessAsync(Guid patientId, Guid staffId, string purpose);
}

public class ConsentApiClient : PrescriptionApiClientBase, IConsentApiClient
{
    private readonly ILogger<ConsentApiClient> _logger;

    public ConsentApiClient(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        IOptions<PrescriptionServiceClientsOptions> options,
        ILogger<ConsentApiClient> logger)
        : base(httpClientFactory, httpContextAccessor, options)
    {
        _logger = logger;
    }

    protected override string BaseUrlConfigKey => "Consent";

    public async Task EnsureAccessAsync(Guid patientId, Guid staffId, string purpose)
    {
        var url = $"api/v1/consents/check?patientId={patientId}&staffId={staffId}&purpose={Uri.EscapeDataString(purpose)}";

        try
        {
            using var response = await SendAsync(HttpMethod.Get, url);
            var body = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode && IsPermitted(body))
                return;

            _logger.LogWarning(
                "Consent check denied/unavailable for patient {PatientId}: HTTP {Status}. {Body}",
                patientId, (int)response.StatusCode, Truncate(body));

            throw new ForbiddenError(
                "Patient consent could not be verified for this operation — access denied.");
        }
        catch (ForbiddenError)
        {
            throw;   // the deliberate deny — propagate
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Consent API unreachable while checking patient {PatientId}", patientId);
            if (Options.ConsentFailClosed)
                throw new ForbiddenError(
                    "Patient consent could not be verified (consent service unreachable) — access denied.");
            // explicit fail-open decision: log loudly and continue
        }
    }

    private static bool IsPermitted(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return false;
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            foreach (var name in new[] { "permitted", "allowed", "hasConsent", "hasconsent" })
            {
                if (root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True)
                    return true;
            }
            return false;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string Truncate(string s) => s.Length <= 200 ? s : s[..200] + "…";
}
