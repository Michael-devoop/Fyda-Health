using FydaHealth.Api.Common;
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
    private const string Facility2 = "22222222-2222-2222-2222-222222222222";
    private const string Ip = "127.0.0.1";

    [Fact]
    public async Task NoteAndAddendum_PreserveOriginalContent()
    {
        var sut = await CreateSut();
        var note = await sut.Service.CreateEntry(sut.Encounter.EncounterId, new CreateClinicalEntryRequest { Type = "Progress", Content = "Original", AuthorId = "doctor-1", FacilityId = Facility1 }, Doctor(), "127.0.0.1");
        await sut.Service.CreateAddendum(note.EntryId, new CreateAddendumRequest { Content = "Correction", AuthorId = "doctor-1", FacilityId = Facility1 }, Doctor(), "127.0.0.1");

        Assert.Equal("Original", (await sut.Service.GetEntry(note.EntryId, Doctor(), Ip)).Content);
        Assert.Single(await sut.Service.GetAddenda(note.EntryId, Doctor(), Ip));
        Assert.Equal("Original", Assert.Single(await sut.Factory.AllAsync<ClinicalEntry>()).Content);
    }

    [Fact]
    public async Task LabResult_IsImmutableAndCannotBeSubmittedTwice()
    {
        var sut = await CreateSut();
        var order = await sut.Service.CreateLabOrder(sut.Encounter.EncounterId, new CreateLabOrderRequest { DoctorId = "doctor-1", Test = "CBC" }, Doctor(), "127.0.0.1");
        await sut.Service.SubmitLabResult(order.OrderId, new SubmitLabResultRequest { TechnicianId = "tech-1", Value = "Normal", Unit = "x", RefRange = "Normal" }, LabTech(), "127.0.0.1");

        var exception = await Assert.ThrowsAsync<ClinicalRecordException>(() => sut.Service.SubmitLabResult(order.OrderId, new SubmitLabResultRequest { TechnicianId = "tech-1", Value = "Changed", Unit = "x", RefRange = "Normal" }, LabTech(), "127.0.0.1"));
        Assert.Equal(409, exception.StatusCode);
        Assert.Equal(EncounterStatus.AwaitingDoctor, Assert.Single(await sut.Factory.AllAsync<Encounter>()).Status);
        var notifications = await sut.Factory.AllAsync<ClinicalNotification>();
        Assert.Contains(notifications, n => n.RecipientId == "doctor-1" && n.Type == NotificationType.LabResultReady);
    }

    [Fact]
    public async Task Search_FiltersByFaydaAndFacility()
    {
        var sut = await CreateSut();
        await sut.Service.CreateEntry(sut.Encounter.EncounterId, new CreateClinicalEntryRequest { Type = "Diagnosis", Content = "Finding", AuthorId = "doctor-1", FacilityId = Facility1 }, Doctor(), "127.0.0.1");

        var result = await sut.Service.SearchRecords("FAYDA-00000001", null, Facility1, "doctor-1", "ClinicalEntry", null, null, 1, 10, Doctor(), Ip);

        Assert.Single(result.Items);
    }

    [Fact]
    public async Task LegacyReads_RequireRoleFacilityAndConsent()
    {
        var sut = await CreateSut();
        var note = await sut.Service.CreateEntry(sut.Encounter.EncounterId, new CreateClinicalEntryRequest { Type = "Progress", Content = "Original", AuthorId = "doctor-1", FacilityId = Facility1 }, Doctor(), Ip);
        var otherFacility = new ActorContext("doctor-2", "Doctor", Facility2, ConsentState.Granted, null);
        var missingFacility = new ActorContext("doctor-1", "Doctor", "", ConsentState.Granted, null);
        var receptionist = new ActorContext("receptionist-1", "Receptionist", Facility1, ConsentState.Granted, null);
        var denied = new ActorContext("doctor-1", "Doctor", Facility1, ConsentState.Denied, null);

        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() => sut.Service.GetEntries(sut.Encounter.EncounterId, otherFacility, Ip))).StatusCode);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() => sut.Service.GetEntry(note.EntryId, missingFacility, Ip))).StatusCode);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() => sut.Service.GetEntries(sut.Encounter.EncounterId, receptionist, Ip))).StatusCode);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() => sut.Service.GetAddenda(note.EntryId, denied, Ip))).StatusCode);
        Assert.Equal("Original", (await sut.Service.GetEntry(note.EntryId, LabTech(), Ip)).Content);
    }

    [Fact]
    public async Task LegacySearch_EnforcesFacilityScopeAndConsent()
    {
        var sut = await CreateSut();
        await sut.Service.CreateEntry(sut.Encounter.EncounterId, new CreateClinicalEntryRequest { Type = "Diagnosis", Content = "Finding", AuthorId = "doctor-1", FacilityId = Facility1 }, Doctor(), Ip);

        var result = await sut.Service.SearchRecords("FAYDA-00000001", null, Facility1, "doctor-1", "ClinicalEntry", null, null, 1, 10, Doctor(), Ip);
        Assert.Single(result.Items);

        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            sut.Service.SearchRecords("FAYDA-00000001", null, Facility2, null, null, null, null, 1, 10, Doctor(), Ip))).StatusCode);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            sut.Service.SearchRecords("FAYDA-00000001", null, Facility1, null, null, null, null, 1, 10,
                new ActorContext("doctor-1", "Doctor", Facility1, ConsentState.Denied, null), Ip))).StatusCode);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            sut.Service.SearchRecords("FAYDA-00000001", null, Facility1, null, null, null, null, 1, 10,
                new ActorContext("receptionist-1", "Receptionist", Facility1, ConsentState.Granted, null), Ip))).StatusCode);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            sut.Service.SearchRecords("FAYDA-00000001", null, Facility1, null, null, null, null, 1, 10,
                new ActorContext("doctor-1", "Doctor", "", ConsentState.Granted, null), Ip))).StatusCode);

        var empty = await sut.Service.SearchRecords("FAYDA-00000001", null, Facility2, null, null, null, null, 1, 10,
            new ActorContext("doctor-2", "Doctor", Facility2, ConsentState.Granted, null), Ip);
        Assert.Empty(empty.Items);
    }

    [Fact]
    public async Task LegacyEncounterAndCancel_RequireRoleFacilityAndConsent()
    {
        var sut = await CreateSut();
        var order = await sut.Service.CreateLabOrder(sut.Encounter.EncounterId,
            new CreateLabOrderRequest { DoctorId = "doctor-1", Test = "CBC" }, Doctor(), Ip);
        var request = new CreateEncounterRequest { PatientId = sut.Encounter.PatientId, DoctorId = "doctor-1", FacilityId = Facility1 };

        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            sut.Service.CreateEncounter(request, new ActorContext("nurse-1", "Nurse", Facility1, ConsentState.Granted, null), Ip))).StatusCode);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            sut.Service.CreateEncounter(request, new ActorContext("doctor-1", "Doctor", Facility2, ConsentState.Granted, null), Ip))).StatusCode);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            sut.Service.CreateEncounter(request, new ActorContext("doctor-1", "Doctor", Facility1, ConsentState.Denied, null), Ip))).StatusCode);

        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() => sut.Service.CancelLabOrder(order.OrderId, LabTech(), Ip))).StatusCode);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            sut.Service.CancelLabOrder(order.OrderId, new ActorContext("doctor-1", "Doctor", Facility2, ConsentState.Granted, null), Ip))).StatusCode);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            sut.Service.CancelLabOrder(order.OrderId, new ActorContext("doctor-2", "Doctor", Facility1, ConsentState.Granted, null), Ip))).StatusCode);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            sut.Service.CancelLabOrder(order.OrderId, new ActorContext("doctor-1", "Doctor", Facility1, ConsentState.Denied, null), Ip))).StatusCode);

        var cancelled = await sut.Service.CancelLabOrder(order.OrderId, Doctor(), Ip);
        Assert.Equal(LabOrderStatus.Cancelled, cancelled.Status);
    }

    [Fact]
    public async Task AnonymousActor_FailsClosed()
    {
        var sut = await CreateSut();
        var anonymous = new ActorContext("", "", "", ConsentState.Unknown, null);

        var exception = await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            sut.Service.FindPatientByFaydaId("FAYDA-00000001", anonymous, "127.0.0.1"));

        Assert.Equal(403, exception.StatusCode);
    }

    [Fact]
    public async Task ConcurrentWrites_PreserveAuditChain()
    {
        var sut = await CreateSut();
        await Task.WhenAll(Enumerable.Range(0, 25).Select(index => sut.Service.CreateEntry(sut.Encounter.EncounterId, new CreateClinicalEntryRequest { Type = "Observation", Content = $"Entry {index}", AuthorId = "doctor-1", FacilityId = Facility1 }, Doctor(), "127.0.0.1")));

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
            new ConsentGrantChecker(grants, TimeProvider.System),
            new TestMedicationReadService(),
            TimeProvider.System);
        var encounter = await service.CreateEncounter(new CreateEncounterRequest { PatientId = patient.Id, DoctorId = "doctor-1", FacilityId = Facility1 }, Doctor(), Ip);
        return new Sut(service, factory, encounter);
    }

    private static ActorContext Doctor() => new("doctor-1", "Doctor", Facility1, ConsentState.Granted, null);

    private static ActorContext LabTech() => new("tech-1", "LabTechnician", Facility1, ConsentState.Granted, null);

    private sealed record Sut(IClinicalRecordsService Service, TestClinicalDbFactory Factory, EncounterDto Encounter);
}
