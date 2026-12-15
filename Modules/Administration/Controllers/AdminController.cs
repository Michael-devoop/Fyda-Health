using FydaHealth.Api.Modules.Administration.DTOs;
using FydaHealth.Api.Modules.Administration.Services;
using Microsoft.AspNetCore.Mvc;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;

namespace FydaHealth.Api.Modules.Administration.Controllers;

[ApiController]
[Route("api/v1/admin")]
[Authorize(Roles = AuthorizationRoles.Admin)]
public class AdminController(IAdminService adminService) : ControllerBase
{
    /// <summary>Get all system policies (FR-804).</summary>
    [HttpGet("policies")]
    [ProducesResponseType(typeof(IReadOnlyList<PolicyDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PolicyDto>>> GetPolicies(CancellationToken cancellationToken)
    {
        var policies = await adminService.GetAllPoliciesAsync(cancellationToken);
        return Ok(policies);
    }

    /// <summary>Update a specific system policy (FR-804).</summary>
    [HttpPut("policies/{policyName}")]
    [ProducesResponseType(typeof(PolicyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PolicyDto>> UpdatePolicy(
        string policyName,
        [FromBody] UpdatePolicyRequest request,
        CancellationToken cancellationToken)
    {
        // Get the real admin ID from the JWT token
        var adminId = User.GetUserId()?.ToString() ?? "UNKNOWN";

        var (policy, error) = await adminService.UpdatePolicyAsync(policyName, request, adminId, cancellationToken);

        if (error == "NOT_FOUND") return NotFound(new { message = "Policy not found." });

        return Ok(policy);
    }
}