namespace FaydHealth.Api.Modules.IdentityConsent.Services;

/// <summary>
/// Normalization shared by the in-memory and PostgreSQL stores so lookups agree on
/// digits-only Fayda IDs and phone numbers.
/// </summary>
public static class IdentityNormalization
{
    public static string NormalizeFaydaId(string faydaId) =>
        new(faydaId.Where(char.IsAsciiDigit).ToArray());

    public static string NormalizePhone(string phoneNumber) =>
        new(phoneNumber.Where(char.IsAsciiDigit).ToArray());
}
