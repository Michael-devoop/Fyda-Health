using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FydaHealth.Api.Modules.Intake.Models;
using FydaHealth.Api.Modules.Laboratory.Models;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Authorization.Consent;
using Xunit;

namespace FydaHealth.Api.Tests;

public sealed class ClinicalRecordsServiceTests
{
    private const string Facility1 = "11111111-1111-1111-1111-111111111111";

    [Fact]
    public async Task NoteAndAddendum_PreserveOriginalContent()
    {
        var sut = await CreateSut();
        var note = await sut.Service.CreateEntry(sut.Encounter.EncounterId, new CreateClinicalEntryRequest { Type = "Progress", Content = "Original", AuthorId = "doctor-1", FacilityId = Facility1 }, "127.0.0.1");
        await sut.Service.CreateAddendum(note.EntryId, new CreateAddendumRequest { Content = "Correction", AuthorId = "doctor-1", FacilityId = Facility1 }, "127.0.0.1");

        Assert.Equal("Original", (await sut.Service.GetEntry(note.EntryId, "127.0.0.1")).Content);
        Assert.Single(await sut.Service.GetAddenda(note.EntryId, "127.0.0.1"));
        Assert.Equal("Original", Assert.Single(await sut.Factory.AllAsync<ClinicalEntry>()).Content);
    }

    [Fact]
    public async Task LabResult_IsImmutableAndCannotBeSubmittedTwice()
    {
        var sut = await CreateSut();
        var order = await sut.Service.CreateLabOrder(sut.Encounter.EncounterId, new CreateLabOrderRequest { DoctorId = "doctor-1", Test = "CBC" }, "127.0.0.1");
        await sut.Service.SubmitLabResult(order.OrderId, new SubmitLabResultRequest { TechnicianId = "tech-1", Value = "Normal", Unit = "x", RefRange = "Normal" }, "127.0.0.1");

        var exception = await Assert.ThrowsAsync<ClinicalRecordException>(() => sut.Service.SubmitLabResult(order.OrderId, new SubmitLabResultRequest { TechnicianId = "tech-1", Value = "Changed", Unit = "x", RefRange = "Normal" }, "127.0.0.1"));
        Assert.Equal(409, exception.StatusCode);
        Assert.Equal(EncounterStatus.AwaitingDoctor, Assert.Single(await sut.Factory.AllAsync<Encounter>()).Status);
        var notifications = await sut.Factory.AllAsync<ClinicalNotification>();
        Assert.Contains(notifications, n => n.RecipientId == "doctor-1" && n.Type == NotificationType.LabResultReady);
    }

    [Fact]
    public async Task Search_FiltersByFaydaAndFacility()
    {
        var sut = await CreateSut();
        await sut.Service.CreateEntry(sut.Encounter.EncounterId, new CreateClinicalEntryRequest { Type = "Diagnosis", Content = "Finding", AuthorId = "doctor-1", FacilityId = Facility1 }, "127.0.0.1");

        var result = await sut.Service.SearchRecords("FAYDA-00000001", null, Facility1, "doctor-1", "ClinicalEntry", null, null, 1, 10);

        Assert.Single(result.Items);
    }

    [Fact]
    public async Task ConcurrentWrites_PreserveAuditChain()
    {
        var sut = await CreateSut();
        await Task.WhenAll(Enumerable.Range(0, 25).Select(index => sut.Service.CreateEntry(sut.Encounter.EncounterId, new CreateClinicalEntryRequest { Type = "Observation", Content = $"Entry {index}", AuthorId = "doctor-1", FacilityId = Facility1 }, "127.0.0.1")));

        Assert.True(await sut.Service.VerifyAuditChain());
        var entries = await sut.Factory.AllAsync<ClinicalEntry>();
        Assert.Equal(25, entries.Count);
        Assert.Equal(Enumerable.Range(1, 25).Select(i => (long)i), entries.Select(entry => entry.Sequence).OrderBy(value => value));
    }

    private static async Task<Sut> CreateSut()
    {
        var factory = TestClinicalDbFactory.Create();
        var patients = new InMemoryPatientStore();
        var patient = new Patient
        {
            FaydaId = "FAYDA-00000001",
            FullName = "Test Patient",
            DateOfBirth = new DateOnly(1990, 1, 1),
            Sex = "Other",
            Phone = "1234567890",
            Region = "Test"
        };
        await patients.AddAsync(patient);
        var grants = new InMemoryConsentGrantStore();
        var service = new ClinicalRecordsService(
            factory,
            TestLaboratoryDbFactory.Create(),
            patients,
            new DevelopmentConsentChecker(grants, TimeProvider.System),
            new TestMedicationReadService(),
            TimeProvider.System);
        var encounter = await service.CreateEncounter(new CreateEncounterRequest { PatientId = patient.Id, DoctorId = "doctor-1", FacilityId = Facility1 });
        return new Sut(service, factory, encounter);
    }

    private sealed record Sut(IClinicalRecordsService Service, TestClinicalDbFactory Factory, EncounterDto Encounter);
}
