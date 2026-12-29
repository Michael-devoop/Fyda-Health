using FaydHealth.Api.Configuration;
using FaydHealth.Api.Modules.IdentityConsent.DTOs;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Auditing;
using FaydHealth.Api.Shared.Authorization;
using FaydHealth.Api.Shared.Authorization.Consent;
using FaydHealth.Api.Shared.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace FaydHealth.Api.Modules.IdentityConsent.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/consents")]
public sealed class ConsentsController(
    IConsentGrantStore grantStore,
    IPatientStore patientStore,
    IStaffUserStore staffUserStore,
    IConsentChecker consentChecker,
    IAuditLogger auditLogger,
    INotificationSender notificationSender,
    IOptions<ConsentOptions> consentOptions,
    TimeProvider timeProvider) : ControllerBase
{
    private readonly ConsentOptions _options = consentOptions.Value;

    /// <summary>
    /// Internal module-to-module consent check (the Prescription module's HTTP client
    /// contract). The caller's token must belong to the staff member being checked; the
    /// decision is derived from canonical active grants and is never cached.
    /// </summary>
    [HttpGet("check")]
    [Authorize(Policy = AuthorizationPolicies.Staff)]
    public async Task<ActionResult<ConsentCheckResponseDTO>> Check(
        [FromQuery] Guid patientId,
        [FromQuery] Guid staffId,
        [FromQuery] string purpose,
        CancellationToken cancellationToken)
    {
        var callerId = User.GetUserId();
        if (callerId is null || callerId.Value != staffId)
        {
            return Forbid();
        }

        if (patientId == Guid.Empty || staffId == Guid.Empty || string.IsNullOrWhiteSpace(purpose))
        {
            return Ok(new ConsentCheckResponseDTO { Permitted = false });
        }

        var facilityId = User.GetFacilityId();
        if (facilityId is null)
        {
            return Ok(new ConsentCheckResponseDTO { Permitted = false });
        }

        var staff = await staffUserStore.GetAsync(staffId, cancellationToken);
        if (!StaffMembershipAuthorization.HasActiveMembership(staff, facilityId.Value))
        {
            return Ok(new ConsentCheckResponseDTO { Permitted = false });
        }

        var scope = ResolveScope(purpose);
        var permitted = scope is not null &&
            await consentChecker.HasActiveConsentForScopeAsync(
                patientId,
                facilityId.Value,
                scope.Value,
                cancellationToken);

        return Ok(new ConsentCheckResponseDTO { Permitted = permitted });
    }

    private static ConsentScope? ResolveScope(string purpose)
    {
        var normalized = purpose.Trim();
        if (StartsWith(normalized, "prescriptions.") ||
            StartsWith(normalized, "medications.") ||
            StartsWith(normalized, "pharmacy.") ||
            StartsWith(normalized, "dispense.") ||
            StartsWith(normalized, "schedules."))
        {
            return ConsentScope.Prescriptions;
        }

        if (StartsWith(normalized, "clinical.") ||
            StartsWith(normalized, "encounters.") ||
            StartsWith(normalized, "visits."))
        {
            return ConsentScope.Encounter;
        }

        if (StartsWith(normalized, "history.") ||
            StartsWith(normalized, "patients.history."))
        {
            return ConsentScope.FullHistory;
        }

        return null;
    }

    private static bool StartsWith(string value, string prefix) =>
        value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.Patient)]
    public async Task<ActionResult<IReadOnlyList<ConsentGrantResponseDTO>>> List(CancellationToken cancellationToken)
    {
        var patientId = User.GetUserId();
        if (patientId is null)
        {
            return Forbid();
        }

        var now = timeProvider.GetUtcNow();
        var grants = await grantStore.ListByPatientAsync(patientId.Value, now, cancellationToken);
        await auditLogger.RecordAsync(AuditEvent.Create(
            now,
            "consent.viewed",
            "success",
            actorId: patientId,
            actorRole: AuthorizationRoles.Patient,
            patientId: patientId,
            details: $"{grants.Count} consent(s)."), cancellationToken);

        return Ok(grants.Select(grant => ConsentGrantResponseDTO.FromGrant(grant, now)).ToArray());
    }

    [HttpDelete("{grantId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.Patient)]
    public async Task<ActionResult<ConsentGrantResponseDTO>> Revoke(Guid grantId, CancellationToken cancellationToken)
    {
        var patientId = User.GetUserId();
        if (patientId is null)
        {
            return Forbid();
        }

        var now = timeProvider.GetUtcNow();
        if (!await grantStore.RevokeAsync(grantId, patientId.Value, now, cancellationToken))
        {
            return NotFound();
        }

        var grant = await grantStore.GetAsync(grantId, cancellationToken);
        if (grant is null)
        {
            return NotFound();
        }

        await auditLogger.RecordAsync(AuditEvent.Create(
            now,
            "consent.revoked",
            "success",
            actorId: patientId,
            actorRole: AuthorizationRoles.Patient,
            patientId: patientId,
            facilityId: grant.FacilityId,
            consentId: grant.Id), cancellationToken);

        await notificationSender.SendConsentReceiptAsync(
            patientId.Value,
            grant.FacilityId,
            grant.Purpose,
            grant.ExpiresAt,
            revoked: true,
            cancellationToken);

        return Ok(ConsentGrantResponseDTO.FromGrant(grant, now));
    }

    [HttpPost("emergency")]
    [Authorize(Policy = AuthorizationPolicies.Staff)]
    public async Task<ActionResult<ConsentGrantResponseDTO>> EmergencyAccess(
        [FromBody] EmergencyConsentRequestDTO dto,
        CancellationToken cancellationToken)
    {
        var staffId = User.GetUserId();
        var facilityId = User.GetFacilityId();
        if (staffId is null || facilityId is null)
        {
            return Forbid();
        }

        var staff = await staffUserStore.GetAsync(staffId.Value, cancellationToken);
        if (!StaffMembershipAuthorization.HasActiveMembership(staff, facilityId.Value))
        {
            return Forbid();
        }

        var patient = await patientStore.FindByFaydaIdAsync(dto.FaydaId, cancellationToken);
        if (patient is null)
        {
            return NotFound(new ProblemDetails { Title = "No patient is registered with that Fayda ID." });
        }

        var now = timeProvider.GetUtcNow();
        var grant = new ConsentGrant
        {
            PatientId = patient.Id,
            FacilityId = facilityId.Value,
            Scope = dto.Scope,
            Purpose = dto.Purpose.Trim(),
            FaydaSubject = IdentityNormalization.NormalizeFaydaId(patient.FaydaId),
            IdentityVerifiedAt = now,
            ExpiresAt = now.AddMinutes(_options.EmergencyAccessMinutes),
            Status = ConsentStatus.Active,
            CreatedAt = now,
            IsEmergency = true,
            EmergencyReason = dto.Reason.Trim()
        };

        if (!await grantStore.AddAsync(grant, cancellationToken))
        {
            return Conflict();
        }

        await auditLogger.RecordAsync(AuditEvent.Create(
            now,
            "consent.emergency",
            "granted",
            actorId: staffId,
            actorRole: User.GetRole(),
            patientId: patient.Id,
            facilityId: facilityId,
            consentId: grant.Id,
            details: $"Reason: {grant.EmergencyReason}"), cancellationToken);

        await notificationSender.SendEmergencyAccessNoticeAsync(
            patient.Id,
            facilityId.Value,
            grant.EmergencyReason!,
            cancellationToken);

        return Ok(ConsentGrantResponseDTO.FromGrant(grant, now));
    }
}
