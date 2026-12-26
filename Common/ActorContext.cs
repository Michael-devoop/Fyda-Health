using Microsoft.AspNetCore.Http;

namespace FydaHealth.Api.Common;

public enum ConsentState
{
    Unknown,
    Granted,
    Denied
}

/// <summary>
/// Who is calling, resolved per-request (JWT claims first, then the dev headers
/// X-Actor-Id / X-Role / X-Facility-Id / X-Consent / X-Otp-Verified, then identity
/// fields in the request body). Dev 1 (identity/consent) and Dev 2 (staff/facilities)
/// are not merged on this branch, so there is no token issuer to validate against yet:
/// supplying no role/consent information at all is treated as the legacy dev mode and
/// is audited; an explicitly wrong role, explicit consent refusal, or a consent record
/// in the store that is not active for the target facility always fails closed (403).
/// Authorization:FailClosed defaults to true in appsettings.json; Development overrides
/// it to false for local fake-header development. Unknown role/consent/OTP is then a denial.
/// </summary>
public sealed record ActorContext(string ActorId, string Role, string FacilityId, ConsentState Consent, bool? OtpVerified)
{
    public static readonly ActorContext Legacy = new("", "", "", ConsentState.Unknown, null);

    public bool HasIdentityInfo => !string.IsNullOrWhiteSpace(ActorId) || !string.IsNullOrWhiteSpace(Role)
        || !string.IsNullOrWhiteSpace(FacilityId) || Consent != ConsentState.Unknown || OtpVerified.HasValue;

    public string NormalizedRole => NormalizeRole(Role);

    public bool IsRole(params string[] roles) => roles.Any(role => NormalizedRole == NormalizeRole(role));

    public static string NormalizeRole(string? role)
    {
        var value = new string((role ?? "").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
        return value switch
        {
            "doctor" or "physician" => "Doctor",
            "nurse" => "Nurse",
            "labtechnician" or "laboratorytechnician" or "labtech" => "LabTechnician",
            "admin" or "superadmin" or "superadministrator" => "SuperAdmin",
            "pharmacist" => "Pharmacist",
            "patient" => "Patient",
            "systemintegration" or "system" or "integration" => "SystemIntegration",
            "facilityadmin" => "FacilityAdmin",
            "verificationofficer" => "VerificationOfficer",
            "auditor" => "Auditor",
            "" => "",
            _ => role!.Trim()
        };
    }

    public static ActorContext FromHttp(HttpContext http, params string?[] bodyIds)
    {
        string? Claim(params string[] types) => types.Select(t => http.User.FindFirst(t)?.Value).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
        string? Header(params string[] names) => names.Select(n => http.Request.Headers[n].FirstOrDefault()).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));

        var actorId = Claim("sub", System.Security.Claims.ClaimTypes.NameIdentifier)
            ?? Header("X-Actor-Id", "X-User-Id", "X-Staff-Id", "X-Doctor-Id", "X-Nurse-Id", "X-Technician-Id")
            ?? bodyIds.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? "";
        var role = Claim(System.Security.Claims.ClaimTypes.Role, "role")
            ?? Header("X-Role", "X-Roles") ?? "";
        // X-Role may carry a comma-separated list; keep the first recognised clinical role.
        if (role.Contains(','))
            role = role.Split(',').Select(NormalizeRole).FirstOrDefault(r => r.Length > 0) ?? role;
        var facilityId = Claim("facility_id", "facilityId", "facility")
            ?? Header("X-Facility-Id", "X-Facility") ?? "";

        var consentRaw = Header("X-Consent", "X-Consent-Granted", "X-Has-Consent", "X-Patient-Consent");
        var consent = consentRaw is null ? ConsentState.Unknown : ParseBool(consentRaw) switch
        {
            true => ConsentState.Granted,
            false => ConsentState.Denied,
            _ => ConsentState.Unknown
        };

        var otpRaw = Header("X-Otp-Verified", "X-OTP-Verified");
        bool? otp = otpRaw is null ? null : ParseBool(otpRaw);

        return new ActorContext(actorId.Trim(), role.Trim(), facilityId.Trim(), consent, otp);
    }

    public static bool? ParseBool(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "true" or "1" or "yes" or "granted" or "active" or "verified" => true,
        "false" or "0" or "no" or "denied" or "revoked" or "inactive" => false,
        _ => null
    };

    // An explicit refusal in the body wins over a header grant: on conflict, fail closed.
    public ActorContext WithConsent(bool? granted) => granted switch
    {
        true => this with { Consent = ConsentState.Granted },
        false => this with { Consent = ConsentState.Denied },
        _ => this
    };

    public ActorContext WithOtp(bool? verified) => verified.HasValue ? this with { OtpVerified = verified } : this;
}
