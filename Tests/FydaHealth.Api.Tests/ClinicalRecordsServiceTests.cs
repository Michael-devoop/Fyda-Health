using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.Intake.Models;
using FydaHealth.Api.Modules.Laboratory.Models;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using Xunit;

namespace FydaHealth.Api.Tests;

public sealed class ClinicalRecordsServiceTests
{
    [Fact]
    public void NoteAndAddendum_PreserveOriginalContent()
    {
        var (store, service, encounter) = CreateSut();
        var note = service.CreateEntry(encounter.EncounterId, new CreateClinicalEntryRequest { Type = "Progress", Content = "Original", AuthorId = "doctor-1", FacilityId = "facility-1" }, "127.0.0.1");
        service.CreateAddendum(note.EntryId, new CreateAddendumRequest { Content = "Correction", AuthorId = "doctor-1", FacilityId = "facility-1" }, "127.0.0.1");

        Assert.Equal("Original", service.GetEntry(note.EntryId, "127.0.0.1").Content);
        Assert.Single(service.GetAddenda(note.EntryId, "127.0.0.1"));
        Assert.Equal("Original", store.ClinicalEntries.Single().Content);
    }

    [Fact]
    public void LabResult_IsImmutableAndCannotBeSubmittedTwice()
    {
        var (store, service, encounter) = CreateSut();
        var order = service.CreateLabOrder(encounter.EncounterId, new CreateLabOrderRequest { DoctorId = "doctor-1", Test = "CBC" }, "127.0.0.1");
        service.SubmitLabResult(order.OrderId, new SubmitLabResultRequest { TechnicianId = "tech-1", Value = "Normal", Unit = "x", RefRange = "Normal" }, "127.0.0.1");

        var exception = Assert.Throws<ClinicalRecordException>(() => service.SubmitLabResult(order.OrderId, new SubmitLabResultRequest { TechnicianId = "tech-1", Value = "Changed", Unit = "x", RefRange = "Normal" }, "127.0.0.1"));
        Assert.Equal(409, exception.StatusCode);
        Assert.Equal(EncounterStatus.AwaitingDoctor, store.Encounters.Single().Status);
    }

    [Fact]
    public void Search_FiltersByFaydaAndFacility()
    {
        var (_, service, encounter) = CreateSut();
        service.CreateEntry(encounter.EncounterId, new CreateClinicalEntryRequest { Type = "Diagnosis", Content = "Finding", AuthorId = "doctor-1", FacilityId = "facility-1" }, "127.0.0.1");

        var result = service.SearchRecords("FAYDA-00000001", null, "facility-1", "doctor-1", "ClinicalEntry", null, null, 1, 10);

        Assert.Single(result.Items);
    }

    [Fact]
    public async Task ConcurrentWrites_PreserveAuditChain()
    {
        var (_, service, encounter) = CreateSut();
        await Task.WhenAll(Enumerable.Range(0, 25).Select(index => Task.Run(() => service.CreateEntry(encounter.EncounterId, new CreateClinicalEntryRequest { Type = "Observation", Content = $"Entry {index}", AuthorId = "doctor-1", FacilityId = "facility-1" }, "127.0.0.1"))));

        Assert.True(service.VerifyAuditChain());
    }

    private static (InMemoryStore Store, IClinicalRecordsService Service, EncounterDto Encounter) CreateSut()
    {
        var store = new InMemoryStore();
        var patient = new Patient { FaydaId = "FAYDA-00000001", FullName = "Test Patient", DateOfBirth = new DateOnly(1990, 1, 1), Sex = "Other", Phone = "1234567890", Region = "Test" };
        store.Patients.Add(patient);
        var service = new ClinicalRecordsService(store);
        return (store, service, service.CreateEncounter(new CreateEncounterRequest { PatientId = patient.PatientId, DoctorId = "doctor-1", FacilityId = "facility-1" }));
    }
}
