using FydaHealth.Api.Modules.PatientPortal.DTOs;

namespace FydaHealth.Api.Modules.PatientPortal.Services;

public interface IPatientPortalService
{
    Task<PortalProfileDto?> GetProfileAsync(Guid patientId, CancellationToken cancellationToken = default);

    Task<RequestContactVerifyResponse?> RequestPhoneChangeAsync(Guid patientId, RequestContactVerifyRequest request, CancellationToken cancellationToken = default);
    Task<(PortalProfileDto? Profile, string? Error)> ConfirmPhoneChangeAsync(Guid patientId, ConfirmContactVerifyRequest request, CancellationToken cancellationToken = default);

    Task<PortalPreferencesDto> GetPreferencesAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<PortalPreferencesDto> UpdatePreferencesAsync(Guid patientId, UpdatePreferencesRequest request, CancellationToken cancellationToken = default);

    Task<DeviceDto> RegisterDeviceAsync(Guid patientId, RegisterDeviceRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DeviceDto>> ListDevicesAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<bool> RemoveDeviceAsync(Guid patientId, Guid deviceId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PortalTimelineItemDto>> GetTimelineAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<PortalVisitDetailDto?> GetVisitDetailAsync(Guid patientId, Guid visitId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PortalAccessLogDto>> GetAccessLogAsync(Guid patientId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PortalPrescriptionDto>> GetPrescriptionsAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PortalScheduleDto>> GetScheduleAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<PortalSummaryDto?> GetSummaryAsync(Guid patientId, CancellationToken cancellationToken = default);
}