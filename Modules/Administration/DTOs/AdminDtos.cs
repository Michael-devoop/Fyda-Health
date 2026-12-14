namespace FydaHealth.Api.Modules.Administration.DTOs;

public class UpdatePolicyRequest
{
    public string PolicyValue { get; set; } = string.Empty;
}

public class PolicyDto
{
    public Guid PolicyId { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public string PolicyValue { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
}