using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;

/// <summary>
/// OpenID Connect authorization-code flow against Fayda's eSignet, with private_key_jwt
/// client authentication and PKCE.
/// </summary>
public sealed class EsignetFaydaClient : IFaydaClient
{
    private const string AssertionType = "urn:ietf:params:oauth:client-assertion-type:jwt-bearer";

    private readonly HttpClient _http;
    private readonly FaydaOptions _options;
    private readonly TimeProvider _time;
    private readonly JsonWebKey _key;
    private readonly string[] _issuers;

    public EsignetFaydaClient(HttpClient http, IOptions<FaydaOptions> options, TimeProvider time)
    {
        _http = http;
        _options = options.Value;
        _time = time;
        _key = new JsonWebKey(Encoding.UTF8.GetString(Convert.FromBase64String(_options.PrivateKey.Trim())));

        var origin = new Uri(_options.TokenEndpoint).GetLeftPart(UriPartial.Authority);
        _issuers = _options.ValidIssuers.Length > 0 ? _options.ValidIssuers : [origin, $"{origin}/v1/esignet"];
    }

    public Uri BuildLoginUrl(string state, string nonce)
    {
        var challenge = Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(CodeVerifier(nonce))));
        var query = new Dictionary<string, string>
        {
            ["response_type"] = "code",
            ["client_id"] = _options.ClientId,
            ["redirect_uri"] = _options.RedirectUri,
            ["scope"] = "openid profile",
            ["acr_values"] = _options.AcrValues,
            ["claims"] = """{"userinfo":{"name":{"essential":true},"phone_number":{"essential":false}},"id_token":{}}""",
            ["state"] = state,
            ["nonce"] = nonce,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256",
        };

        return new Uri(_options.AuthorizationEndpoint + "?" + string.Join(
            "&", query.Select(pair => $"{pair.Key}={Uri.EscapeDataString(pair.Value)}")));
    }

    public async Task<FaydaIdentity> CompleteLoginAsync(string code, string nonce)
    {
        try
        {
            var tokens = await ExchangeCodeAsync(code, nonce);
            var keys = await GetSigningKeysAsync();

            var idToken = await ValidateAsync(tokens.IdToken, keys);
            if (!idToken.TryGetPayloadValue<string>("nonce", out var returnedNonce) || returnedNonce != nonce)
            {
                throw new FaydaAuthenticationException("The Fayda ID token nonce does not match.");
            }

            using var userInfo = await GetUserInfoAsync(tokens.AccessToken, keys);
            var claims = userInfo.RootElement;
            var subject = Text(claims, "sub");
            if (subject is null || subject != idToken.Subject)
            {
                throw new FaydaAuthenticationException("The Fayda user info does not belong to the signed-in subject.");
            }

            var name = Text(claims, "name") ?? Text(claims, "name#en") ?? Text(claims, "name#am")
                ?? throw new FaydaAuthenticationException("Fayda did not return a name.");

            return new FaydaIdentity(subject, name, Text(claims, "phone_number") ?? Text(claims, "phone"));
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException
                                       or ArgumentException or KeyNotFoundException or SecurityTokenException)
        {
            throw new FaydaAuthenticationException($"Fayda sign-in failed: {ex.GetType().Name}.");
        }
    }

    // Derived from the private key, so nothing extra has to be stored between the two steps.
    private string CodeVerifier(string nonce) =>
        Base64UrlEncoder.Encode(HMACSHA256.HashData(Encoding.UTF8.GetBytes(_key.D), Encoding.UTF8.GetBytes(nonce)));

    private async Task<(string IdToken, string AccessToken)> ExchangeCodeAsync(string code, string nonce)
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = _options.RedirectUri,
            ["client_id"] = _options.ClientId,
            ["client_assertion_type"] = AssertionType,
            ["client_assertion"] = CreateClientAssertion(),
            ["code_verifier"] = CodeVerifier(nonce),
        });
        using var response = await _http.PostAsync(_options.TokenEndpoint, content);
        response.EnsureSuccessStatusCode();

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return (json.RootElement.GetProperty("id_token").GetString()!,
            json.RootElement.GetProperty("access_token").GetString()!);
    }

    private string CreateClientAssertion()
    {
        var now = _time.GetUtcNow().UtcDateTime;
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _options.ClientId,
            Audience = _options.TokenEndpoint,
            Claims = new Dictionary<string, object>
            {
                ["sub"] = _options.ClientId,
                ["jti"] = Guid.NewGuid().ToString("N"),
            },
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddMinutes(_options.AssertionMinutes),
            SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.RsaSha256),
        });
    }

    private async Task<IList<SecurityKey>> GetSigningKeysAsync() =>
        new JsonWebKeySet(await _http.GetStringAsync(_options.JwksUri)).GetSigningKeys();

    private async Task<JsonWebToken> ValidateAsync(string token, IList<SecurityKey> keys)
    {
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            IssuerSigningKeys = keys,
            ValidAudience = _options.ClientId,
            ValidIssuers = _issuers,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
        });
        return result.IsValid
            ? (JsonWebToken)result.SecurityToken
            : throw new FaydaAuthenticationException("The Fayda ID token is invalid.");
    }

    /// <summary>eSignet returns user info as a signed JWT; plain JSON is rejected unless explicitly allowed.</summary>
    private async Task<JsonDocument> GetUserInfoAsync(string accessToken, IList<SecurityKey> keys)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, _options.UserInfoEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var body = (await response.Content.ReadAsStringAsync()).Trim();

        if (body.StartsWith('{'))
        {
            return _options.AllowUnverifiedUserInfo
                ? JsonDocument.Parse(body)
                : throw new FaydaAuthenticationException("The Fayda user info is not signed.");
        }

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(body, new TokenValidationParameters
        {
            IssuerSigningKeys = keys,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = false,
        });
        if (!result.IsValid && !_options.AllowUnverifiedUserInfo)
        {
            throw new FaydaAuthenticationException("The Fayda user info signature is invalid.");
        }

        return JsonDocument.Parse(Base64UrlEncoder.Decode(new JsonWebToken(body).EncodedPayload));
    }

    private static string? Text(JsonElement claims, string name) =>
        claims.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String &&
        !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()
            : null;
}
