using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.Intake.Models;
using FydaHealth.Api.Modules.Laboratory.Models;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FaydaHealth.Prescriptions.Services;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Authorization.Consent;
using Xunit;

namespace FydaHealth.Api.Tests;

public sealed class Dev3ClinicalTests
{
    private const string Ip = "127.0.0.1";
    private const string Facility1 = "11111111-1111-1111-1111-111111111111";
    private const string Facility2 = "22222222-2222-2222-2222-222222222222";

    [Fact]
    public async Task Intake_CreatesFacilityHistoryOnce_AndRefusesWithoutOtpConsentOrWrongRole()
    {
        var sut = await CreateSut();
        var service = sut.Service;
        var patient = sut.Patient;

        var first = await service.OpenVisit(IntakeRequest(patient, Facility1), Nurse(Facility1), Ip);
        Assert.True(first.IsNewFacilityHistory);
        Assert.True(first.OtpVerified);
        Assert.True(first.FacilityHistoryId is not null);

        var second = await service.OpenVisit(IntakeRequest(patient, Facility1), Nurse(Facility1), Ip);
        Assert.False(second.IsNewFacilityHistory);
        Assert.Equal(first.FacilityHistoryId, second.FacilityHistoryId);
        Assert.Single(await sut.Factory.AllAsync<FacilityHistory>());

        var otherFacility = await service.OpenVisit(IntakeRequest(patient, Facility2), Nurse(Facility2), Ip);
        Assert.True(otherFacility.IsNewFacilityHistory);
        Assert.Equal(2, (await sut.Factory.AllAsync<FacilityHistory>()).Count);

        // Lab technicians attach results to existing visits; they cannot open one (FR-411).
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            service.OpenVisit(IntakeRequest(patient, Facility1), LabTech(Facility1), Ip))).StatusCode);
        // Explicit OTP refusal and explicit consent refusal.
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            service.OpenVisit(IntakeRequest(patient, Facility1, otpVerified: false), Nurse(Facility1), Ip))).StatusCode);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            service.OpenVisit(IntakeRequest(patient, Facility1, consent: false), Nurse(Facility1), Ip))).StatusCode);
        // Fayda mismatch (FR-414) and unknown patient.
        var mismatched = IntakeRequest(patient, Facility1);
        mismatched.FaydaId = "FAYDA-99999999";
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            service.OpenVisit(mismatched, Nurse(Facility1), Ip))).StatusCode);
        Assert.Equal(404, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            service.OpenVisit(new OpenVisitRequest { FaydaId = "FAYDA-00000042", FacilityId = Facility1, Reason = "x", OtpCode = "123456" }, Nurse(Facility1), Ip))).StatusCode);
    }

    [Fact]
    public async Task Intake_RevokedConsentRecord_DeniesEvenWhenCallerAssertsConsent()
    {
        var sut = await CreateSut();
        await AddGrantAsync(sut, Facility1, ConsentStatus.Revoked);

        var ex = await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            sut.Service.OpenVisit(IntakeRequest(sut.Patient, Facility1), Nurse(Facility1), Ip));
        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task VitalsRouteAndQueue_RecordVitals_RouteNotifiesDoctor_QueueIsDoctorScoped()
    {
        var sut = await CreateSut();
        var service = sut.Service;
        var visit = await service.OpenVisit(IntakeRequest(sut.Patient, Facility1), Nurse(Facility1), Ip);

        var vitals = await service.RecordVitals(visit.VisitId, new RecordVitalsRequest
        {
            WeightKg = 70m, HeightCm = 175m, BloodPressure = "120/80", Temperature = 36.6m, Pulse = 72, SpO2 = 98m
        }, Nurse(Facility1), Ip);
        Assert.Equal(120, vitals.SystolicMmHg);
        Assert.Equal("120/80", vitals.BloodPressure);

        Assert.Equal(400, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.RecordVitals(visit.VisitId,
            new RecordVitalsRequest { OxygenSaturationPct = 140m }, Nurse(Facility1), Ip))).StatusCode);
        Assert.Equal(400, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.RecordVitals(visit.VisitId,
            new RecordVitalsRequest { BpSystolic = 80, BpDiastolic = 120 }, Nurse(Facility1), Ip))).StatusCode);

        // Only a nurse routes (per endpoint table), even though a doctor opened nothing here.
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.RouteVisit(visit.VisitId,
            new RouteVisitRequest { DoctorId = "doctor-1" }, Doctor("doctor-1", Facility1), Ip))).StatusCode);

        var routed = await service.RouteVisit(visit.VisitId, new RouteVisitRequest { DoctorId = "doctor-1" }, Nurse(Facility1), Ip);
        Assert.Equal(EncounterStatus.InQueue, routed.Status);
        Assert.Contains(sut.Store.Notifications, n => n.RecipientId == "doctor-1" && n.Type == NotificationType.DoctorQueue);

        var queue = await service.GetDoctorQueue("doctor-1", Doctor("doctor-1", Facility1), Ip);
        var item = Assert.Single(queue);
        Assert.Equal(visit.VisitId, item.VisitId);
        Assert.Equal(120, item.LatestVitals?.SystolicMmHg);

        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            service.GetDoctorQueue("doctor-1", Doctor("doctor-2", Facility1), Ip))).StatusCode);
        Assert.Empty(await service.GetDoctorQueue("doctor-9", Doctor("doctor-9", Facility1), Ip));
    }

    [Fact]
    public async Task Entries_Icd10AndAllergies_AppendOnly_SealBlocksNewEntriesButAllowsAddenda()
    {
        var sut = await CreateSut();
        var service = sut.Service;
        var visit = await OpenRoutedVisit(sut, "doctor-1");

        var entry = await service.CreateEntry(visit.VisitId, new CreateClinicalEntryRequest
        {
            Type = "Diagnosis",
            DiagnosisCode = "j06.9",
            DiagnosisDescription = "Acute upper respiratory infection",
            Allergies = ["penicillin"],
            Procedures = ["general examination"]
        }, Doctor("doctor-1", Facility1), Ip);
        Assert.Equal("J06.9", entry.DiagnosisCode);
        Assert.Contains("penicillin", entry.Allergies);

        Assert.Equal(400, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.CreateEntry(visit.VisitId,
            new CreateClinicalEntryRequest { Type = "Diagnosis", DiagnosisCode = "NOT-A-CODE" }, Doctor("doctor-1", Facility1), Ip))).StatusCode);
        // Cross-facility doctor is refused before any data is returned or written.
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.CreateEntry(visit.VisitId,
            new CreateClinicalEntryRequest { Type = "Note", Content = "x" }, Doctor("doctor-1", Facility2), Ip))).StatusCode);

        var addendum = await service.CreateAddendum(entry.EntryId, new CreateAddendumRequest
        {
            Content = "Allergy updated: penicillin (anaphylaxis).", Reason = "correction"
        }, Doctor("doctor-1", Facility1), Ip);
        Assert.Equal(entry.EntryId, addendum.TargetEntryId);
        var detail = await service.GetVisit(visit.VisitId, Doctor("doctor-1", Facility1), Ip);
        Assert.Equal("Acute upper respiratory infection", detail.Entries.Single(e => e.EntryId == entry.EntryId).DiagnosisDescription);

        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.SealVisit(visit.VisitId,
            new SealVisitRequest(), Doctor("doctor-2", Facility1), Ip))).StatusCode);
        var sealedVisit = await service.SealVisit(visit.VisitId, new SealVisitRequest(), Doctor("doctor-1", Facility1), Ip);
        Assert.Equal(EncounterStatus.Closed, sealedVisit.Status);
        Assert.NotNull(sealedVisit.SealedAt);

        Assert.Equal(409, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.CreateEntry(visit.VisitId,
            new CreateClinicalEntryRequest { Type = "Note", Content = "late" }, Doctor("doctor-1", Facility1), Ip))).StatusCode);
        Assert.Equal(409, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.SealVisit(visit.VisitId,
            new SealVisitRequest(), Doctor("doctor-1", Facility1), Ip))).StatusCode);
        // Corrections still arrive as addenda after sealing (FR-404).
        await service.CreateAddendum(entry.EntryId, new CreateAddendumRequest { Content = "Post-seal clarification." }, Doctor("doctor-1", Facility1), Ip);
    }

    [Fact]
    public async Task Laboratory_OrderResultCorrection_LeavesDoctorEntriesUnchanged()
    {
        var sut = await CreateSut();
        var service = sut.Service;
        var visit = await OpenRoutedVisit(sut, "doctor-1");
        var entry = await service.CreateEntry(visit.VisitId,
            new CreateClinicalEntryRequest { Type = "Note", Content = "doctor note" }, Doctor("doctor-1", Facility1), Ip);

        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.CreateLabOrder(visit.VisitId,
            new CreateLabOrderRequest { DoctorId = "doctor-2", Test = "CBC" }, Doctor("doctor-2", Facility1), Ip))).StatusCode);

        var order = await service.CreateLabOrder(visit.VisitId,
            new CreateLabOrderRequest { DoctorId = "doctor-1", Test = "CBC" }, Doctor("doctor-1", Facility1), Ip);
        // A doctor cannot submit the result; a technician cannot have created the visit (covered above).
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.SubmitLabResult(order.OrderId,
            new SubmitLabResultRequest { Value = "x", Unit = "g/dL", RefRange = "12-16" }, Doctor("doctor-1", Facility1), Ip))).StatusCode);

        var result = await service.SubmitLabResult(order.OrderId,
            new SubmitLabResultRequest { Value = "13.1", Unit = "g/dL", RefRange = "12-16" }, LabTech(Facility1), Ip);
        Assert.Equal(EncounterStatus.AwaitingDoctor, (await sut.Factory.AllAsync<Encounter>()).Single(v => v.EncounterId == visit.VisitId).Status);
        Assert.Equal("doctor note", (await sut.Factory.AllAsync<ClinicalEntry>()).Single(e => e.EntryId == entry.EntryId).Content);
        Assert.Single(await sut.Factory.AllAsync<ClinicalEntry>());

        Assert.Equal(409, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.SubmitLabResult(order.OrderId,
            new SubmitLabResultRequest { Value = "0", Unit = "g/dL", RefRange = "12-16" }, LabTech(Facility1), Ip))).StatusCode);

        var correction = await service.CreateLabResultCorrection(result.LabId, new CreateLabResultCorrectionRequest
        {
            Value = "13.4", Unit = "g/dL", RefRange = "12-16", Reason = "hemolyzed sample re-run"
        }, LabTech(Facility1), Ip);
        Assert.Equal(result.LabId, correction.CorrectionOfResultId);
        Assert.Equal("13.1", (await sut.LabFactory.AllAsync<LabResult>()).Single(r => r.LabId == result.LabId).Value);
        var results = await service.GetVisitLabResults(visit.VisitId, LabTech(Facility1), Ip);
        Assert.Equal(2, results.Count);
        Assert.True(results.Single(r => r.LabId == result.LabId).IsSuperseded);
        Assert.False(results.Single(r => r.LabId == correction.LabId).IsSuperseded);

        Assert.Equal(409, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.CreateLabResultCorrection(result.LabId,
            new CreateLabResultCorrectionRequest { Value = "1", Unit = "g/dL", RefRange = "12-16" }, LabTech(Facility1), Ip))).StatusCode);

        var worklist = await service.GetLabOrders(LabOrderStatus.Completed, LabTech(Facility1), Ip);
        Assert.Single(worklist);

        var secondOrder = await service.CreateLabOrder(visit.VisitId,
            new CreateLabOrderRequest { DoctorId = "doctor-1", Test = "Urinalysis" }, Doctor("doctor-1", Facility1), Ip);
        var cancelled = await service.CancelLabOrder(secondOrder.OrderId, "doctor-1", Ip);
        Assert.Equal(LabOrderStatus.Cancelled, cancelled.Status);
        Assert.Equal(2, (await sut.LabFactory.AllAsync<LabOrder>()).Count);
        Assert.Equal(409, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.SubmitLabResult(secondOrder.OrderId,
            new SubmitLabResultRequest { Value = "n/a", Unit = "x", RefRange = "x" }, LabTech(Facility1), Ip))).StatusCode);
    }

    [Fact]
    public async Task Fhir_MedicationRequestsAndDispenses_ProjectPersistedPrescriptions()
    {
        var sut = await CreateSut();
        var patient = sut.Patient;
        var visit = await OpenRoutedVisit(sut, "doctor-1");
        var prescriptionId = Guid.NewGuid();
        var itemId = Guid.NewGuid();
        var dispensationId = Guid.NewGuid();
        var doctorId = Guid.NewGuid();
        var pharmacistId = Guid.NewGuid();
        var issuedAt = DateTime.UtcNow.AddMinutes(-30);
        var dispensedAt = DateTime.UtcNow.AddMinutes(-10);
        sut.Medications.Requests.Add(new MedicationRequestSnapshot(
            prescriptionId, itemId, patient.Id, visit.VisitId, doctorId,
            "Amoxicillin", "500 mg", "1 capsule", "Three times daily", 7, 21,
            "Take with food", "PartiallyDispensed", issuedAt));
        sut.Medications.Dispenses.Add(new MedicationDispenseSnapshot(
            dispensationId, prescriptionId, itemId, patient.Id, visit.VisitId,
            "Amoxicillin", "500 mg", 10, "BATCH-1", false, pharmacistId,
            dispensedAt, "PartiallyDispensed"));

        var system = new ActorContext("hie-1", "SystemIntegration", "", ConsentState.Granted, null);
        var request = Assert.Single(await sut.Service.FhirGetMedicationRequests(patient.Id, system, Ip));
        Assert.Equal(itemId, request.ItemId);
        Assert.Equal("Amoxicillin", request.DrugName);
        Assert.Equal(21, request.Quantity);
        Assert.Equal("PartiallyDispensed", request.Status);

        var dispense = Assert.Single(await sut.Service.FhirGetMedicationDispenses(patient.Id, system, Ip));
        Assert.Equal(dispensationId, dispense.DispensationItemId);
        Assert.Equal(itemId, dispense.PrescriptionItemId);
        Assert.Equal(10, dispense.Quantity);
        Assert.Equal(pharmacistId, dispense.PharmacistId);
        Assert.Contains(await sut.Factory.AllAsync<AuditLog>(), log => log.Action == "MedicationRequestRead");
        Assert.Contains(await sut.Factory.AllAsync<AuditLog>(), log => log.Action == "MedicationDispenseRead");
    }

    [Fact]
    public async Task History_AcrossFacilities_FilteredConsentedAndAudited()
    {
        var sut = await CreateSut();
        var service = sut.Service;
        var patient = sut.Patient;
        var visit1 = await OpenRoutedVisit(sut, "doctor-1", Facility1);
        await service.CreateEntry(visit1.VisitId, new CreateClinicalEntryRequest { Type = "Diagnosis", Content = "flu" }, Doctor("doctor-1", Facility1), Ip);

        var visit2 = await service.OpenVisit(IntakeRequest(patient, Facility2), Nurse(Facility2), Ip);
        await service.RouteVisit(visit2.VisitId, new RouteVisitRequest { DoctorId = "doctor-1" }, Nurse(Facility2), Ip);
        await service.CreateEntry(visit2.VisitId, new CreateClinicalEntryRequest { Type = "Note", Content = "facility-2 note" }, Doctor("doctor-1", Facility2), Ip);

        // No consent records seeded and no assertion: legacy dev mode returns both facilities.
        var all = await service.GetPatientHistory(patient.Id, null, null, null, null, null, 1, 50, Doctor("doctor-1", Facility1), Ip);
        Assert.Equal(2, all.TotalCount);

        var filtered = await service.GetPatientHistory(patient.Id, null, null, Facility2, "Note", null, 1, 50, Doctor("doctor-1", Facility2), Ip);
        Assert.Single(filtered.Items);
        Assert.Equal(Facility2, filtered.Items[0].FacilityId);

        // Once consent records exist, only consented facilities are visible to a caller
        // who does not assert a fresh grant (FR-420).
        await AddGrantAsync(sut, Facility1, ConsentStatus.Active);
        var unasserted = new ActorContext("doctor-1", "Doctor", Facility1, ConsentState.Unknown, null);
        var consentedOnly = await service.GetPatientHistory(patient.Id, null, null, null, null, null, 1, 50, unasserted, Ip);
        Assert.Equal(1, consentedOnly.TotalCount);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.GetPatientHistory(
            patient.Id, null, null, Facility2, null, null, 1, 50, new ActorContext("doctor-1", "Doctor", Facility2, ConsentState.Unknown, null), Ip))).StatusCode);

        // Super admin may read across facilities; the read is explicitly audited.
        var admin = await service.GetPatientHistory(patient.Id, null, null, null, null, null, 1, 50,
            new ActorContext("admin-1", "SuperAdmin", "", ConsentState.Unknown, null), Ip);
        Assert.Equal(2, admin.TotalCount);
        Assert.Contains(await sut.Factory.AllAsync<AuditLog>(), a => a.Action == "SuperAdminHistoryRead" && a.Actor == "admin-1");
        Assert.True(await service.VerifyAuditChain());
    }

    [Fact]
    public async Task Attachments_StoredHashedImmutable_AndRefusedWhenEmptyOrSealed()
    {
        var sut = await CreateSut();
        var service = sut.Service;
        var visit = await OpenRoutedVisit(sut, "doctor-1");
        var bytes = new byte[] { 1, 2, 3, 4 };

        var attachment = await service.AddAttachment(visit.VisitId, "lab.pdf", "application/pdf", bytes, null, LabTech(Facility1), Ip);
        Assert.Equal(4, attachment.SizeBytes);
        Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)), attachment.Sha256);
        Assert.Equal(bytes, (await service.GetAttachmentContent(attachment.AttachmentId, Doctor("doctor-1", Facility1), Ip)).Content);

        Assert.Equal(400, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.AddAttachment(
            visit.VisitId, "empty.bin", null, [], null, LabTech(Facility1), Ip))).StatusCode);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.AddAttachment(
            visit.VisitId, "x.bin", null, bytes, null, Nurse(Facility1), Ip))).StatusCode);

        await service.SealVisit(visit.VisitId, new SealVisitRequest(), Doctor("doctor-1", Facility1), Ip);
        Assert.Equal(409, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.AddAttachment(
            visit.VisitId, "late.pdf", "application/pdf", bytes, null, LabTech(Facility1), Ip))).StatusCode);
    }

    [Fact]
    public async Task Fhir_PatientEncountersObservations_AndRefusals()
    {
        var sut = await CreateSut();
        var service = sut.Service;
        var patient = sut.Patient;
        var visit = await OpenRoutedVisit(sut, "doctor-1");
        await service.RecordVitals(visit.VisitId, new RecordVitalsRequest { WeightKg = 70m, BpSystolic = 120, BpDiastolic = 80 }, Nurse(Facility1), Ip);
        var order = await service.CreateLabOrder(visit.VisitId, new CreateLabOrderRequest { DoctorId = "doctor-1", Test = "CBC" }, Doctor("doctor-1", Facility1), Ip);
        await service.SubmitLabResult(order.OrderId, new SubmitLabResultRequest { Value = "13.1", Unit = "g/dL", RefRange = "12-16" }, LabTech(Facility1), Ip);

        var system = new ActorContext("hie-1", "SystemIntegration", "", ConsentState.Granted, null);
        Assert.Equal(patient.Id, (await service.FhirGetPatient(patient.Id, system, Ip)).PatientId);
        Assert.Single(await service.FhirGetEncounters(patient.Id, system, Ip));
        var observations = await service.FhirGetObservations(patient.Id, system, Ip);
        Assert.Contains(observations, o => o.Code == "29463-7");
        Assert.Contains(observations, o => o.Kind == "LabResult" && o.TextValue == "13.1");
        Assert.Empty(await service.FhirGetMedicationRequests(patient.Id, system, Ip));
        Assert.Empty(await service.FhirGetMedicationDispenses(patient.Id, system, Ip));

        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.FhirGetPatient(patient.Id, Doctor("doctor-1", Facility1), Ip))).StatusCode);
        var denied = new ActorContext("hie-1", "SystemIntegration", "", ConsentState.Denied, null);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.FhirGetPatient(patient.Id, denied, Ip))).StatusCode);
        Assert.Equal(404, (await Assert.ThrowsAsync<ClinicalRecordException>(() => service.FhirGetPatient(Guid.NewGuid(), system, Ip))).StatusCode);
    }

    [Fact]
    public async Task FacilityHistoryEndpoint_ReturnsOwnFacilityVisitsOnly()
    {
        var sut = await CreateSut();
        var service = sut.Service;
        var patient = sut.Patient;
        var visit = await OpenRoutedVisit(sut, "doctor-1", Facility1);
        var other = await service.OpenVisit(IntakeRequest(patient, Facility2), Nurse(Facility2), Ip);

        var history = await service.GetFacilityHistory(patient.Id, Facility1, Nurse(Facility1), Ip);
        Assert.True(history.Exists);
        var only = Assert.Single(history.Visits);
        Assert.Equal(visit.VisitId, only.VisitId);
        Assert.NotEqual(other.VisitId, only.VisitId);

        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            service.GetFacilityHistory(patient.Id, Facility1, Nurse(Facility2), Ip))).StatusCode);
    }

    private static async Task<VisitDto> OpenRoutedVisit(Sut sut, string doctorId, string facilityId = Facility1)
    {
        var visit = await sut.Service.OpenVisit(IntakeRequest(sut.Patient, facilityId), Nurse(facilityId), Ip);
        return await sut.Service.RouteVisit(visit.VisitId, new RouteVisitRequest { DoctorId = doctorId }, Nurse(facilityId), Ip);
    }

    private static OpenVisitRequest IntakeRequest(Patient patient, string facilityId, bool? otpVerified = true, bool? consent = null) => new()
    {
        PatientId = patient.Id,
        FaydaId = patient.FaydaId,
        FacilityId = facilityId,
        Reason = "fever",
        DoctorId = "doctor-1",
        OtpVerified = otpVerified,
        ConsentGranted = consent
    };

    private static ActorContext Nurse(string facilityId) => new("nurse-1", "Nurse", facilityId, ConsentState.Granted, true);
    private static ActorContext Doctor(string doctorId, string facilityId) => new(doctorId, "Doctor", facilityId, ConsentState.Granted, null);
    private static ActorContext LabTech(string facilityId) => new("tech-1", "LabTechnician", facilityId, ConsentState.Granted, null);

    private static async Task AddGrantAsync(Sut sut, string facilityId, ConsentStatus status)
    {
        var now = DateTimeOffset.UtcNow;
        await sut.Grants.AddAsync(new ConsentGrant
        {
            PatientId = sut.Patient.Id,
            FacilityId = Guid.Parse(facilityId),
            Scope = ConsentScope.Encounter,
            Purpose = "clinical care",
            FaydaSubject = IdentityNormalization.NormalizeFaydaId(sut.Patient.FaydaId),
            IdentityVerifiedAt = now.AddMinutes(-1),
            ExpiresAt = now.AddHours(1),
            Status = status,
            CreatedAt = now.AddMinutes(-1)
        });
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
        var labFactory = TestLaboratoryDbFactory.Create();
        var store = new InMemoryStore();
        var medications = new TestMedicationReadService();
        var service = new ClinicalRecordsService(
            factory,
            labFactory,
            patients,
            new DevelopmentConsentChecker(grants, TimeProvider.System),
            medications,
            store,
            TimeProvider.System);
        return new Sut(store, factory, labFactory, medications, service, patient, grants);
    }

    private sealed record Sut(
        InMemoryStore Store,
        TestClinicalDbFactory Factory,
        TestLaboratoryDbFactory LabFactory,
        TestMedicationReadService Medications,
        IClinicalRecordsService Service,
        Patient Patient,
        InMemoryConsentGrantStore Grants);
}
