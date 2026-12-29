using FydaHealth.Api.Modules.PatientPortal.DTOs;
using FydaHealth.Api.Modules.PatientPortal.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FydaHealth.Api.Modules.Intake.Models;
using FaydHealth.Api.Shared.Auditing;
using Microsoft.EntityFrameworkCore;
using RxServices = FaydaHealth.Prescriptions.Services;
using RxDtos = FaydaHealth.Prescriptions.DTOs;

namespace FydaHealth.Api.Modules.PatientPortal.Services;

public sealed class PatientPortalService(
    IPatientStore patientStore,
    IOtpService otpService,
    IDbContextFactory<PortalDbContext> portalDbFactory,
    IDbContextFactory<ClinicalDbContext> clinicalDbFactory,
    IAuditLogReader auditLogReader,
    RxServices.IPrescriptionService prescriptions,
    TimeProvider timeProvider) : IPatientPortalService
{
    public async Task<PortalProfileDto?> GetProfileAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var patient = await patientStore.GetAsync(patientId, cancellationToken);
        return patient is null ? null : ToProfileDto(patient);
    }

    public async Task<RequestContactVerifyResponse?> RequestPhoneChangeAsync(
        Guid patientId,
        RequestContactVerifyRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.NewPhone))
            return null;

        var normalizedPhone = IdentityNormalization.NormalizePhone(request.NewPhone);
        if (normalizedPhone.Length < 7)
            return null;

        var patient = await patientStore.GetAsync(patientId, cancellationToken);
        if (patient is null) return null;

        // Reuse Dev 1's IOtpService. Purpose = PatientLogin (closest available in Dev 1's enum).
        var issue = await otpService.IssueAsync(
            request.NewPhone.Trim(),
            OtpPurpose.PatientLogin,
            patientId,
            cancellationToken);

        if (issue.Status != OtpIssueStatus.Success || issue.ChallengeId is null || issue.ExpiresAt is null)
            return null;

        return new RequestContactVerifyResponse
        {
            ChallengeId = issue.ChallengeId.Value,
            ExpiresAtUtc = issue.ExpiresAt.Value
        };
    }

    public async Task<(PortalProfileDto? Profile, string? Error)> ConfirmPhoneChangeAsync(
        Guid patientId,
        ConfirmContactVerifyRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.NewPhone))
            return (null, "INVALID_CODE");

        var normalizedPhone = IdentityNormalization.NormalizePhone(request.NewPhone);
        if (normalizedPhone.Length < 7)
            return (null, "INVALID_CODE");

        // Verify the OTP — must be a successful PatientLogin-purpose challenge for THIS patient
        // AND the phone number the challenge was issued to.
        var verify = await otpService.VerifyAsync(request.ChallengeId, request.Code, cancellationToken);

        if (verify.Status != OtpVerificationStatus.Success
            || verify.Purpose != OtpPurpose.PatientLogin
            || verify.SubjectId != patientId
            || !string.Equals(verify.PhoneNumber, normalizedPhone, StringComparison.Ordinal))
            return (null, "INVALID_CODE");

        // The verified OTP binds this patient to the requested phone number.
        var updated = await patientStore.UpdatePhoneAfterVerificationAsync(
            patientId,
            request.NewPhone.Trim(),
            cancellationToken);

        if (!updated) return (null, "NOT_FOUND");

        var patient = await patientStore.GetAsync(patientId, cancellationToken);
        return (patient is null ? null : ToProfileDto(patient), null);
    }

    public async Task<PortalPreferencesDto> GetPreferencesAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        await using var db = await portalDbFactory.CreateDbContextAsync(cancellationToken);
        for (var attempt = 0; ; attempt++)
        {
            var prefs = await db.PatientPreferences
                .FirstOrDefaultAsync(item => item.PatientId == patientId, cancellationToken);
            if (prefs is not null) return ToPreferencesDto(prefs);

            prefs = new PatientPreferences
            {
                PatientId = patientId,
                UpdatedAtUtc = timeProvider.GetUtcNow()
            };
            db.PatientPreferences.Add(prefs);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return ToPreferencesDto(prefs);
            }
            catch (DbUpdateException) when (attempt == 0)
            {
                // Another request created the row between the read and insert.
                db.ChangeTracker.Clear();
            }
        }
    }

    public async Task<PortalPreferencesDto> UpdatePreferencesAsync(
        Guid patientId,
        UpdatePreferencesRequest request,
        CancellationToken cancellationToken = default)
    {
        await using var db = await portalDbFactory.CreateDbContextAsync(cancellationToken);
        for (var attempt = 0; ; attempt++)
        {
            db.ChangeTracker.Clear();
            var prefs = await db.PatientPreferences
                .FirstOrDefaultAsync(item => item.PatientId == patientId, cancellationToken);
            var isNew = prefs is null;
            if (prefs is null)
            {
                prefs = new PatientPreferences { PatientId = patientId };
                db.PatientPreferences.Add(prefs);
            }

            ApplyPreferenceUpdates(prefs, request);
            prefs.UpdatedAtUtc = timeProvider.GetUtcNow();
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return ToPreferencesDto(prefs);
            }
            catch (DbUpdateException) when (isNew && attempt == 0)
            {
                // Another request created the row between the read and insert; retry against it.
            }
        }
    }

    public async Task<DeviceDto> RegisterDeviceAsync(
        Guid patientId,
        RegisterDeviceRequest request,
        CancellationToken cancellationToken = default)
    {
        var device = new PatientDevice
        {
            PatientId = patientId,
            DeviceToken = request.DeviceToken.Trim(),
            Platform = string.IsNullOrWhiteSpace(request.Platform) ? "unknown" : request.Platform.Trim(),
            Label = request.Label?.Trim(),
            RegisteredAtUtc = timeProvider.GetUtcNow()
        };

        await using var db = await portalDbFactory.CreateDbContextAsync(cancellationToken);
        db.PatientDevices.Add(device);
        await db.SaveChangesAsync(cancellationToken);
        return ToDeviceDto(device);
    }

    public async Task<IReadOnlyList<DeviceDto>> ListDevicesAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        await using var db = await portalDbFactory.CreateDbContextAsync(cancellationToken);
        var devices = await db.PatientDevices
            .AsNoTracking()
            .Where(device => device.PatientId == patientId)
            .OrderByDescending(device => device.RegisteredAtUtc)
            .ToListAsync(cancellationToken);
        return devices.Select(ToDeviceDto).ToList();
    }

    public async Task<bool> RemoveDeviceAsync(Guid patientId, Guid deviceId, CancellationToken cancellationToken = default)
    {
        await using var db = await portalDbFactory.CreateDbContextAsync(cancellationToken);
        var device = await db.PatientDevices
            .FirstOrDefaultAsync(item => item.PatientId == patientId && item.DeviceId == deviceId, cancellationToken);
        if (device is null) return false;

        db.PatientDevices.Remove(device);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    private static void ApplyPreferenceUpdates(PatientPreferences prefs, UpdatePreferencesRequest request)
    {
        if (request.Language is not null) prefs.Language = request.Language.Trim();
        if (request.SmsNotifications.HasValue) prefs.SmsNotifications = request.SmsNotifications.Value;
        if (request.EmailNotifications.HasValue) prefs.EmailNotifications = request.EmailNotifications.Value;
        if (request.InAppNotifications.HasValue) prefs.InAppNotifications = request.InAppNotifications.Value;
        if (request.Timezone is not null) prefs.Timezone = request.Timezone.Trim();
    }

    // ---------------------------------------------------------------- mapping

    private static PortalProfileDto ToProfileDto(FaydHealth.Api.Modules.IdentityConsent.Models.Patient p) => new()
    {
        PatientId = p.Id,
        FaydaId = p.FaydaId,
        FullName = p.FullName,
        DateOfBirth = p.DateOfBirth,
        Sex = p.Sex,
        Phone = p.Phone,
        Region = p.Region
    };

    private static PortalPreferencesDto ToPreferencesDto(PatientPreferences p) => new()
    {
        Language = p.Language,
        SmsNotifications = p.SmsNotifications,
        EmailNotifications = p.EmailNotifications,
        InAppNotifications = p.InAppNotifications,
        Timezone = p.Timezone,
        UpdatedAtUtc = p.UpdatedAtUtc
    };

    private static DeviceDto ToDeviceDto(PatientDevice d) => new()
    {
        DeviceId = d.DeviceId,
        Platform = d.Platform,
        Label = d.Label,
        RegisteredAtUtc = d.RegisteredAtUtc
    };

    public async Task<IReadOnlyList<PortalTimelineItemDto>> GetTimelineAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        await using var db = await clinicalDbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Encounters
            .AsNoTracking()
            .Where(visit => visit.PatientId == patientId)
            .OrderByDescending(visit => visit.CreatedAt)
            .Select(visit => new PortalTimelineItemDto
            {
                VisitId = visit.EncounterId,
                FacilityId = visit.FacilityId,
                DoctorId = visit.DoctorId,
                Reason = visit.Reason,
                Status = visit.Status.ToString(),
                CreatedAt = visit.CreatedAt,
                RoutedAt = visit.RoutedAt,
                SealedAt = visit.SealedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<PortalVisitDetailDto?> GetVisitDetailAsync(Guid patientId, Guid visitId, CancellationToken cancellationToken = default)
    {
        await using var db = await clinicalDbFactory.CreateDbContextAsync(cancellationToken);
        var visit = await db.Encounters
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.EncounterId == visitId && item.PatientId == patientId, cancellationToken);
        if (visit is null) return null;

        var vitals = await db.Vitals
            .AsNoTracking()
            .Where(item => item.VisitId == visitId)
            .OrderBy(item => item.RecordedAt)
            .Select(v => new PortalVisitVitalsDto
            {
                VitalsId = v.VitalsId,
                WeightKg = v.WeightKg,
                HeightCm = v.HeightCm,
                SystolicMmHg = v.SystolicMmHg,
                DiastolicMmHg = v.DiastolicMmHg,
                TemperatureC = v.TemperatureC,
                PulseBpm = v.PulseBpm,
                OxygenSaturationPct = v.OxygenSaturationPct,
                RecordedAt = v.RecordedAt
            })
            .ToListAsync(cancellationToken);

        var entries = await db.ClinicalEntries
            .AsNoTracking()
            .Where(entry => entry.EncounterId == visitId)
            .OrderBy(entry => entry.CreatedAt)
            .Select(e => new PortalClinicalEntryDto
            {
                EntryId = e.EntryId,
                Type = e.Type,
                Content = e.Content,
                DiagnosisCode = e.DiagnosisCode,
                DiagnosisDescription = e.DiagnosisDescription,
                Allergies = e.Allergies,
                Procedures = e.Procedures,
                AuthorId = e.AuthorId,
                CreatedAt = e.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new PortalVisitDetailDto
        {
            VisitId = visit.EncounterId,
            PatientId = visit.PatientId,
            FacilityId = visit.FacilityId,
            DoctorId = visit.DoctorId,
            Reason = visit.Reason,
            Status = visit.Status.ToString(),
            CreatedAt = visit.CreatedAt,
            RoutedAt = visit.RoutedAt,
            SealedAt = visit.SealedAt,
            Vitals = vitals,
            Entries = entries
        };
    }

    public async Task<IReadOnlyList<PortalAccessLogDto>> GetAccessLogAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var events = await auditLogReader.GetByPatientAsync(patientId, cancellationToken);
        return events
            .Select(e => new PortalAccessLogDto
            {
                Id = e.Id,
                OccurredAt = e.OccurredAt,
                Action = e.Action,
                Outcome = e.Outcome,
                ActorId = e.ActorId,
                ActorRole = e.ActorRole,
                FacilityId = e.FacilityId,
                ConsentId = e.ConsentId,
                Details = e.Details
            })
            .ToList();
    }

    public async Task<IReadOnlyList<PortalPrescriptionDto>> GetPrescriptionsAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var list = await prescriptions.ListMineAsync();
        return list.Select(p => new PortalPrescriptionDto
        {
            PrescriptionId = p.PrescriptionId,
            VisitId = p.VisitId,
            Status = p.Status,
            IssuedAtUtc = p.IssuedAtUtc,
            ExpiresAtUtc = p.ExpiresAtUtc,
            CompletedAtUtc = p.CompletedAtUtc,
            CancelledAtUtc = p.CancelledAtUtc,
            DoctorName = p.DoctorName,
            FacilityId = p.FacilityId?.ToString(),
            Notes = p.Notes,
            Items = p.Items.Select(i => new PortalPrescriptionItemDto
            {
                ItemId = i.ItemId,
                DrugName = i.DrugName,
                Strength = i.Strength,
                Form = i.Form,
                Dose = i.Dose,
                Frequency = i.Frequency,
                DurationDays = i.DurationDays,
                Quantity = i.Quantity,
                DispensedQuantity = i.DispensedQuantity,
                RemainingQuantity = i.RemainingQuantity,
                Instructions = i.Instructions
            }).ToList()
        }).ToList();
    }

    public async Task<IReadOnlyList<PortalScheduleDto>> GetScheduleAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var list = await prescriptions.MySchedulesAsync();
        return list.Select(s => new PortalScheduleDto
        {
            Id = s.Id,
            PrescriptionItemId = s.PrescriptionItemId,
            PrescriptionId = s.PrescriptionId,
            DrugName = s.DrugName,
            Strength = s.Strength,
            PrescribedDose = s.PrescribedDose,
            TimesPerDay = s.TimesPerDay,
            GapHours = s.GapHours,
            DurationDays = s.DurationDays,
            StartDateUtc = s.StartDateUtc,
            EndDateUtc = s.EndDateUtc,
            FoodInstructions = s.FoodInstructions,
            Notes = s.Notes,
            IsActive = s.IsActive
        }).ToList();
    }

    public async Task<PortalSummaryDto?> GetSummaryAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var patient = await patientStore.GetAsync(patientId, cancellationToken);
        if (patient is null) return null;

        int visitCount;
        await using (var db = await clinicalDbFactory.CreateDbContextAsync(cancellationToken))
        {
            visitCount = await db.Encounters.CountAsync(visit => visit.PatientId == patientId, cancellationToken);
        }

        var prescriptionsList = await prescriptions.ListMineAsync();
        var schedulesList = await prescriptions.MySchedulesAsync();

        var lines = new List<string>
        {
            $"FydaHealth — Personal Health Summary",
            $"Generated: {DateTimeOffset.UtcNow:u}",
            "",
            $"Patient: {patient.FullName}",
            $"Fayda ID: {patient.FaydaId}",
            $"Date of birth: {patient.DateOfBirth:yyyy-MM-dd}",
            $"Sex: {patient.Sex}",
            $"Phone: {patient.Phone}",
            $"Region: {patient.Region}",
            "",
            $"Total visits: {visitCount}",
            $"Total prescriptions: {prescriptionsList.Count}",
            $"Active medication schedules: {schedulesList.Count(s => s.IsActive)}"
        };

        return new PortalSummaryDto
        {
            PatientId = patient.Id,
            FullName = patient.FullName,
            DateOfBirth = patient.DateOfBirth,
            Sex = patient.Sex,
            VisitCount = visitCount,
            PrescriptionCount = prescriptionsList.Count,
            ActiveScheduleCount = schedulesList.Count(s => s.IsActive),
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Content = string.Join("\n", lines)
        };
    }
}