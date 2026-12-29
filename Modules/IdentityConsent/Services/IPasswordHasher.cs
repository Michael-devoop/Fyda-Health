namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}
