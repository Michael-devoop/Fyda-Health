namespace FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;

public sealed class FakeFaydaClient : IFaydaClient
{
    public Uri BuildLoginUrl(string state, string nonce)
    {
        var query = $"state={Uri.EscapeDataString(state)}&nonce={Uri.EscapeDataString(nonce)}";
        return new Uri($"https://fayda.invalid/authorize?{query}");
    }

    public Task<FaydaIdentity> CompleteLoginAsync(string code, string nonce)
    {
        if (!string.Equals(code, $"dev:{nonce}", StringComparison.Ordinal))
        {
            throw new FaydaAuthenticationException("The fake Fayda authorization code is invalid.");
        }

        return Task.FromResult(new FaydaIdentity($"dev-patient-{nonce}", "Development Patient", null));
    }
}
