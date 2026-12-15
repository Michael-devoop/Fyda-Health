namespace FydaHealth.Api.Modules.Laboratory.Models;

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
    public Guid VisitId => EncounterId;
    public string DoctorId { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
    public string Test { get; init; } = string.Empty;
    public string TestCode { get; init; } = string.Empty;
    public string Priority { get; init; } = "Routine";
    public LabOrderStatus Status { get; set; } = LabOrderStatus.Ordered;
    public DateTimeOffset OrderedAt { get; init; } = DateTimeOffset.UtcNow;
}
