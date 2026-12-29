using FydaHealth.Api.Modules.Audit.DTOs;
using FydaHealth.Api.Modules.Audit.Services;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FydaHealth.Api.Modules.Notifications.DTOs;
using FydaHealth.Api.Modules.Notifications.Services;
using FydaHealth.Api.Modules.PatientPortal.Services;
using FaydHealth.Api.Shared.Auditing;
using FaydaHealth.Pharmacy.Models;
using FaydaHealth.Pharmacy.Services;
using FaydaHealth.Prescriptions.Models;
using FaydaHealth.Prescriptions.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Xunit;

namespace FydaHealth.Api.Tests;

[Collection(PostgresTestDatabase.CollectionName)]
public sealed class PostgresModulePersistenceTests(PostgresTestDatabase database)
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    [PostgresFact]
    public async Task PharmacyAndPrescriptions_PersistCatalogPrescriptionAndMedicationReadModel()
    {
        await database.ResetAsync();
        var pharmacyOptions = database.OptionsFor<PharmacyDbContext>(PharmacyDbContext.Schema);
        var prescriptionOptions = database.OptionsFor<PrescriptionDbContext>(PrescriptionDbContext.Schema);
        Guid drugId;

        string drugName;
        string drugStrength;
        string drugForm;
        string drugAtcCode;

        await using (var pharmacyDb = new PharmacyDbContext(pharmacyOptions))
        {
            await PharmacySeeder.SeedAsync(pharmacyDb, Guid.NewGuid());
            Assert.Equal(6, await pharmacyDb.Drugs.CountAsync());
            Assert.Equal(6, await pharmacyDb.DrugVersions.CountAsync());

            var drug = await pharmacyDb.Drugs.SingleAsync(item => item.Name == "Warfarin");
            Assert.True(drug.PriceEtb > 0);
            drugId = drug.Id;
            drugName = drug.Name;
            drugStrength = drug.Strength;
            drugForm = drug.Form;
            drugAtcCode = drug.AtcCode;
        }

        var patientId = Guid.NewGuid();
        var doctorId = Guid.NewGuid();
        var facilityId = Guid.NewGuid();

        await using (var prescriptionDb = new PrescriptionDbContext(prescriptionOptions))
        {
            await PrescriptionSeeder.SeedDemoAsync(
                prescriptionDb,
                patientId,
                "Test Patient",
                doctorId,
                "Test Doctor",
                facilityId,
                [
                    new PrescriptionSeeder.DemoItem(
                        drugId,
                        drugName,
                        drugStrength,
                        drugForm,
                        drugAtcCode,
                        "1 tablet",
                        "once daily",
                        7,
                        7,
                        0,
                        "Take at night")
                ]);

            var prescription = await prescriptionDb.Prescriptions
                .Include(item => item.Items)
                .SingleAsync(item => item.PatientId == patientId);
            var item = Assert.Single(prescription.Items);
            var dispensation = new Dispensation
            {
                PrescriptionId = prescription.Id,
                PharmacistId = Guid.NewGuid(),
                PharmacistName = "Test Pharmacist",
                FacilityId = facilityId,
                BatchNumber = "BATCH-001",
                DispensedAtUtc = Now.UtcDateTime
            };
            dispensation.DispensationItems.Add(new DispensationItem
            {
                PrescriptionItemId = item.Id,
                DispensedDrugId = item.DrugId,
                DispensedDrugName = item.DrugName,
                DispensedStrength = item.Strength,
                Quantity = 7,
                BatchNumber = "BATCH-001",
                DispensedAtUtc = Now.UtcDateTime
            });
            prescriptionDb.Dispensations.Add(dispensation);
            await prescriptionDb.SaveChangesAsync();

            // A negative stock value must be rejected by the PostgreSQL check constraint.
            await using var validationPharmacyDb = new PharmacyDbContext(pharmacyOptions);
            validationPharmacyDb.Drugs.Add(new Drug
            {
                Name = "Invalid Stock Drug",
                Strength = "1 mg",
                Form = "tablet",
                AtcCode = "X00XX00",
                StockQuantity = -1
            });
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => validationPharmacyDb.SaveChangesAsync());
            var postgres = Assert.IsType<PostgresException>(exception.InnerException);
            Assert.Equal(PostgresErrorCodes.CheckViolation, postgres.SqlState);
            Assert.Equal("ck_drugs_stock_range", postgres.ConstraintName);
        }

        await using (var prescriptionDb = new PrescriptionDbContext(prescriptionOptions))
        {
            var service = new MedicationReadService(prescriptionDb);
            var requests = await service.GetRequestsAsync(patientId);
            var request = Assert.Single(requests);
            Assert.Equal(patientId, request.PatientId);
            Assert.Equal(doctorId, request.DoctorId);
            Assert.Equal("Warfarin", request.DrugName);
            Assert.Equal("1 tablet", request.Dose);
            Assert.Equal("once daily", request.Frequency);
            Assert.Equal(7, request.Quantity);
            Assert.Equal("Open", request.Status);

            var dispenses = await service.GetDispensesAsync(patientId);
            var dispense = Assert.Single(dispenses);
            Assert.Equal("Warfarin", dispense.DrugName);
            Assert.Equal(7, dispense.Quantity);
            Assert.Equal("BATCH-001", dispense.BatchNumber);
            Assert.Equal("Open", dispense.PrescriptionStatus);
        }
    }

    [PostgresFact]
    public async Task AuditNotificationsAndPortalState_PersistAcrossServiceInstances()
    {
        await database.ResetAsync();
        var auditFactory = new TestAuditDbFactory(database.OptionsFor<AuditDbContext>(AuditDbContext.Schema));
        var clinicalFactory = new TestClinicalDbFactory(database.OptionsFor<ClinicalDbContext>(ClinicalDbContext.Schema));
        var portalFactory = new TestPortalDbFactory(database.OptionsFor<PortalDbContext>(PortalDbContext.Schema));
        var clock = new TestTimeProvider(Now);
        var patientId = Guid.NewGuid();
        var facilityId = Guid.NewGuid();
        var consentId = Guid.NewGuid();

        var auditEvent = AuditEvent.Create(
            Now,
            "consent.granted",
            "success",
            actorId: Guid.NewGuid(),
            actorRole: "FacilityAdmin",
            patientId: patientId,
            facilityId: facilityId,
            consentId: consentId,
            details: "Granted at registration");
        var auditLog = new AuditEventStore(
            auditFactory,
            NullLogger<AuditEventStore>.Instance,
            clock);
        await auditLog.RecordAsync(auditEvent);

        var readLog = new AuditEventStore(
            auditFactory,
            NullLogger<AuditEventStore>.Instance,
            clock);
        var storedEvents = await readLog.GetByPatientAsync(patientId);
        var storedEvent = Assert.Single(storedEvents);
        Assert.Equal(auditEvent.Id, storedEvent.Id);
        Assert.Equal("consent.granted", storedEvent.Action);

        var auditService = new AuditService(auditFactory, clinicalFactory, clock);
        var ingested = await auditService.IngestAsync(new IngestAuditEventRequest
        {
            ActorId = Guid.NewGuid(),
            ActorRole = "Pharmacist",
            Action = "login.failed",
            PatientUserId = patientId,
            Detail = "Invalid credentials",
            Source = "pharmacy",
            IpAddress = "127.0.0.1"
        });
        Assert.Equal("pharmacy", ingested.Source);
        Assert.Equal("login.failed", ingested.Action);

        var alerts = await auditService.ListAlertsAsync();
        var alert = Assert.Single(alerts);
        Assert.Equal("High", alert.Severity);
        Assert.Contains("login.failed", alert.Title);
        Assert.NotEqual(Guid.Empty, alert.RelatedEventId);

        var integrity = await auditService.CheckIntegrityAsync();
        Assert.True(integrity.ClinicalAuditChainValid);
        Assert.Equal(1, integrity.IdentityAuditCount);
        Assert.Equal(1, integrity.IngestedAuditCount);

        var export = await auditService.CreateExportAsync(new CreateAuditExportRequest());
        Assert.Equal("Completed", export.Status);
        Assert.Equal(2, export.EventCount);

        var notificationService = new NotificationService(portalFactory, clock);
        var recipientId = Guid.NewGuid();
        var created = await notificationService.IngestAsync(new IngestNotificationRequest
        {
            RecipientId = recipientId,
            Channel = "InApp",
            Title = "Prescription ready",
            Body = "Your prescription is ready for pickup.",
            SourceModule = "prescriptions"
        });
        Assert.Null(created.ReadAtUtc);

        var reloadedService = new NotificationService(portalFactory, clock);
        var notifications = await reloadedService.ListForUserAsync(recipientId);
        var notification = Assert.Single(notifications);
        Assert.Equal(created.NotificationId, notification.NotificationId);
        Assert.False(notification.IsRead);

        var read = await reloadedService.MarkReadAsync(created.NotificationId, recipientId);
        Assert.NotNull(read);
        Assert.NotNull(read.ReadAtUtc);
        Assert.True(read.IsRead);

        await using var portalDb = new PortalDbContext(database.OptionsFor<PortalDbContext>(PortalDbContext.Schema));
        var storedNotification = await portalDb.Notifications.SingleAsync(
            item => item.NotificationId == created.NotificationId);
        Assert.NotNull(storedNotification.ReadAtUtc);
        Assert.Equal("Prescription ready", storedNotification.Title);
    }
}
