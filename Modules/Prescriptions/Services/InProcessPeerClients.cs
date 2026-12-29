using FydaHealth.Api.Modules.Audit.DTOs;
using FydaHealth.Api.Modules.Audit.Services;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FydaHealth.Api.Modules.Notifications.DTOs;
using FydaHealth.Api.Modules.Notifications.Services;
using FaydaHealth.Prescriptions.Models;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Authorization.Consent;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// In-process consent adapter for the single-host deployment. Consent remains canonical in
/// the identity/consent module; this adapter only translates the prescriptions module's
/// purpose-based seam into a fresh, scope-aware check against the patient's active grants.
/// It never caches decisions, so a revoked or expired grant applies on the next request.
/// </summary>
public sealed class InProcessConsentApiClient(
    IConsentChecker consentChecker,
    IStaffUserStore staffUsers,
    ILogger<InProcessConsentApiClient> logger,
    IHttpContextAccessor? httpContextAccessor = null) : IConsentApiClient
{
    public async Task EnsureAccessAsync(Guid patientId, Guid staffId, string purpose)
    {
        var denied = new ForbiddenError(
            "Patient consent could not be verified for this operation — access denied.");

        if (patientId == Guid.Empty || staffId == Guid.Empty || string.IsNullOrWhiteSpace(purpose))
            throw denied;

        var staff = await staffUsers.GetAsync(staffId);
        if (staff is null || !staff.IsActive)
            throw denied;

        StaffFacilityMembership? membership;
        var facilityClaim = httpContextAccessor?.HttpContext?.User?.FindFirst("facility_id")?.Value;
        if (Guid.TryParse(facilityClaim, out var tokenFacilityId))
        {
            membership = staff.FindMembership(tokenFacilityId);
        }
        else
        {
            var active = staff.ActiveMemberships
                .Where(item => FaydHealth.Api.Shared.Authorization.AuthorizationRoles.NormalizeStaffRoles(item.Roles).Length > 0)
                .ToList();
            membership = active.Count == 1 ? active[0] : null;
        }

        if (membership is null ||
            !string.Equals(membership.Status, StaffMembershipStatuses.Active, StringComparison.Ordinal) ||
            FaydHealth.Api.Shared.Authorization.AuthorizationRoles.NormalizeStaffRoles(membership.Roles).Length == 0)
        {
            throw denied;
        }

        var permitted = await consentChecker.HasActiveConsentForScopeAsync(
            patientId,
            membership.FacilityId,
            ConsentScope.Prescriptions);

        if (permitted) return;

        logger.LogWarning(
            "Consent check denied for patient {PatientId}, staff {StaffId}, facility {FacilityId}, purpose {Purpose}",
            patientId,
            staffId,
            membership.FacilityId,
            purpose);
        throw denied;
    }
}

/// <summary>
/// In-process visit/allergy adapter backed by the clinical-records module. Reads are
/// advisory and patient-scoped: the visit snapshot resolves display names through the
/// identity seams, and documented allergies come from append-only clinical entries.
/// </summary>
public sealed class InProcessVisitApiClient(
    IDbContextFactory<ClinicalDbContext> clinicalDbFactory,
    IPatientStore patients,
    IStaffUserStore staffUsers,
    ILogger<InProcessVisitApiClient> logger) : IVisitApiClient
{
    public async Task<VisitSnapshot?> GetVisitAsync(Guid visitId)
    {
        try
        {
            await using var db = await clinicalDbFactory.CreateDbContextAsync();
            var visit = await db.Encounters
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.EncounterId == visitId);
            if (visit is null) return null;

            var patient = await patients.GetAsync(visit.PatientId);
            var doctorId = Guid.TryParse(visit.DoctorId, out var parsedDoctorId)
                ? parsedDoctorId
                : Guid.Empty;
            string? doctorName = null;
            if (doctorId != Guid.Empty)
                doctorName = (await staffUsers.GetAsync(doctorId))?.FullName;

            Guid? facilityId = Guid.TryParse(visit.FacilityId, out var parsedFacilityId)
                ? parsedFacilityId
                : null;

            return new VisitSnapshot(
                visit.EncounterId,
                visit.PatientId,
                doctorId,
                facilityId,
                visit.Status.ToString(),
                patient?.FullName,
                doctorName);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "In-process visit lookup failed for visit {VisitId}", visitId);
            throw;
        }
    }

    public async Task<AllergyLookup> GetAllergiesAsync(Guid patientId)
    {
        try
        {
            await using var db = await clinicalDbFactory.CreateDbContextAsync();
            var visitIds = await db.Encounters
                .AsNoTracking()
                .Where(visit => visit.PatientId == patientId)
                .Select(visit => visit.EncounterId)
                .ToListAsync();
            if (visitIds.Count == 0) return new AllergyLookup([], true);

            var entries = await db.ClinicalEntries
                .AsNoTracking()
                .Where(entry => visitIds.Contains(entry.EncounterId))
                .OrderBy(entry => entry.CreatedAt)
                .ToListAsync();

            var allergies = entries
                .SelectMany(entry => entry.Allergies)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => new AllergySnapshot(
                    name.Trim(),
                    null,
                    "Documented in the patient's clinical record."))
                .GroupBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .ToList();

            return new AllergyLookup(allergies, true);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "In-process allergy lookup failed for patient {PatientId}", patientId);
            return new AllergyLookup([], false);
        }
    }
}

/// <summary>
/// In-process audit adapter used by the single-host deployment. It hands events to the
/// canonical audit module directly. If that call fails, the event is parked in this
/// module's durable outbox so the background flusher can retry it later (FR-606).
/// </summary>
public sealed class InProcessAuditApiClient(
    IAuditService auditService,
    DbContextOptions<PrescriptionDbContext> dbOptions,
    ILogger<InProcessAuditApiClient> logger) : IAuditApiClient
{
    public async Task LogAsync(Guid? actorId, string? actorRole, string action,
        Guid? patientUserId, string? detail, string? ip)
    {
        try
        {
            await auditService.IngestAsync(new IngestAuditEventRequest
            {
                ActorId = actorId,
                ActorRole = actorRole,
                Action = action,
                PatientUserId = patientUserId,
                Detail = detail,
                IpAddress = ip,
                Source = "prescriptions"
            });
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Audit ingest failed for event {Action} — parking in outbox", action);
            try
            {
                await using var outboxDb = new PrescriptionDbContext(dbOptions);
                outboxDb.AuditOutbox.Add(new AuditOutboxEntry
                {
                    ActorId = actorId,
                    ActorRole = actorRole,
                    Action = action,
                    PatientUserId = patientUserId,
                    Detail = detail,
                    IpAddress = ip,
                    LastError = $"In-process audit ingest failed: {ex.Message}".Length > 500
                        ? $"In-process audit ingest failed: {ex.Message}"[..500]
                        : $"In-process audit ingest failed: {ex.Message}"
                });
                await outboxDb.SaveChangesAsync();
            }
            catch (Exception outboxEx)
            {
                logger.LogError(outboxEx,
                    "AUDIT LOSS RISK — event {Action} for patient {PatientId} could not be delivered or parked",
                    action,
                    patientUserId);
            }
        }
    }
}

/// <summary>
/// In-process notification adapter: persists notifications through the notifications
/// module. Delivery is best-effort for the clinical workflow, so failures are logged and
/// never block prescribing, dispensing or scheduling.
/// </summary>
public sealed class InProcessNotificationApiClient(
    INotificationService notificationService,
    ILogger<InProcessNotificationApiClient> logger) : INotificationApiClient
{
    public async Task PushAsync(Guid recipientId, string channel, string title, string body)
    {
        try
        {
            await notificationService.IngestAsync(new IngestNotificationRequest
            {
                RecipientId = recipientId,
                Channel = channel,
                Title = title,
                Body = body,
                SourceModule = "prescriptions"
            });
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex,
                "Notification ingest failed — notification to {RecipientId} dropped",
                recipientId);
        }
    }
}
