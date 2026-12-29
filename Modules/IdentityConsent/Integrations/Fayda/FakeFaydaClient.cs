using FaydHealth.Api.Configuration;
using Microsoft.Extensions.Options;

namespace FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;

public sealed class FakeFaydaClient(IOptions<ConsentOptions> options) : IFaydaClient
{
    private const string LegacyDevVerificationCode = "123456";
    private const string SeededPatientFaydaId = "3078213602903794";
    private const string SeededPatientName = "Almaz Bekele";
    private readonly ConsentOptions _options = options.Value;

    public Uri BuildLoginUrl(string state, string nonce)
    {
        var separator = _options.DevFaydaLoginUrl.Contains('?') ? '&' : '?';
        return new Uri(
            $"{_options.DevFaydaLoginUrl}{separator}state={Uri.EscapeDataString(state)}&nonce={Uri.EscapeDataString(nonce)}");
    }

    public Task<FaydaIdentity> CompleteLoginAsync(string code, string nonce)
    {
        if (!string.Equals(code, _options.DevFaydaCode, StringComparison.Ordinal) &&
            !string.Equals(code, LegacyDevVerificationCode, StringComparison.Ordinal) &&
            !string.Equals(code, $"dev:{nonce}", StringComparison.Ordinal))
        {
            throw new FaydaAuthenticationException("The fake Fayda authorization code is invalid.");
        }

        return Task.FromResult(new FaydaIdentity(SeededPatientFaydaId, SeededPatientName, null));
    }
}
