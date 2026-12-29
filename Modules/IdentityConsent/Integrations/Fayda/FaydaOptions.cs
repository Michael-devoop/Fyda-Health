namespace FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;

/// <summary>Settings for the real Fayda (eSignet) client. Keep PrivateKey in user secrets or an environment variable.</summary>
public sealed class FaydaOptions
{
    public const string SectionName = "Fayda";

    public string ClientId { get; set; } = "";
    /// <summary>The RSA private key as a base64-encoded JWK.</summary>
    public string PrivateKey { get; set; } = "";
    public string RedirectUri { get; set; } = "http://localhost:3000/callback";
    public string AuthorizationEndpoint { get; set; } = "https://esignet.ida.fayda.et/authorize";
    public string TokenEndpoint { get; set; } = "https://esignet.ida.fayda.et/v1/esignet/oauth/v2/token";
    public string UserInfoEndpoint { get; set; } = "https://esignet.ida.fayda.et/v1/esignet/oidc/userinfo";
    public string JwksUri { get; set; } = "https://esignet.ida.fayda.et/v1/esignet/oauth/.well-known/jwks.json";
    public string[] ValidIssuers { get; set; } = [];
    public string AcrValues { get; set; } = "mosip:idp:acr:generated-code";
    public int AssertionMinutes { get; set; } = 15;
    /// <summary>Sandbox only: accept a userinfo response signed with a key that is not in the published JWKS.</summary>
    public bool AllowUnverifiedUserInfo { get; set; }
}
