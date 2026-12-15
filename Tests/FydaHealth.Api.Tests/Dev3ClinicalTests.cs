using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.Intake.Models;
using FydaHealth.Api.Modules.Laboratory.Models;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using Xunit;

namespace FydaHealth.Api.Tests;

public sealed class Dev3ClinicalTests
{
    private const string Ip = "127.0.0.1";

    [Fact]
    public void Intake_CreatesFacilityHistoryOnce_AndRefusesWithoutOtpConsentOrWrongRole()
    {
        var (store, service, patient) = CreateSut();

        var first = service.OpenVisit(IntakeRequest(patient, "facility-1"), Nurse("facility-1"), Ip);
        Assert.True(first.IsNewFacilityHistory);
        Assert.True(first.OtpVerified);
        Assert.True(first.FacilityHistoryId is not null);

        var second = service.OpenVisit(IntakeRequest(patient, "facility-1"), Nurse("facility-1"), Ip);
        Assert.False(second.IsNewFacilityHistory);
        Assert.Equal(first.FacilityHistoryId, second.FacilityHistoryId);
        Assert.Single(store.FacilityHistories);

        var otherFacility = service.OpenVisit(IntakeRequest(patient, "facility-2"), Nurse("facility-2"), Ip);
        Assert.True(otherFacility.IsNewFacilityHistory);
        Assert.Equal(2, store.FacilityHistories.Count);

        // Lab technicians attach results to existing visits; they cannot open one (FR-411).
        Assert.Equal(403, Assert.Throws<ClinicalRecordException>(
            () => service.OpenVisit(IntakeRequest(patient, "facility-1"), LabTech("facility-1"), Ip)).StatusCode);
        // Explicit OTP refusal and explicit consent refusal.
        Assert.Equal(403, Assert.Throws<ClinicalRecordException>(
            () => service.OpenVisit(IntakeRequest(patient, "facility-1", otpVerified: false), Nurse("facility-1"), Ip)).StatusCode);
        Assert.Equal(403, Assert.Throws<ClinicalRecordException>(
            () => service.OpenVisit(IntakeRequest(patient, "facility-1", consent: false), Nurse("facility-1"), Ip)).StatusCode);
        // Fayda mismatch (FR-414) and unknown patient.
        var mismatched = IntakeRequest(patient, "facility-1");
        mismatched.FaydaId = "FAYDA-99999999";
        Assert.Equal(403, Assert.Throws<ClinicalRecordException>(
            () => service.OpenVisit(mismatched, Nurse("facility-1"), Ip)).StatusCode);
        Assert.Equal(404, Assert.Throws<ClinicalRecordException>(
            () => service.OpenVisit(new OpenVisitRequest { FaydaId = "FAYDA-00000042", FacilityId = "facility-1", Reason = "x", OtpCode = "123456" }, Nurse("facility-1"), Ip)).StatusCode);
    }

    [Fact]
    public void Intake_RevokedConsentRecord_DeniesEvenWhenCallerAssertsConsent()
    {
        var (store, service, patient) = CreateSut();
        store.Consents.Add(new PatientConsent { PatientId = patient.PatientId, FacilityId = "facility-1", Status = ConsentStatus.Revoked });

        var ex = Assert.Throws<ClinicalRecordException>(
            () => service.OpenVisit(IntakeRequest(patient, "facility-1"), Nurse("facility-1"), Ip));
        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public void VitalsRouteAndQueue_RecordVitals_RouteNotifiesDoctor_QueueIsDoctorScoped()
    {
        var (store, service, patient) = CreateSut();
        var visit = service.OpenVisit(IntakeRequest(patient, "facility-1"), Nurse("facility-1"), Ip);

        var vitals = service.RecordVitals(visit.VisitId, new RecordVitalsRequest
        {
            WeightKg = 70m, HeightCm = 175m, BloodPressure = "120/80", Temperature = 36.6m, Pulse = 72, SpO2 = 98m
        }, Nurse("facility-1"), Ip);
        Assert.Equal(120, vitals.SystolicMmHg);
        Assert.Equal("120/80", vitals.BloodPressure);

        Assert.Equal(400, Assert.Throws<ClinicalRecordException>(() => service.RecordVitals(visit.VisitId,
            new RecordVitalsRequest { OxygenSaturationPct = 140m }, Nurse("facility-1"), Ip)).StatusCode);
        Assert.Equal(400, Assert.Throws<ClinicalRecordException>(() => service.RecordVitals(visit.VisitId,
            new RecordVitalsRequest { BpSystolic = 80, BpDiastolic = 120 }, Nurse("facility-1"), Ip)).StatusCode);

        // Only a nurse routes (per endpoint table), even though a doctor opened nothing here.
        Assert.Equal(403, Assert.Throws<ClinicalRecordException>(() => service.RouteVisit(visit.VisitId,
            new RouteVisitRequest { DoctorId = "doctor-1" }, Doctor("doctor-1", "facility-1"), Ip)).StatusCode);

        var routed = service.RouteVisit(visit.VisitId, new RouteVisitRequest { DoctorId = "doctor-1" }, Nurse("facility-1"), Ip);
        Assert.Equal(EncounterStatus.InQueue, routed.Status);
        Assert.Contains(store.Notifications, n => n.RecipientId == "doctor-1" && n.Type == NotificationType.DoctorQueue);

        var queue = service.GetDoctorQueue("doctor-1", Doctor("doctor-1", "facility-1"), Ip);
        var item = Assert.Single(queue);
        Assert.Equal(visit.VisitId, item.VisitId);
        Assert.Equal(120, item.LatestVitals?.SystolicMmHg);

        Assert.Equal(403, Assert.Throws<ClinicalRecordException>(
            () => service.GetDoctorQueue("doctor-1", Doctor("doctor-2", "facility-1"), Ip)).StatusCode);
        Assert.Empty(service.GetDoctorQueue("doctor-9", Doctor("doctor-9", "facility-1"), Ip));
    }

    [Fact]
    public void Entries_Icd10AndAllergies_AppendOnly_SealBlocksNewEntriesButAllowsAddenda()
    {
        var (_, service, patient) = CreateSut();
        var visit = OpenRoutedVisit(service, patient, "doctor-1");

        var entry = service.CreateEntry(visit.VisitId, new CreateClinicalEntryRequest
        {
            Type = "Diagnosis",
            DiagnosisCode = "j06.9",
            DiagnosisDescription = "Acute upper respiratory infection",
            Allergies = ["penicillin"],
            Procedures = ["general examination"]
        }, Doctor("doctor-1", "facility-1"), Ip);
        Assert.Equal("J06.9", entry.DiagnosisCode);
        Assert.Contains("penicillin", entry.Allergies);

        Assert.Equal(400, Assert.Throws<ClinicalRecordException>(() => service.CreateEntry(visit.VisitId,
            new CreateClinicalEntryRequest { Type = "Diagnosis", DiagnosisCode = "NOT-A-CODE" }, Doctor("doctor-1", "facility-1"), Ip)).StatusCode);
        // Cross-facility doctor is refused before any data is returned or written.
        Assert.Equal(403, Assert.Throws<ClinicalRecordException>(() => service.CreateEntry(visit.VisitId,
            new CreateClinicalEntryRequest { Type = "Note", Content = "x" }, Doctor("doctor-1", "facility-2"), Ip)).StatusCode);

        var addendum = service.CreateAddendum(entry.EntryId, new CreateAddendumRequest
        {
            Content = "Allergy updated: penicillin (anaphylaxis).", Reason = "correction"
        }, Doctor("doctor-1", "facility-1"), Ip);
        Assert.Equal(entry.EntryId, addendum.TargetEntryId);
        var detail = service.GetVisit(visit.VisitId, Doctor("doctor-1", "facility-1"), Ip);
        Assert.Equal("", detail.Entries.Single(e => e.EntryId == entry.EntryId).DiagnosisDescription == "Acute upper respiratory infection" ? "" : "changed");

        Assert.Equal(403, Assert.Throws<ClinicalRecordException>(() => service.SealVisit(visit.VisitId,
            new SealVisitRequest(), Doctor("doctor-2", "facility-1"), Ip)).StatusCode);
        var sealedVisit = service.SealVisit(visit.VisitId, new SealVisitRequest(), Doctor("doctor-1", "facility-1"), Ip);
        Assert.Equal(EncounterStatus.Closed, sealedVisit.Status);
        Assert.NotNull(sealedVisit.SealedAt);

        Assert.Equal(409, Assert.Throws<ClinicalRecordException>(() => service.CreateEntry(visit.VisitId,
            new CreateClinicalEntryRequest { Type = "Note", Content = "late" }, Doctor("doctor-1", "facility-1"), Ip)).StatusCode);
        Assert.Equal(409, Assert.Throws<ClinicalRecordException>(() => service.SealVisit(visit.VisitId,
            new SealVisitRequest(), Doctor("doctor-1", "facility-1"), Ip)).StatusCode);
        // Corrections still arrive as addenda after sealing (FR-404).
        service.CreateAddendum(entry.EntryId, new CreateAddendumRequest { Content = "Post-seal clarification." }, Doctor("doctor-1", "facility-1"), Ip);
    }

    [Fact]
    public void Laboratory_OrderResultCorrection_LeavesDoctorEntriesUnchanged()
    {
        var (store, service, patient) = CreateSut();
        var visit = OpenRoutedVisit(service, patient, "doctor-1");
        var entry = service.CreateEntry(visit.VisitId,
            new CreateClinicalEntryRequest { Type = "Note", Content = "doctor note" }, Doctor("doctor-1", "facility-1"), Ip);

        Assert.Equal(403, Assert.Throws<ClinicalRecordException>(() => service.CreateLabOrder(visit.VisitId,
            new CreateLabOrderRequest { DoctorId = "doctor-2", Test = "CBC" }, Doctor("doctor-2", "facility-1"), Ip)).StatusCode);

        var order = service.CreateLabOrder(visit.VisitId,
            new CreateLabOrderRequest { DoctorId = "doctor-1", Test = "CBC" }, Doctor("doctor-1", "facility-1"), Ip);
        // A doctor cannot submit the result; a technician cannot have created the visit (covered above).
        Assert.Equal(403, Assert.Throws<ClinicalRecordException>(() => service.SubmitLabResult(order.OrderId,
            new SubmitLabResultRequest { Value = "x", Unit = "g/dL", RefRange = "12-16" }, Doctor("doctor-1", "facility-1"), Ip)).StatusCode);

        var result = service.SubmitLabResult(order.OrderId,
            new SubmitLabResultRequest { Value = "13.1", Unit = "g/dL", RefRange = "12-16" }, LabTech("facility-1"), Ip);
        Assert.Equal(EncounterStatus.AwaitingDoctor, store.Encounters.Single(v => v.EncounterId == visit.VisitId).Status);
        Assert.Equal("doctor note", store.ClinicalEntries.Single(e => e.EntryId == entry.EntryId).Content);
        Assert.Single(store.ClinicalEntries);

        Assert.Equal(409, Assert.Throws<ClinicalRecordException>(() => service.SubmitLabResult(order.OrderId,
            new SubmitLabResultRequest { Value = "0", Unit = "g/dL", RefRange = "12-16" }, LabTech("facility-1"), Ip)).StatusCode);

        var correction = service.CreateLabResultCorrection(result.LabId, new CreateLabResultCorrectionRequest
        {
            Value = "13.4", Unit = "g/dL", RefRange = "12-16", Reason = "hemolyzed sample re-run"
        }, LabTech("facility-1"), Ip);
        Assert.Equal(result.LabId, correction.CorrectionOfResultId);
        Assert.Equal("13.1", store.LabResults.Single(r => r.LabId == result.LabId).Value);
        var results = service.GetVisitLabResults(visit.VisitId, LabTech("facility-1"), Ip);
        Assert.Equal(2, results.Count);
        Assert.True(results.Single(r => r.LabId == result.LabId).IsSuperseded);
        Assert.False(results.Single(r => r.LabId == correction.LabId).IsSuperseded);

        Assert.Equal(409, Assert.Throws<ClinicalRecordException>(() => service.CreateLabResultCorrection(result.LabId,
            new CreateLabResultCorrectionRequest { Value = "1", Unit = "g/dL", RefRange = "12-16" }, LabTech("facility-1"), Ip)).StatusCode);

        var worklist = service.GetLabOrders(LabOrderStatus.Completed, LabTech("facility-1"), Ip);
        Assert.Single(worklist);
    }

    [Fact]
    public void History_AcrossFacilities_FilteredConsentedAndAudited()
    {
        var (store, service, patient) = CreateSut();
        var visit1 = OpenRoutedVisit(service, patient, "doctor-1", "facility-1");
        service.CreateEntry(visit1.VisitId, new CreateClinicalEntryRequest { Type = "Diagnosis", Content = "flu" }, Doctor("doctor-1", "facility-1"), Ip);

        var visit2 = service.OpenVisit(IntakeRequest(patient, "facility-2"), Nurse("facility-2"), Ip);
        service.RouteVisit(visit2.VisitId, new RouteVisitRequest { DoctorId = "doctor-1" }, Nurse("facility-2"), Ip);
        service.CreateEntry(visit2.VisitId, new CreateClinicalEntryRequest { Type = "Note", Content = "facility-2 note" }, Doctor("doctor-1", "facility-2"), Ip);

        // No consent records seeded and no assertion: legacy dev mode returns both facilities.
        var all = service.GetPatientHistory(patient.PatientId, null, null, null, null, null, 1, 50, Doctor("doctor-1", "facility-1"), Ip);
        Assert.Equal(2, all.TotalCount);

        var filtered = service.GetPatientHistory(patient.PatientId, null, null, "facility-2", "Note", null, 1, 50, Doctor("doctor-1", "facility-2"), Ip);
        Assert.Single(filtered.Items);
        Assert.Equal("facility-2", filtered.Items[0].FacilityId);

        // Once consent records exist, only consented facilities are visible to a caller
        // who does not assert a fresh grant (FR-420).
        store.Consents.Add(new PatientConsent { PatientId = patient.PatientId, FacilityId = "facility-1", Status = ConsentStatus.Active });
        var unasserted = new ActorContext("doctor-1", "Doctor", "facility-1", ConsentState.Unknown, null);
        var consentedOnly = service.GetPatientHistory(patient.PatientId, null, null, null, null, null, 1, 50, unasserted, Ip);
        Assert.Equal(1, consentedOnly.TotalCount);
        Assert.Equal(403, Assert.Throws<ClinicalRecordException>(() => service.GetPatientHistory(
            patient.PatientId, null, null, "facility-2", null, null, 1, 50, new ActorContext("doctor-1", "Doctor", "facility-2", ConsentState.Unknown, null), Ip)).StatusCode);

        // Super admin may read across facilities; the read is explicitly audited.
        var admin = service.GetPatientHistory(patient.PatientId, null, null, null, null, null, 1, 50,
            new ActorContext("admin-1", "SuperAdmin", "", ConsentState.Unknown, null), Ip);
        Assert.Equal(2, admin.TotalCount);
        Assert.Contains(store.AuditLogs, a => a.Action == "SuperAdminHistoryRead" && a.Actor == "admin-1");
        Assert.True(service.VerifyAuditChain());
    }

    [Fact]
    public void Attachments_StoredHashedImmutable_AndRefusedWhenEmptyOrSealed()
    {
        var (_, service, patient) = CreateSut();
        var visit = OpenRoutedVisit(service, patient, "doctor-1");
        var bytes = new byte[] { 1, 2, 3, 4 };

        var attachment = service.AddAttachment(visit.VisitId, "lab.pdf", "application/pdf", bytes, null, LabTech("facility-1"), Ip);
        Assert.Equal(4, attachment.SizeBytes);
        Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)), attachment.Sha256);
        Assert.Equal(bytes, service.GetAttachmentContent(attachment.AttachmentId, Doctor("doctor-1", "facility-1"), Ip).Content);

        Assert.Equal(400, Assert.Throws<ClinicalRecordException>(() => service.AddAttachment(
            visit.VisitId, "empty.bin", null, [], null, LabTech("facility-1"), Ip)).StatusCode);
        Assert.Equal(403, Assert.Throws<ClinicalRecordException>(() => service.AddAttachment(
            visit.VisitId, "x.bin", null, bytes, null, Nurse("facility-1"), Ip)).StatusCode);

        service.SealVisit(visit.VisitId, new SealVisitRequest(), Doctor("doctor-1", "facility-1"), Ip);
        Assert.Equal(409, Assert.Throws<ClinicalRecordException>(() => service.AddAttachment(
            visit.VisitId, "late.pdf", "application/pdf", bytes, null, LabTech("facility-1"), Ip)).StatusCode);
    }

    [Fact]
    public void Fhir_PatientEncountersObservations_AndRefusals()
    {
        var (_, service, patient) = CreateSut();
        var visit = OpenRoutedVisit(service, patient, "doctor-1");
        service.RecordVitals(visit.VisitId, new RecordVitalsRequest { WeightKg = 70m, BpSystolic = 120, BpDiastolic = 80 }, Nurse("facility-1"), Ip);
        var order = service.CreateLabOrder(visit.VisitId, new CreateLabOrderRequest { DoctorId = "doctor-1", Test = "CBC" }, Doctor("doctor-1", "facility-1"), Ip);
        service.SubmitLabResult(order.OrderId, new SubmitLabResultRequest { Value = "13.1", Unit = "g/dL", RefRange = "12-16" }, LabTech("facility-1"), Ip);

        var system = new ActorContext("hie-1", "SystemIntegration", "", ConsentState.Granted, null);
        Assert.Equal(patient.PatientId, service.FhirGetPatient(patient.PatientId, system, Ip).PatientId);
        Assert.Single(service.FhirGetEncounters(patient.PatientId, system, Ip));
        var observations = service.FhirGetObservations(patient.PatientId, system, Ip);
        Assert.Contains(observations, o => o.Code == "29463-7");
        Assert.Contains(observations, o => o.Kind == "LabResult" && o.TextValue == "13.1");
        Assert.Empty(service.FhirGetMedicationRequests(patient.PatientId, system, Ip));
        Assert.Empty(service.FhirGetMedicationDispenses(patient.PatientId, system, Ip));

        Assert.Equal(403, Assert.Throws<ClinicalRecordException>(() => service.FhirGetPatient(patient.PatientId, Doctor("doctor-1", "facility-1"), Ip)).StatusCode);
        var denied = new ActorContext("hie-1", "SystemIntegration", "", ConsentState.Denied, null);
        Assert.Equal(403, Assert.Throws<ClinicalRecordException>(() => service.FhirGetPatient(patient.PatientId, denied, Ip)).StatusCode);
        Assert.Equal(404, Assert.Throws<ClinicalRecordException>(() => service.FhirGetPatient(Guid.NewGuid(), system, Ip)).StatusCode);
    }

    [Fact]
    public void FacilityHistoryEndpoint_ReturnsOwnFacilityVisitsOnly()
    {
        var (_, service, patient) = CreateSut();
        var visit = OpenRoutedVisit(service, patient, "doctor-1", "facility-1");
        var other = service.OpenVisit(IntakeRequest(patient, "facility-2"), Nurse("facility-2"), Ip);

        var history = service.GetFacilityHistory(patient.PatientId, "facility-1", Nurse("facility-1"), Ip);
        Assert.True(history.Exists);
        var only = Assert.Single(history.Visits);
        Assert.Equal(visit.VisitId, only.VisitId);
        Assert.NotEqual(other.VisitId, only.VisitId);

        Assert.Equal(403, Assert.Throws<ClinicalRecordException>(
            () => service.GetFacilityHistory(patient.PatientId, "facility-1", Nurse("facility-2"), Ip)).StatusCode);
    }

    private static VisitDto OpenRoutedVisit(IClinicalRecordsService service, Patient patient, string doctorId, string facilityId = "facility-1")
    {
        var visit = service.OpenVisit(IntakeRequest(patient, facilityId), Nurse(facilityId), Ip);
        return service.RouteVisit(visit.VisitId, new RouteVisitRequest { DoctorId = doctorId }, Nurse(facilityId), Ip);
    }

    private static OpenVisitRequest IntakeRequest(Patient patient, string facilityId, bool? otpVerified = true, bool? consent = null) => new()
    {
        PatientId = patient.PatientId,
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

    private static (InMemoryStore Store, IClinicalRecordsService Service, Patient Patient) CreateSut()
    {
        var store = new InMemoryStore();
        var patient = new Patient { FaydaId = "FAYDA-00000001", FullName = "Test Patient", DateOfBirth = new DateOnly(1990, 1, 1), Sex = "Other", Phone = "1234567890", Region = "Test" };
        store.Patients.Add(patient);
        return (store, new ClinicalRecordsService(store), patient);
    }
}
