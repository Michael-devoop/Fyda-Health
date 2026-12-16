using FydaHealth.Api.Modules.Audit.DTOs;
using FydaHealth.Api.Modules.Audit.Models;

namespace FydaHealth.Api.Modules.Audit.Services;

public interface IAuditService
{
    Task<AuditEventDto> IngestAsync(IngestAuditEventRequest request, CancellationToken cancellationToken = default);
    Task<AuditQueryResultDto> QueryAsync(
        Guid? patientId = null, Guid? actorId = null, Guid? facilityId = null,
        string? source = null, string? action = null,
        DateTimeOffset? from = null, DateTimeOffset? to = null,
        int page = 1, int pageSize = 100,
        CancellationToken cancellationToken = default);
    Task<IntegrityCheckResultDto> CheckIntegrityAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditEventDto>> EmergencyAccessAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditAlertDto>> ListAlertsAsync(CancellationToken cancellationToken = default);
    Task<AuditAlertDto?> UpdateAlertAsync(Guid alertId, UpdateAlertRequest request, CancellationToken cancellationToken = default);
    Task<AuditAlertDto> CreateAlertAsync(AuditAlert alert, CancellationToken cancellationToken = default);

    Task<AuditExportDto> CreateExportAsync(CreateAuditExportRequest request, CancellationToken cancellationToken = default);
}