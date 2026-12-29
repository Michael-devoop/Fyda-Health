using FydaHealth.Api.Modules.Audit.DTOs;
using FydaHealth.Api.Modules.Audit.Models;
using FydaHealth.Api.Modules.Audit.Services;
using FydaHealth.Api.Modules.Notifications.DTOs;
using FydaHealth.Api.Modules.Notifications.Services;
using FydaHealth.Api.Modules.PatientPortal.DTOs;
using FydaHealth.Api.Modules.PatientPortal.Models;
using FydaHealth.Api.Modules.PatientPortal.Services;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Auditing;
using FaydHealth.Api.Shared.Notifications;
using FaydaHealth.Prescriptions.DTOs;
using PrescriptionServices = FaydaHealth.Prescriptions.Services;
using Xunit;

namespace FydaHealth.Api.Tests;

public sealed class Phase7PersistenceTests
{
    [Fact]
    public async Task Audit_AlertsAndExports_PersistAcrossServiceInstances()
    {
        var auditFactory = TestAuditDbFactory.Create();
        var clinicalFactory = TestClinicalDbFactory.Create();
        var service = new AuditService(auditFactory, clinicalFactory, TimeProvider.System);

        var ingested = await service.IngestAsync(new IngestAuditEventRequest
        {
            ActorId = Guid.NewGuid(),
            ActorRole = "Doctor",
            Action = "login.denied",
            Detail = "Invalid password"
        });

        var alert = Assert.Single(await service.ListAlertsAsync());
        Assert.Equal("High", alert.Severity);
        Assert.Equal("Open", alert.Status);
        Assert.Equal(ingested.Id, alert.RelatedEventId);

        var updated = await service.UpdateAlertAsync(alert.AlertId, new UpdateAlertRequest
        {
            Status = "Resolved",
            AssignedTo = "admin-1",
            ResolutionNote = "Handled"
        });
        Assert.NotNull(updated);
        Assert.Equal("Resolved", updated.Status);
        Assert.Equal("admin-1", updated.AssignedTo);
        Assert.NotNull(updated.ResolvedAtUtc);

        var export = await service.CreateExportAsync(new CreateAuditExportRequest());
        Assert.Equal("Completed", export.Status);
        Assert.Equal(1, export.EventCount);
        Assert.Contains(export.ExportId.ToString(), export.DownloadUrl);

        var restarted = new AuditService(auditFactory, clinicalFactory, TimeProvider.System);
        var persistedAlert = Assert.Single(await restarted.ListAlertsAsync());
        Assert.Equal("Resolved", persistedAlert.Status);
        Assert.Equal("admin-1", persistedAlert.AssignedTo);
        Assert.Equal("Handled", persistedAlert.ResolutionNote);
        Assert.NotNull(persistedAlert.ResolvedAtUtc);

        var persistedExport = Assert.Single(await auditFactory.AllAsync<AuditExportRecord>());
        Assert.Equal(export.ExportId, persistedExport.ExportId);
        Assert.Equal(1, persistedExport.EventCount);
    }

    [Fact]
    public async Task Notifications_PersistReadStateAndIsolateRecipients()
    {
        var factory = TestPortalDbFactory.Create();
        var recipientId = Guid.NewGuid();
        var otherRecipientId = Guid.NewGuid();
        var service = new NotificationService(factory, TimeProvider.System);

        var ingested = await service.IngestAsync(new IngestNotificationRequest
        {
            RecipientId = recipientId,
            Channel = " ",
            Title = " Prescription ready ",
            Body = " Pick up at pharmacy ",
            SourceModule = " prescriptions "
        });

        Assert.Equal("InApp", ingested.Channel);
        Assert.Equal("Prescription ready", ingested.Title);
        Assert.Equal("prescriptions", ingested.SourceModule);
        Assert.False(ingested.IsRead);
        Assert.Single(await service.ListForUserAsync(recipientId));
        Assert.Empty(await service.ListForUserAsync(otherRecipientId));
        Assert.Null(await service.MarkReadAsync(ingested.NotificationId, otherRecipientId));

        var read = await service.MarkReadAsync(ingested.NotificationId, recipientId);
        Assert.NotNull(read);
        Assert.True(read.IsRead);
        Assert.NotNull(read.ReadAtUtc);

        var restarted = new NotificationService(factory, TimeProvider.System);
        var persisted = Assert.Single(await restarted.ListForUserAsync(recipientId));
        Assert.Equal(ingested.NotificationId, persisted.NotificationId);
        Assert.Equal("Pick up at pharmacy", persisted.Body);
        Assert.NotNull(persisted.ReadAtUtc);
    }

    [Fact]
    public async Task Portal_PreferencesAndDevices_PersistAcrossServiceInstances()
    {
        var portalFactory = TestPortalDbFactory.Create();
        var patientId = Guid.NewGuid();
        var service = CreatePortalService(portalFactory);

        var defaults = await service.GetPreferencesAsync(patientId);
        Assert.Equal("en", defaults.Language);
        Assert.True(defaults.SmsNotifications);
        Assert.True(defaults.EmailNotifications);
        Assert.True(defaults.InAppNotifications);

        var updated = await service.UpdatePreferencesAsync(patientId, new UpdatePreferencesRequest
        {
            Language = " am ",
            SmsNotifications = false,
            EmailNotifications = false,
            InAppNotifications = false,
            Timezone = " Africa/Addis_Ababa "
        });
        Assert.Equal("am", updated.Language);
        Assert.False(updated.SmsNotifications);
        Assert.False(updated.EmailNotifications);
        Assert.False(updated.InAppNotifications);
        Assert.Equal("Africa/Addis_Ababa", updated.Timezone);

        var restarted = CreatePortalService(portalFactory);
        var persistedPreferences = await restarted.GetPreferencesAsync(patientId);
        Assert.Equal("am", persistedPreferences.Language);
        Assert.False(persistedPreferences.SmsNotifications);
        Assert.False(persistedPreferences.EmailNotifications);
        Assert.False(persistedPreferences.InAppNotifications);
        Assert.Equal("Africa/Addis_Ababa", persistedPreferences.Timezone);

        var firstDevice = await restarted.RegisterDeviceAsync(patientId, new RegisterDeviceRequest
        {
            DeviceToken = " token-1 ",
            Platform = "ios",
            Label = " Phone "
        });
        Assert.Equal("ios", firstDevice.Platform);
        Assert.Equal("Phone", firstDevice.Label);

        var secondDevice = await restarted.RegisterDeviceAsync(patientId, new RegisterDeviceRequest
        {
            DeviceToken = "token-2",
            Platform = "web"
        });
        Assert.Equal(2, (await restarted.ListDevicesAsync(patientId)).Count);
        Assert.True(await restarted.RemoveDeviceAsync(patientId, firstDevice.DeviceId));
        Assert.False(await restarted.RemoveDeviceAsync(patientId, firstDevice.DeviceId));

        var finalService = CreatePortalService(portalFactory);
        var remaining = Assert.Single(await finalService.ListDevicesAsync(patientId));
        Assert.Equal(secondDevice.DeviceId, remaining.DeviceId);
        Assert.Single(await portalFactory.AllAsync<PatientPreferences>());
        Assert.Single(await portalFactory.AllAsync<PatientDevice>());
    }

    [Fact]
    public async Task Portal_PhoneChangeOtpIsBoundToRequestedPhone()
    {
        var portalFactory = TestPortalDbFactory.Create();
        var patients = new InMemoryPatientStore();
        var patientId = Guid.NewGuid();
        await patients.AddAsync(new Patient
        {
            Id = patientId,
            FaydaId = "3078213602903794",
            FullName = "Portal Patient",
            DateOfBirth = new DateOnly(1990, 1, 1),
            Sex = "F",
            Phone = "0911000000",
            Region = "Addis Ababa"
        });
        var otpService = new InMemoryOtpService(new NoopNotificationSender(), TimeProvider.System, () => "123456");
        var service = new PatientPortalService(
            patients,
            otpService,
            portalFactory,
            TestClinicalDbFactory.Create(),
            new EmptyAuditLogReader(),
            new UnusedPrescriptionService(),
            TimeProvider.System);

        var issued = await service.RequestPhoneChangeAsync(patientId, new RequestContactVerifyRequest
        {
            NewPhone = "0911223344"
        });
        Assert.NotNull(issued);

        var mismatch = await service.ConfirmPhoneChangeAsync(patientId, new ConfirmContactVerifyRequest
        {
            ChallengeId = issued!.ChallengeId,
            Code = "123456",
            NewPhone = "0919999999"
        });
        Assert.Null(mismatch.Profile);
        Assert.Equal("INVALID_CODE", mismatch.Error);
        Assert.Equal("0911000000", (await patients.GetAsync(patientId))!.Phone);

        var reissued = await service.RequestPhoneChangeAsync(patientId, new RequestContactVerifyRequest
        {
            NewPhone = "0911223344"
        });
        var confirmed = await service.ConfirmPhoneChangeAsync(patientId, new ConfirmContactVerifyRequest
        {
            ChallengeId = reissued!.ChallengeId,
            Code = "123456",
            NewPhone = "0911223344"
        });
        Assert.Null(confirmed.Error);
        Assert.Equal("0911223344", confirmed.Profile!.Phone);
    }

    private static PatientPortalService CreatePortalService(TestPortalDbFactory portalFactory) =>
        new(
            new InMemoryPatientStore(),
            new InMemoryOtpService(new NoopNotificationSender(), TimeProvider.System),
            portalFactory,
            TestClinicalDbFactory.Create(),
            new EmptyAuditLogReader(),
            new UnusedPrescriptionService(),
            TimeProvider.System);

    private sealed class NoopNotificationSender : INotificationSender
    {
        public Task SendOtpAsync(string phoneNumber, string code, string purpose, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task SendStaffInviteAsync(string phoneNumber, string inviteCode, DateTimeOffset expiresAt, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task SendConsentReceiptAsync(
            Guid patientId,
            Guid facilityId,
            string purpose,
            DateTimeOffset expiresAt,
            bool revoked,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task SendEmergencyAccessNoticeAsync(
            Guid patientId,
            Guid facilityId,
            string reason,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class EmptyAuditLogReader : IAuditLogReader
    {
        public Task<IReadOnlyList<AuditEvent>> GetByPatientAsync(
            Guid patientId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<AuditEvent>>([]);
    }

    private sealed class UnusedPrescriptionService : PrescriptionServices.IPrescriptionService
    {
        public Task<PrescriptionCheckResponse> CheckAsync(PrescriptionCheckRequest request, string ip)
            => throw new NotSupportedException();

        public Task<PrescriptionDto> CreateForVisitAsync(Guid visitId, CreateVisitPrescriptionRequest request, string ip)
            => throw new NotSupportedException();

        public Task<PrescriptionDto> GetAsync(Guid prescriptionId, string ip)
            => throw new NotSupportedException();

        public Task<PrescriptionDto> CancelAsync(Guid prescriptionId, CancelPrescriptionRequest request, string ip)
            => throw new NotSupportedException();

        public Task<PatientMedicationHistoryDto> MedicationsForPatientAsync(Guid patientId, string ip)
            => throw new NotSupportedException();

        public Task<List<PrescriptionDto>> ForPatientAsync(Guid patientId, string? status, string ip)
            => throw new NotSupportedException();

        public Task<List<PrescriptionDto>> ListMineAsync()
            => throw new NotSupportedException();

        public Task<List<ScheduleDto>> MySchedulesAsync()
            => throw new NotSupportedException();

        public Task<PatientMedicationHistoryDto> HistoryForMeAsync()
            => throw new NotSupportedException();
    }
}
