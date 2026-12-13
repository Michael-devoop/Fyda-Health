namespace FydaHealth.Api.Models;

public enum LabOrderStatus
{
    Ordered,
    Completed,
    Cancelled
}

public sealed class LabOrder
{
    public Guid OrderId { get; init; } = Guid.NewGuid();
    public Guid EncounterId { get; init; }
    public string DoctorId { get; init; } = string.Empty;
    public string Test { get; init; } = string.Empty;
    public LabOrderStatus Status { get; set; } = LabOrderStatus.Ordered;
    public DateTimeOffset OrderedAt { get; init; } = DateTimeOffset.UtcNow;
}
