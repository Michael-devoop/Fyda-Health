namespace FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;

public interface IFaydaClient
{
    Uri BuildLoginUrl(string state, string nonce);
    Task<FaydaIdentity> CompleteLoginAsync(string code, string nonce);
}
