using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace FydaHealth.Api.Tests;

public sealed class EsignetFaydaClientTests
{
    private const string ClientId = "test-client";

    [Fact]
    public void LoginUrlCarriesStateNonceAndPkce()
    {
        var url = new Setup().Client.BuildLoginUrl("state-1", "nonce-1").ToString();

        Assert.StartsWith("https://esignet.ida.fayda.et/authorize?", url);
        Assert.Contains("client_id=test-client", url);
        Assert.Contains("state=state-1", url);
        Assert.Contains("nonce=nonce-1", url);
        Assert.Contains("code_challenge_method=S256", url);
    }

    [Fact]
    public async Task CompleteLoginReturnsTheVerifiedIdentity()
    {
        var setup = new Setup();

        var identity = await setup.Client.CompleteLoginAsync("code-1", "nonce-1");

        Assert.Equal(new FaydaIdentity("subject-1", "Almaz Bekele", "0911223344"), identity);
        Assert.Contains("client_assertion=", setup.TokenRequest);
        Assert.Contains("code_verifier=", setup.TokenRequest);
    }

    [Theory]
    [InlineData("other-nonce", "subject-1", false)]
    [InlineData("nonce-1", "someone-else", false)]
    [InlineData("nonce-1", "subject-1", true)]
    public async Task CompleteLoginRejectsBadResponses(string nonce, string userInfoSubject, bool foreignKey)
    {
        var setup = new Setup { UserInfoSubject = userInfoSubject, ForeignUserInfoKey = foreignKey };

        await Assert.ThrowsAsync<FaydaAuthenticationException>(
            () => setup.Client.CompleteLoginAsync("code-1", nonce));
    }

    private sealed class Setup : HttpMessageHandler
    {
        private readonly RSA _clientKey = RSA.Create(2048);
        private readonly RSA _serverKey = RSA.Create(2048);
        private EsignetFaydaClient? _client;

        public string UserInfoSubject { get; init; } = "subject-1";
        public bool ForeignUserInfoKey { get; init; }
        public string TokenRequest { get; private set; } = "";

        public EsignetFaydaClient Client => _client ??= Create();

        private EsignetFaydaClient Create()
        {
            var p = _clientKey.ExportParameters(true);
            var jwk = JsonSerializer.Serialize(new Dictionary<string, string>
            {
                ["kty"] = "RSA",
                ["n"] = Base64UrlEncoder.Encode(p.Modulus!),
                ["e"] = Base64UrlEncoder.Encode(p.Exponent!),
                ["d"] = Base64UrlEncoder.Encode(p.D!),
                ["p"] = Base64UrlEncoder.Encode(p.P!),
                ["q"] = Base64UrlEncoder.Encode(p.Q!),
                ["dp"] = Base64UrlEncoder.Encode(p.DP!),
                ["dq"] = Base64UrlEncoder.Encode(p.DQ!),
                ["qi"] = Base64UrlEncoder.Encode(p.InverseQ!),
            });
            var options = new FaydaOptions
            {
                ClientId = ClientId,
                PrivateKey = Convert.ToBase64String(Encoding.UTF8.GetBytes(jwk)),
            };
            return new EsignetFaydaClient(new HttpClient(this), Options.Create(options), TimeProvider.System);
        }

        private string Sign(RSA key, Dictionary<string, object> claims) =>
            new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = "https://esignet.ida.fayda.et",
                Audience = ClientId,
                Claims = claims,
                Expires = DateTime.UtcNow.AddMinutes(5),
                SigningCredentials = new SigningCredentials(
                    new RsaSecurityKey(key) { KeyId = "server" }, SecurityAlgorithms.RsaSha256),
            });

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            string body;
            if (path.EndsWith("/token"))
            {
                TokenRequest = await request.Content!.ReadAsStringAsync(cancellationToken);
                body = JsonSerializer.Serialize(new
                {
                    access_token = "access",
                    id_token = Sign(_serverKey, new() { ["sub"] = "subject-1", ["nonce"] = "nonce-1" }),
                });
            }
            else if (path.EndsWith("jwks.json"))
            {
                var p = _serverKey.ExportParameters(false);
                body = JsonSerializer.Serialize(new
                {
                    keys = new[]
                    {
                        new { kty = "RSA", kid = "server", use = "sig", n = Base64UrlEncoder.Encode(p.Modulus!), e = Base64UrlEncoder.Encode(p.Exponent!) },
                    },
                });
            }
            else
            {
                using var other = RSA.Create(2048);
                body = Sign(ForeignUserInfoKey ? other : _serverKey, new()
                {
                    ["sub"] = UserInfoSubject,
                    ["name"] = "Almaz Bekele",
                    ["phone_number"] = "0911223344",
                });
            }

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) };
        }
    }
}
