using FydaHealth.Api.Modules.PatientPortal.DTOs;
using FydaHealth.Api.Modules.PatientPortal.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FydaHealth.Api.Modules.Intake.Models;
using FaydHealth.Api.Shared.Auditing;
using RxServices = FaydaHealth.Prescriptions.Services;
using RxDtos = FaydaHealth.Prescriptions.DTOs;

namespace FydaHealth.Api.Modules.PatientPortal.Services;

public sealed class PatientPortalService(
    IPatientStore patientStore,
    IOtpService otpService,
    InMemoryPortalStore portalStore,
    InMemoryStore clinicalStore,
    IAuditLogger identityAuditLogger,
    RxServices.IPrescriptionService prescriptions) : IPatientPortalService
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
        if (string.IsNullOrWhiteSpace(request.NewPhone) || request.NewPhone.Trim().Length < 7)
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
        // Verify the OTP — must be a successful PatientLogin-purpose challenge for THIS patient.
        var verify = await otpService.VerifyAsync(request.ChallengeId, request.Code, cancellationToken);

        if (verify.Status != OtpVerificationStatus.Success
            || verify.Purpose != OtpPurpose.PatientLogin
            || verify.SubjectId != patientId)
            return (null, "INVALID_CODE");

        // The client sent the same NewPhone they requested the OTP for — trust comes from the OTP.
        var updated = await patientStore.UpdatePhoneAfterVerificationAsync(
            patientId,
            request.NewPhone.Trim(),
            cancellationToken);

        if (!updated) return (null, "NOT_FOUND");

        var patient = await patientStore.GetAsync(patientId, cancellationToken);
        return (patient is null ? null : ToProfileDto(patient), null);
    }

    public Task<PortalPreferencesDto> GetPreferencesAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var prefs = portalStore.GetOrCreate(patientId);
        return Task.FromResult(ToPreferencesDto(prefs));
    }

    public Task<PortalPreferencesDto> UpdatePreferencesAsync(
        Guid patientId,
        UpdatePreferencesRequest request,
        CancellationToken cancellationToken = default)
    {
        var prefs = portalStore.GetOrCreate(patientId);
        if (request.Language is not null) prefs.Language = request.Language.Trim();
        if (request.SmsNotifications.HasValue) prefs.SmsNotifications = request.SmsNotifications.Value;
        if (request.EmailNotifications.HasValue) prefs.EmailNotifications = request.EmailNotifications.Value;
        if (request.InAppNotifications.HasValue) prefs.InAppNotifications = request.InAppNotifications.Value;
        if (request.Timezone is not null) prefs.Timezone = request.Timezone.Trim();
        portalStore.Save(prefs);
        return Task.FromResult(ToPreferencesDto(prefs));
    }

    public Task<DeviceDto> RegisterDeviceAsync(
        Guid patientId,
        RegisterDeviceRequest request,
        CancellationToken cancellationToken = default)
    {
        var device = new PatientDevice
        {
            PatientId = patientId,
            DeviceToken = request.DeviceToken.Trim(),
            Platform = string.IsNullOrWhiteSpace(request.Platform) ? "unknown" : request.Platform.Trim(),
            Label = request.Label?.Trim()
        };
        portalStore.AddDevice(device);
        return Task.FromResult(ToDeviceDto(device));
    }

    public Task<IReadOnlyList<DeviceDto>> ListDevicesAsync(Guid patientId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<DeviceDto>>(
            portalStore.ListDevices(patientId).Select(ToDeviceDto).ToList());

    public Task<bool> RemoveDeviceAsync(Guid patientId, Guid deviceId, CancellationToken cancellationToken = default)
        => Task.FromResult(portalStore.RemoveDevice(patientId, deviceId));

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

    public Task<IReadOnlyList<PortalTimelineItemDto>> GetTimelineAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        lock (clinicalStore.SyncRoot)
        {
            var items = clinicalStore.Encounters
                .Where(v => v.PatientId == patientId)
                .OrderByDescending(v => v.CreatedAt)
                .Select(v => new PortalTimelineItemDto
                {
                    VisitId = v.EncounterId,
                    FacilityId = v.FacilityId,
                    DoctorId = v.DoctorId,
                    Reason = v.Reason,
                    Status = v.Status.ToString(),
                    CreatedAt = v.CreatedAt,
                    RoutedAt = v.RoutedAt,
                    SealedAt = v.SealedAt
                })
                .ToList();

            return Task.FromResult<IReadOnlyList<PortalTimelineItemDto>>(items);
        }
    }

    public Task<PortalVisitDetailDto?> GetVisitDetailAsync(Guid patientId, Guid visitId, CancellationToken cancellationToken = default)
    {
        lock (clinicalStore.SyncRoot)
        {
            var visit = clinicalStore.Encounters.FirstOrDefault(v => v.EncounterId == visitId);
            if (visit is null) return Task.FromResult<PortalVisitDetailDto?>(null);

            // Ownership check — a patient can only see their own visit.
            if (visit.PatientId != patientId) return Task.FromResult<PortalVisitDetailDto?>(null);

            var vitals = clinicalStore.Vitals
                .Where(v => v.VisitId == visitId)
                .OrderBy(v => v.RecordedAt)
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
                .ToList();

            var entries = clinicalStore.ClinicalEntries
                .Where(e => e.EncounterId == visitId)
                .OrderBy(e => e.CreatedAt)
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
                .ToList();

            var dto = new PortalVisitDetailDto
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

            return Task.FromResult<PortalVisitDetailDto?>(dto);
        }
    }

    public Task<IReadOnlyList<PortalAccessLogDto>> GetAccessLogAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        if (identityAuditLogger is not InMemoryAuditLogger identity)
            return Task.FromResult<IReadOnlyList<PortalAccessLogDto>>([]);

        var events = identity.Events
            .Where(e => e.PatientId == patientId)
            .OrderByDescending(e => e.OccurredAt)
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

        return Task.FromResult<IReadOnlyList<PortalAccessLogDto>>(events);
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

        var visitCount = 0;
        lock (clinicalStore.SyncRoot)
        {
            visitCount = clinicalStore.Encounters.Count(v => v.PatientId == patientId);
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