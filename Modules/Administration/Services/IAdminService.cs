using FydaHealth.Api.Modules.Administration.DTOs;

namespace FydaHealth.Api.Modules.Administration.Services;

public interface IAdminService
{
    Task<IReadOnlyList<PolicyDto>> GetAllPoliciesAsync(CancellationToken cancellationToken = default);
    Task<(PolicyDto? Policy, string? Error)> UpdatePolicyAsync(string policyName, UpdatePolicyRequest request, string adminId, CancellationToken cancellationToken = default);
}