using System.Security.Cryptography;
using System.Text;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

/// <summary>
/// One-time invite and interim temporary-password helpers. Only hashes are persisted;
/// plaintext secrets leave the server exactly once (SMS invite or admin fallback response).
/// </summary>
public static class StaffOnboarding
{
    public static readonly TimeSpan InviteLifetime = TimeSpan.FromHours(24);
    public static readonly TimeSpan TemporaryPasswordLifetime = TimeSpan.FromHours(24);

    public static string GenerateInviteCode() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(8));

    public static string GenerateTemporaryPassword()
    {
        var body = Convert.ToBase64String(RandomNumberGenerator.GetBytes(18))
            .Replace('+', 'A')
            .Replace('/', 'B')
            .TrimEnd('=');
        return $"{body}!aA9";
    }

    public static string HashSecret(string secret) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret.Trim())));

    public static bool VerifySecret(string secret, string? expectedHash)
    {
        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(expectedHash))
        {
            return false;
        }

        var actual = Encoding.UTF8.GetBytes(HashSecret(secret));
        var expected = Encoding.UTF8.GetBytes(expectedHash);
        return actual.Length == expected.Length &&
               CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
