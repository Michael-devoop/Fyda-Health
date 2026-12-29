using System.Collections.Concurrent;
using FaydHealth.Api.Modules.IdentityConsent.Models;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public sealed class InMemoryPatientStore : IPatientStore
{
    private readonly ConcurrentDictionary<Guid, Patient> _patients = new();

    public Task<Patient?> FindByFaydaIdAsync(string faydaId, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeFaydaId(faydaId);
        return Task.FromResult(_patients.Values.FirstOrDefault(
            patient => string.Equals(NormalizeFaydaId(patient.FaydaId), normalized, StringComparison.Ordinal)));
    }

    public Task<Patient?> GetAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        _patients.TryGetValue(patientId, out var patient);
        return Task.FromResult(patient);
    }

    public async Task AddAsync(Patient patient, CancellationToken cancellationToken = default)
    {
        await AddIfMissingAsync(patient, cancellationToken);
    }

    public Task<bool> AddIfMissingAsync(Patient patient, CancellationToken cancellationToken = default)
    {
        patient.NormalizedFaydaId = NormalizeFaydaId(patient.FaydaId);
        return Task.FromResult(_patients.TryAdd(patient.Id, patient));
    }

    public Task<bool> UpdatePhoneAfterVerificationAsync(Guid patientId, string phone, CancellationToken cancellationToken = default)
    {
        if (!_patients.TryGetValue(patientId, out var patient))
        {
            return Task.FromResult(false);
        }

        patient.Phone = phone;
        return Task.FromResult(true);
    }

    public static string NormalizeFaydaId(string faydaId) => IdentityNormalization.NormalizeFaydaId(faydaId);
}
