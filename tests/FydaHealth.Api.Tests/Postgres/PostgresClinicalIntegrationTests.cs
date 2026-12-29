using System.Text;
using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FydaHealth.Api.Modules.Laboratory.Models;
using FydaHealth.Api.Modules.Laboratory.Services;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Authorization;
using FaydHealth.Api.Shared.Authorization.Consent;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace FydaHealth.Api.Tests;

[Collection(PostgresTestDatabase.CollectionName)]
public sealed class PostgresClinicalIntegrationTests(PostgresTestDatabase database)
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    [PostgresFact]
    public async Task ClinicalAndLaboratoryWrites_PersistArraysBytesAuditChainAndPartialUniqueIndex()
    {
        await database.ResetAsync();
        var identityOptions = database.OptionsFor<IdentityDbContext>(IdentityDbContext.Schema);
        var clinicalOptions = database.OptionsFor<ClinicalDbContext>(ClinicalDbContext.Schema);
        var laboratoryOptions = database.OptionsFor<LaboratoryDbContext>(LaboratoryDbContext.Schema);
        var clock = new TestTimeProvider(Now);
        var patientId = Guid.NewGuid();
        var facilityId = Guid.NewGuid();
        var facility = facilityId.ToString();
        const string doctorId = "doctor-1";
        const string technicianId = "tech-1";

        await using var identityDb = new IdentityDbContext(identityOptions);
        var patients = new PostgresPatientStore(identityDb);
        await patients.AddAsync(new Patient
        {
            Id = patientId,
            FaydaId = "3078213602903794",
            FullName = "Almaz Bekele",
            DateOfBirth = new DateOnly(1992, 3, 11),
            Sex = "Female",
            Phone = "0911223344",
            Region = "Addis Ababa",
            CreatedAt = Now
        });

        var grants = new PostgresConsentGrantStore(identityDb);
        Assert.True(await grants.AddAsync(new ConsentGrant
        {
            PatientId = patientId,
            FacilityId = facilityId,
            Scope = ConsentScope.FullHistory,
            Purpose = "treatment",
            FaydaSubject = "3078213602903794",
            IdentityVerifiedAt = Now,
            ExpiresAt = Now.AddHours(12),
            Status = ConsentStatus.Active,
            CreatedAt = Now.AddMinutes(-5)
        }));

        var consentChecker = new ConsentGrantChecker(grants, clock);
        var clinicalFactory = new TestClinicalDbFactory(clinicalOptions);
        var laboratoryFactory = new TestLaboratoryDbFactory(laboratoryOptions);
        var service = new ClinicalRecordsService(
            clinicalFactory,
            laboratoryFactory,
            patients,
            consentChecker,
            new TestMedicationReadService(),
            clock);

        var doctor = new ActorContext(doctorId, AuthorizationRoles.Doctor, facility, ConsentState.Unknown, null);
        var technician = new ActorContext(technicianId, AuthorizationRoles.LabTechnician, facility, ConsentState.Unknown, null);
        const string ip = "127.0.0.1";

        var visit = await service.CreateEncounter(new CreateEncounterRequest
        {
            PatientId = patientId,
            DoctorId = doctorId,
            FacilityId = facility
        }, doctor, ip);

        var entry = await service.CreateEntry(visit.EncounterId, new CreateClinicalEntryRequest
        {
            Type = "Progress",
            Content = "Patient reviewed.",
            DiagnosisCode = "J45",
            DiagnosisDescription = "Asthma",
            Allergies = ["Penicillin"],
            Procedures = ["CBC"],
            AuthorId = doctorId,
            FacilityId = facility
        }, doctor, ip);
        Assert.Equal(["Penicillin"], entry.Allergies);
        Assert.Equal(["CBC"], entry.Procedures);

        var attachmentBytes = Encoding.UTF8.GetBytes("clinical attachment payload");
        var attachment = await service.AddAttachment(
            visit.EncounterId,
            "note.txt",
            "text/plain",
            attachmentBytes,
            doctorId,
            doctor,
            ip);
        var storedAttachment = await service.GetAttachmentContent(attachment.AttachmentId, doctor, ip);
        Assert.Equal(attachmentBytes, storedAttachment.Content);
        Assert.Equal(attachment.Sha256, storedAttachment.Sha256);

        var order = await service.CreateLabOrder(visit.EncounterId, new CreateLabOrderRequest
        {
            DoctorId = doctorId,
            Test = "Complete Blood Count",
            TestCode = "CBC",
            Priority = "Routine"
        }, doctor, ip);

        var initial = await service.SubmitLabResult(order.OrderId, new SubmitLabResultRequest
        {
            TechnicianId = technicianId,
            Value = "Normal",
            Unit = "cells/uL",
            RefRange = "4000-11000"
        }, technician, ip);
        Assert.Null(initial.CorrectionOfResultId);

        var correction = await service.CreateLabResultCorrection(initial.LabId, new CreateLabResultCorrectionRequest
        {
            TechnicianId = technicianId,
            Value = "Elevated",
            Unit = "cells/uL",
            RefRange = "4000-11000",
            Reason = "Repeat sample"
        }, technician, ip);
        Assert.Equal(initial.LabId, correction.CorrectionOfResultId);
        Assert.Equal("Repeat sample", correction.CorrectionReason);

        Assert.True(await service.VerifyAuditChain());

        await using (var clinicalDb = new ClinicalDbContext(clinicalOptions))
        {
            var storedVisit = await clinicalDb.Encounters.SingleAsync(item => item.EncounterId == visit.EncounterId);
            Assert.Equal(EncounterStatus.AwaitingDoctor, storedVisit.Status);

            var storedEntry = await clinicalDb.ClinicalEntries.SingleAsync(item => item.EntryId == entry.EntryId);
            Assert.Equal(["Penicillin"], storedEntry.Allergies);
            Assert.Equal(["CBC"], storedEntry.Procedures);

            var notifications = await clinicalDb.ClinicalNotifications
                .Where(item => item.VisitId == visit.EncounterId)
                .ToListAsync();
            var notification = Assert.Single(notifications);
            Assert.Equal(NotificationType.LabResultReady, notification.Type);
            Assert.Equal(doctorId, notification.RecipientId);

            var auditLogs = await clinicalDb.AuditLogs
                .OrderBy(item => item.Sequence)
                .ToListAsync();
            Assert.Equal(7, auditLogs.Count);
            Assert.True(ClinicalAuditChain.Verify(auditLogs));
            Assert.Contains(auditLogs, log => log.Action == "LabResultCorrected");
        }

        await using (var laboratoryDb = new LaboratoryDbContext(laboratoryOptions))
        {
            var storedOrder = await laboratoryDb.LabOrders.SingleAsync(item => item.OrderId == order.OrderId);
            Assert.Equal(LabOrderStatus.Completed, storedOrder.Status);

            var results = await laboratoryDb.LabResults
                .Where(item => item.OrderId == order.OrderId)
                .OrderBy(item => item.RecordedAt)
                .ThenBy(item => item.LabId)
                .ToListAsync();
            Assert.Equal(2, results.Count);
            Assert.Single(results, result => result.CorrectionOfResultId is null);
            Assert.Single(results, result => result.CorrectionOfResultId == initial.LabId);

            // The partial unique index must reject a second initial result at the database.
            laboratoryDb.LabResults.Add(new LabResult
            {
                OrderId = order.OrderId,
                EncounterId = visit.EncounterId,
                DoctorId = doctorId,
                TechnicianId = "tech-2",
                Test = "Complete Blood Count",
                Value = "Duplicate",
                Unit = "cells/uL",
                RefRange = "4000-11000",
                Status = "Final",
                RecordedAt = Now
            });

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => laboratoryDb.SaveChangesAsync());
            var postgres = Assert.IsType<PostgresException>(exception.InnerException);
            Assert.Equal(PostgresErrorCodes.UniqueViolation, postgres.SqlState);
            Assert.Equal("ux_lab_results_order_id_initial", postgres.ConstraintName);
        }
    }
}
