using FydaHealth.Api.Data;
using FydaHealth.Api.Modules.Administration.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FydaHealth.Api.Modules.Administration.Services;

public class AdminService(AppDbContext db) : IAdminService
{
    public async Task<IReadOnlyList<PolicyDto>> GetAllPoliciesAsync(CancellationToken cancellationToken = default)
    {
        return await db.SystemPolicies
            .AsNoTracking()
            .Select(p => new PolicyDto
            {
                PolicyId = p.PolicyId,
                PolicyName = p.PolicyName,
                PolicyValue = p.PolicyValue,
                Description = p.Description,
                UpdatedAt = p.UpdatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<(PolicyDto? Policy, string? Error)> UpdatePolicyAsync(string policyName, UpdatePolicyRequest request, string adminId, CancellationToken cancellationToken = default)
    {
        var policy = await db.SystemPolicies.FirstOrDefaultAsync(p => p.PolicyName == policyName, cancellationToken);
        if (policy == null) return (null, "NOT_FOUND");

        policy.PolicyValue = request.PolicyValue;
        policy.UpdatedAt = DateTimeOffset.UtcNow;
        policy.UpdatedBy = adminId;

        await db.SaveChangesAsync(cancellationToken);

        return (new PolicyDto
        {
            PolicyId = policy.PolicyId,
            PolicyName = policy.PolicyName,
            PolicyValue = policy.PolicyValue,
            Description = policy.Description,
            UpdatedAt = policy.UpdatedAt
        }, null);
    }
}