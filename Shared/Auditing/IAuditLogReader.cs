namespace FaydHealth.Api.Shared.Auditing;

/// <summary>Reads persisted identity/consent audit events for patient-facing access logs.</summary>
public interface IAuditLogReader
{
    Task<IReadOnlyList<AuditEvent>> GetByPatientAsync(Guid patientId, CancellationToken cancellationToken = default);
}
