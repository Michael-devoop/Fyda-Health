using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.Laboratory.Models;

namespace FydaHealth.Api.Modules.ClinicalRecords.Services;

public interface IClinicalRecordsService
{
    bool FailClosed { get; }

    // Legacy entry points (pre-v1 routes / direct service tests): trusted internal calls.
    Task<EncounterDto> CreateEncounter(CreateEncounterRequest request, CancellationToken cancellationToken = default);
    Task<ClinicalEntryDto> CreateEntry(Guid encounterId, CreateClinicalEntryRequest request, string ip, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ClinicalEntryDto>> GetEntries(Guid encounterId, string ip, CancellationToken cancellationToken = default);
    Task<ClinicalEntryDto> GetEntry(Guid entryId, string ip, CancellationToken cancellationToken = default);
    Task<AddendumDto> CreateAddendum(Guid entryId, CreateAddendumRequest request, string ip, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AddendumDto>> GetAddenda(Guid entryId, string ip, CancellationToken cancellationToken = default);
    Task<LabOrderDto> CreateLabOrder(Guid encounterId, CreateLabOrderRequest request, string ip, CancellationToken cancellationToken = default);
    Task<LabOrderDto> CancelLabOrder(Guid orderId, string actor, string ip, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LabOrderDto>> GetLabOrders(LabOrderStatus? status, string ip, CancellationToken cancellationToken = default);
    Task<LabResultDto> SubmitLabResult(Guid orderId, SubmitLabResultRequest request, string ip, CancellationToken cancellationToken = default);
    Task<PagedResult<AuditLogDto>> GetAuditLogs(string? actor, string? action, string? resource, DateTimeOffset? from, DateTimeOffset? to, string? result, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<AuditLogDto> GetAuditLog(Guid auditId, CancellationToken cancellationToken = default);
    Task<PagedResult<RecordSearchResultDto>> SearchRecords(string? faydaId, Guid? encounterId, string? facilityId, string? authorId, string? recordType, DateTimeOffset? from, DateTimeOffset? to, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<bool> VerifyAuditChain(CancellationToken cancellationToken = default);

    // Canonical /api/v1 surface (Dev 3). Every method takes the resolved ActorContext
    // and enforces role + facility scope + consent (FR-401..FR-420).
    Task<PatientDto> RegisterPatient(RegisterPatientRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<PatientDto> GetPatient(Guid patientId, ActorContext actor, string ip, CancellationToken cancellationToken = default);

    Task<VisitDto> OpenVisit(OpenVisitRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<FacilityHistoryDto> GetFacilityHistory(Guid patientId, string? facilityId, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<VitalsDto> RecordVitals(Guid visitId, RecordVitalsRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<VisitDto> RouteVisit(Guid visitId, RouteVisitRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DoctorQueueItemDto>> GetDoctorQueue(string doctorId, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<VisitDetailDto> GetVisit(Guid visitId, ActorContext actor, string ip, CancellationToken cancellationToken = default);

    Task<ClinicalEntryDto> CreateEntry(Guid visitId, CreateClinicalEntryRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<AddendumDto> CreateAddendum(Guid entryId, CreateAddendumRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<VisitDto> SealVisit(Guid visitId, SealVisitRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<PagedResult<PatientHistoryItemDto>> GetPatientHistory(Guid patientId, DateTimeOffset? from, DateTimeOffset? to, string? facility, string? type, string? author, int page, int pageSize, ActorContext actor, string ip, CancellationToken cancellationToken = default);

    Task<AttachmentDto> AddAttachment(Guid visitId, string fileName, string? contentType, byte[] content, string? uploadedBy, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<VisitAttachment> GetAttachmentContent(Guid attachmentId, ActorContext actor, string ip, CancellationToken cancellationToken = default);

    Task<LabOrderDto> CreateLabOrder(Guid visitId, CreateLabOrderRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LabOrderDto>> GetLabOrders(LabOrderStatus? status, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LabResultDto>> GetVisitLabResults(Guid visitId, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<LabResultDto> SubmitLabResult(Guid orderId, SubmitLabResultRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<LabResultDto> CreateLabResultCorrection(Guid resultId, CreateLabResultCorrectionRequest request, ActorContext actor, string ip, CancellationToken cancellationToken = default);

    // FHIR R4 read models: observations combine persisted vitals and laboratory
    // results; medication reads project persisted prescriptions/dispensations.
    Task<PatientDto> FhirGetPatient(Guid patientId, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<VisitDto>> FhirGetEncounters(Guid patientId, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FhirObservationDto>> FhirGetObservations(Guid patientId, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FhirMedicationRequestDto>> FhirGetMedicationRequests(Guid patientId, ActorContext actor, string ip, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FhirMedicationDispenseDto>> FhirGetMedicationDispenses(Guid patientId, ActorContext actor, string ip, CancellationToken cancellationToken = default);
}
