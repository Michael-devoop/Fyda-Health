namespace FaydHealth.Api.Shared.Auditing;

public interface IAuditLogger
{
    Task RecordAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default);
}
