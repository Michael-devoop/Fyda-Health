using FydaHealth.Api.Common;
using FydaHealth.Api.DTOs;
using FydaHealth.Api.Models;

namespace FydaHealth.Api.Services.ClinicalRecordsService;

public interface IClinicalRecordsService
{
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
}
