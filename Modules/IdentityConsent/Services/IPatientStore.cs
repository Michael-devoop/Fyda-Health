using FaydHealth.Api.Modules.IdentityConsent.Models;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public interface IPatientStore
{
    Task<Patient?> FindByFaydaIdAsync(string faydaId, CancellationToken cancellationToken = default);
    Task<Patient?> GetAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task AddAsync(Patient patient, CancellationToken cancellationToken = default);
    Task<bool> AddIfMissingAsync(Patient patient, CancellationToken cancellationToken = default);
    Task<bool> UpdatePhoneAfterVerificationAsync(Guid patientId, string phone, CancellationToken cancellationToken = default);
}
