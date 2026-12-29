using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using Xunit;

namespace FaydHealth.Api.Tests;

public sealed class PatientStoreTests
{
    [Fact]
    public async Task UpdatePhoneAfterVerificationChangesOnlyThePhone()
    {
        var store = new InMemoryPatientStore();
        var patient = new Patient
        {
            FaydaId = "3078213602903794",
            FullName = "Almaz Bekele",
            DateOfBirth = new DateOnly(1992, 3, 11),
            Sex = "Female",
            Phone = "0911223344",
            Region = "Addis Ababa"
        };
        await store.AddAsync(patient);

        var updated = await store.UpdatePhoneAfterVerificationAsync(patient.Id, "0911998877");
        var stored = await store.GetAsync(patient.Id);

        Assert.True(updated);
        Assert.NotNull(stored);
        Assert.Equal("0911998877", stored.Phone);
        Assert.Equal("Almaz Bekele", stored.FullName);
    }

    [Fact]
    public async Task UpdatePhoneAfterVerificationReturnsFalseForUnknownPatient()
    {
        var store = new InMemoryPatientStore();

        var updated = await store.UpdatePhoneAfterVerificationAsync(Guid.NewGuid(), "0911998877");

        Assert.False(updated);
    }
}
