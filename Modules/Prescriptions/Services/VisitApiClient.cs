using System.Text.Json;
using FaydaHealth.Prescriptions.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// Visits and allergies — Dev 3's API:
///   GET /api/v1/visits/{visitId}                              (FR-401 — the published contract)
///   GET /api/v1/patients/{id}/history?type=allergy            (FR-406/FR-407 — published contract)
/// Response payloads are parsed LENIENTLY (a small read model + tolerant field names) so
/// Dev 3 can evolve its DTOs without breaking this module. This file is the only place
/// that knows Dev 3's response shapes.
/// </summary>
public interface IVisitApiClient
{
    /// <summary>GET /api/v1/visits/{visitId} (FR-401). Null when the visit does not exist.</summary>
    Task<VisitSnapshot?> GetVisitAsync(Guid visitId);

    /// <summary>GET /api/v1/patients/{patientId}/history?type=allergy (FR-406/FR-407). Available=false when the API failed.</summary>
    Task<AllergyLookup> GetAllergiesAsync(Guid patientId);
}

public class VisitApiClient : PrescriptionApiClientBase, IVisitApiClient
{
    private readonly ILogger<VisitApiClient> _logger;

    public VisitApiClient(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        IOptions<PrescriptionServiceClientsOptions> options,
        ILogger<VisitApiClient> logger)
        : base(httpClientFactory, httpContextAccessor, options)
    {
        _logger = logger;
    }

    protected override string BaseUrlConfigKey => "Visits";

    public async Task<VisitSnapshot?> GetVisitAsync(Guid visitId)
    {
        try
        {
            using var response = await SendAsync(HttpMethod.Get, $"api/v1/visits/{visitId}");
            if ((int)response.StatusCode == 404) return null;
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Visit API returned HTTP {Status} for visit {VisitId}",
                    (int)response.StatusCode, visitId);
                return null;
            }

            var body = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            // Accept both a bare visit object and an envelope like { "visit": {...} } / { "data": {...} }.
            if (root.ValueKind == JsonValueKind.Object &&
                root.TryGetProperty("visit", out var nested) && nested.ValueKind == JsonValueKind.Object) root = nested;
            else if (root.ValueKind == JsonValueKind.Object &&
                     root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object) root = data;

            var id = GuidOf(root, "id") ?? visitId;
            var patientId = GuidOf(root, "patientId") ?? throw new InvalidOperationException(
                $"Visit API response for {visitId} has no patientId — cannot prescribe without it.");
            var doctorId = GuidOf(root, "doctorId") ?? Guid.Empty;

            return new VisitSnapshot(
                id,
                patientId,
                doctorId,
                GuidOf(root, "facilityId"),
                StringOf(root, "status") ?? "",
                StringOf(root, "patientName"),
                StringOf(root, "doctorName"));
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Visit API returned an unparsable payload for visit {VisitId}", visitId);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Visit API unreachable for visit {VisitId}", visitId);
            throw;   // a prescribing decision cannot be made without knowing the visit — fail the request
        }
    }

    public async Task<AllergyLookup> GetAllergiesAsync(Guid patientId)
    {
        try
        {
            using var response = await SendAsync(HttpMethod.Get,
                $"api/v1/patients/{patientId}/history?type=allergy");
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Allergy lookup returned HTTP {Status} for patient {PatientId}",
                    (int)response.StatusCode, patientId);
                return new AllergyLookup([], false);
            }

            var body = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            if (root.ValueKind == JsonValueKind.Object &&
                root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array) root = data;
            if (root.ValueKind != JsonValueKind.Array)
                return new AllergyLookup([], false);

            var allergies = new List<AllergySnapshot>();
            foreach (var entry in root.EnumerateArray())
            {
                var name = StringOf(entry, "name", "substance", "allergen", "title", "drugName");
                if (string.IsNullOrWhiteSpace(name)) continue;
                allergies.Add(new AllergySnapshot(
                    name.Trim(),
                    StringOf(entry, "severity", "criticality"),
                    StringOf(entry, "notes", "reaction", "detail")));
            }

            return new AllergyLookup(allergies, true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Allergy lookup failed for patient {PatientId}", patientId);
            return new AllergyLookup([], false);   // advisory data — degrade gracefully
        }
    }

    private static string? StringOf(JsonElement e, params string[] names)
    {
        foreach (var n in names)
            if (e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(v.GetString()))
                return v.GetString();
        return null;
    }

    private static Guid? GuidOf(JsonElement e, params string[] names)
    {
        foreach (var n in names)
        {
            if (!e.TryGetProperty(n, out var v)) continue;
            if (v.ValueKind != JsonValueKind.String) continue;
            var raw = v.GetString();
            if (string.IsNullOrWhiteSpace(raw)) continue;
            if (Guid.TryParse(raw.Trim('{', '}'), out var g)) return g;
        }
        return null;
    }
}
