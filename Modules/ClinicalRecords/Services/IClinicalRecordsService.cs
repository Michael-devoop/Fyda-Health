using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.Intake.Models;
using FydaHealth.Api.Modules.Laboratory.Models;

namespace FydaHealth.Api.Modules.ClinicalRecords.Services;

public interface IClinicalRecordsService
{
    bool FailClosed { get; }

    // Legacy entry points (pre-v1 routes / direct service tests): trusted internal calls.
    EncounterDto CreateEncounter(CreateEncounterRequest request);
    ClinicalEntryDto CreateEntry(Guid encounterId, CreateClinicalEntryRequest request, string ip);
    IReadOnlyList<ClinicalEntryDto> GetEntries(Guid encounterId, string ip);
    ClinicalEntryDto GetEntry(Guid entryId, string ip);
    AddendumDto CreateAddendum(Guid entryId, CreateAddendumRequest request, string ip);
    IReadOnlyList<AddendumDto> GetAddenda(Guid entryId, string ip);
    LabOrderDto CreateLabOrder(Guid encounterId, CreateLabOrderRequest request, string ip);
    LabOrderDto CancelLabOrder(Guid orderId, string actor, string ip);
    IReadOnlyList<LabOrderDto> GetLabOrders(LabOrderStatus? status, string ip);
    LabResultDto SubmitLabResult(Guid orderId, SubmitLabResultRequest request, string ip);
    PagedResult<AuditLogDto> GetAuditLogs(string? actor, string? action, string? resource, DateTimeOffset? from, DateTimeOffset? to, string? result, int page, int pageSize);
    AuditLogDto GetAuditLog(Guid auditId);
    PagedResult<RecordSearchResultDto> SearchRecords(string? faydaId, Guid? encounterId, string? facilityId, string? authorId, string? recordType, DateTimeOffset? from, DateTimeOffset? to, int page, int pageSize);
    bool VerifyAuditChain();

    // Canonical /api/v1 surface (Dev 3). Every method takes the resolved ActorContext
    // and enforces role + facility scope + consent (FR-401..FR-420).
    PatientDto RegisterPatient(RegisterPatientRequest request, ActorContext actor, string ip);
    PatientDto GetPatient(Guid patientId, ActorContext actor, string ip);

    VisitDto OpenVisit(OpenVisitRequest request, ActorContext actor, string ip);
    FacilityHistoryDto GetFacilityHistory(Guid patientId, string? facilityId, ActorContext actor, string ip);
    VitalsDto RecordVitals(Guid visitId, RecordVitalsRequest request, ActorContext actor, string ip);
    VisitDto RouteVisit(Guid visitId, RouteVisitRequest request, ActorContext actor, string ip);
    IReadOnlyList<DoctorQueueItemDto> GetDoctorQueue(string doctorId, ActorContext actor, string ip);
    VisitDetailDto GetVisit(Guid visitId, ActorContext actor, string ip);

    ClinicalEntryDto CreateEntry(Guid visitId, CreateClinicalEntryRequest request, ActorContext actor, string ip);
    AddendumDto CreateAddendum(Guid entryId, CreateAddendumRequest request, ActorContext actor, string ip);
    VisitDto SealVisit(Guid visitId, SealVisitRequest request, ActorContext actor, string ip);
    PagedResult<PatientHistoryItemDto> GetPatientHistory(Guid patientId, DateTimeOffset? from, DateTimeOffset? to, string? facility, string? type, string? author, int page, int pageSize, ActorContext actor, string ip);

    AttachmentDto AddAttachment(Guid visitId, string fileName, string? contentType, byte[] content, string? uploadedBy, ActorContext actor, string ip);
    VisitAttachment GetAttachmentContent(Guid attachmentId, ActorContext actor, string ip);

    LabOrderDto CreateLabOrder(Guid visitId, CreateLabOrderRequest request, ActorContext actor, string ip);
    IReadOnlyList<LabOrderDto> GetLabOrders(LabOrderStatus? status, ActorContext actor, string ip);
    IReadOnlyList<LabResultDto> GetVisitLabResults(Guid visitId, ActorContext actor, string ip);
    LabResultDto SubmitLabResult(Guid orderId, SubmitLabResultRequest request, ActorContext actor, string ip);
    LabResultDto CreateLabResultCorrection(Guid resultId, CreateLabResultCorrectionRequest request, ActorContext actor, string ip);

    // FHIR R4 read models (later stage). Medication data lives with Dev 4, so those
    // two return an empty (but consent-checked) read model for now.
    PatientDto FhirGetPatient(Guid patientId, ActorContext actor, string ip);
    IReadOnlyList<VisitDto> FhirGetEncounters(Guid patientId, ActorContext actor, string ip);
    IReadOnlyList<FhirObservationDto> FhirGetObservations(Guid patientId, ActorContext actor, string ip);
    IReadOnlyList<FhirObservationDto> FhirGetMedicationRequests(Guid patientId, ActorContext actor, string ip);
    IReadOnlyList<FhirObservationDto> FhirGetMedicationDispenses(Guid patientId, ActorContext actor, string ip);
}
