using System.Security.Claims;
using FydaHealth.Api.Modules.Audit.Models;
using FydaHealth.Api.Modules.Audit.Services;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FaydHealth.Api.Modules.IdentityConsent.Controllers;
using FaydHealth.Api.Modules.IdentityConsent.DTOs;
using FydaHealth.Api.Modules.Notifications.Services;
using FydaHealth.Api.Modules.PatientPortal.Services;
using FaydHealth.Api.Configuration;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Auditing;
using FaydHealth.Api.Shared.Authorization;
using FaydHealth.Api.Shared.Authorization.Consent;
using FaydHealth.Api.Shared.Notifications;
using FaydaHealth.Prescriptions.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PharmacyServices = FaydaHealth.Pharmacy.Services;
using Xunit;

namespace FydaHealth.Api.Tests;

public sealed class IntegrationWiringTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid FacilityId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid OtherFacilityId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    [Fact]
    public async Task ConsentAdapter_UsesCanonicalActiveGrantForStaffFacilityAndScope()
    {
        var patientId = Guid.NewGuid();
        var staff = Staff(FacilityId);
        var otherFacilityStaff = Staff(OtherFacilityId);
        var store = new InMemoryConsentGrantStore();
        var staffStore = new InMemoryStaffUserStore();
        await staffStore.AddAsync(staff);
        await staffStore.AddAsync(otherFacilityStaff);

        var grant = Grant(patientId, FacilityId, ConsentScope.Prescriptions, Now.AddMinutes(15));
        await store.AddAsync(grant);

        var timeProvider = new FixedTimeProvider(Now);
        var checker = new ConsentGrantChecker(store, timeProvider);
        var adapter = new InProcessConsentApiClient(
            checker,
            staffStore,
            NullLogger<InProcessConsentApiClient>.Instance);

        await adapter.EnsureAccessAsync(patientId, staff.Id, "prescriptions.create");

        await Assert.ThrowsAsync<ForbiddenError>(() =>
            adapter.EnsureAccessAsync(patientId, otherFacilityStaff.Id, "prescriptions.create"));

        await Assert.ThrowsAsync<ForbiddenError>(() =>
            adapter.EnsureAccessAsync(patientId, Guid.NewGuid(), "prescriptions.create"));

        Assert.True(await store.RevokeAsync(grant.Id, patientId, Now));
        await Assert.ThrowsAsync<ForbiddenError>(() =>
            adapter.EnsureAccessAsync(patientId, staff.Id, "prescriptions.create"));

        await store.AddAsync(Grant(patientId, FacilityId, ConsentScope.Encounter, Now.AddMinutes(15)));
        await Assert.ThrowsAsync<ForbiddenError>(() =>
            adapter.EnsureAccessAsync(patientId, staff.Id, "prescriptions.create"));
    }

    [Fact]
    public async Task VisitAdapter_ReadsVisitSnapshotAndDocumentedAllergies()
    {
        var factory = TestClinicalDbFactory.Create();
        var patients = new InMemoryPatientStore();
        var staffStore = new InMemoryStaffUserStore();
        var patientId = Guid.NewGuid();
        var doctor = Staff(FacilityId);
        var otherPatientId = Guid.NewGuid();
        await staffStore.AddAsync(doctor);
        await patients.AddAsync(new Patient
        {
            Id = patientId,
            FaydaId = "3078213602903794",
            FullName = "Abebe Kebede",
            DateOfBirth = new DateOnly(1985, 5, 10),
            Sex = "M",
            Phone = "0911223344",
            Region = "Addis Ababa"
        });

        var visitId = Guid.NewGuid();
        var otherVisitId = Guid.NewGuid();
        await using (var db = factory.CreateDbContext())
        {
            db.Encounters.Add(new Encounter
            {
                EncounterId = visitId,
                PatientId = patientId,
                DoctorId = doctor.Id.ToString(),
                FacilityId = FacilityId.ToString(),
                Status = EncounterStatus.AwaitingDoctor
            });
            db.Encounters.Add(new Encounter
            {
                EncounterId = otherVisitId,
                PatientId = otherPatientId,
                DoctorId = doctor.Id.ToString(),
                FacilityId = FacilityId.ToString()
            });
            db.ClinicalEntries.Add(new ClinicalEntry
            {
                EncounterId = visitId,
                Type = "Note",
                Content = "Initial assessment",
                Allergies = ["Penicillin", " Sulfa "],
                AuthorId = doctor.Id.ToString(),
                FacilityId = FacilityId.ToString()
            });
            db.ClinicalEntries.Add(new ClinicalEntry
            {
                EncounterId = visitId,
                Type = "Note",
                Content = "Follow up",
                Allergies = ["penicillin"],
                AuthorId = doctor.Id.ToString(),
                FacilityId = FacilityId.ToString()
            });
            db.ClinicalEntries.Add(new ClinicalEntry
            {
                EncounterId = otherVisitId,
                Type = "Note",
                Content = "Other patient",
                Allergies = ["Latex"],
                AuthorId = doctor.Id.ToString(),
                FacilityId = FacilityId.ToString()
            });
            await db.SaveChangesAsync();
        }

        var adapter = new InProcessVisitApiClient(
            factory,
            patients,
            staffStore,
            NullLogger<InProcessVisitApiClient>.Instance);

        var snapshot = await adapter.GetVisitAsync(visitId);
        Assert.NotNull(snapshot);
        Assert.Equal(visitId, snapshot.Id);
        Assert.Equal(patientId, snapshot.PatientId);
        Assert.Equal(doctor.Id, snapshot.DoctorId);
        Assert.Equal(FacilityId, snapshot.FacilityId);
        Assert.Equal("AwaitingDoctor", snapshot.Status);
        Assert.Equal("Abebe Kebede", snapshot.PatientName);
        Assert.Equal(doctor.FullName, snapshot.DoctorName);
        Assert.Null(await adapter.GetVisitAsync(Guid.NewGuid()));

        var allergies = await adapter.GetAllergiesAsync(patientId);
        Assert.True(allergies.Available);
        Assert.Equal(2, allergies.Allergies.Count);
        Assert.Contains(allergies.Allergies, item => item.Name == "Penicillin");
        Assert.Contains(allergies.Allergies, item => item.Name == "Sulfa");
        Assert.DoesNotContain(allergies.Allergies, item => item.Name == "Latex");
    }

    [Fact]
    public async Task AuditAdapters_IngestPrescriptionAndPharmacyEventsThroughCanonicalAudit()
    {
        var auditFactory = TestAuditDbFactory.Create();
        var clinicalFactory = TestClinicalDbFactory.Create();
        var timeProvider = new FixedTimeProvider(Now);
        var auditService = new AuditService(auditFactory, clinicalFactory, timeProvider);

        var rxOptions = new DbContextOptionsBuilder<PrescriptionDbContext>()
            .UseInMemoryDatabase($"prescriptions-tests-{Guid.NewGuid()}")
            .Options;
        await using var rxDb = new PrescriptionDbContext(rxOptions);
        var rxAudit = new InProcessAuditApiClient(
            auditService,
            rxOptions,
            NullLogger<InProcessAuditApiClient>.Instance);

        var actorId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        await rxAudit.LogAsync(
            actorId,
            AuthorizationRoles.Doctor,
            "prescription.created",
            patientId,
            "Prescription created.",
            "127.0.0.1");

        var pharmacyAudit = new PharmacyServices.InProcessAuditApiClient(
            auditService,
            NullLogger<PharmacyServices.InProcessAuditApiClient>.Instance);
        await pharmacyAudit.LogAsync(
            actorId,
            AuthorizationRoles.Admin,
            "drug.created",
            "Drug catalog item created.",
            "127.0.0.2");

        var events = await auditFactory.AllAsync<AuditEventRecord>();
        Assert.Equal(2, events.Count);
        var rxEvent = Assert.Single(events, item => item.Source == "prescriptions");
        Assert.Equal("prescription.created", rxEvent.Action);
        Assert.Equal(actorId, rxEvent.ActorId);
        Assert.Equal(patientId, rxEvent.PatientId);
        Assert.Equal("127.0.0.1", rxEvent.IpAddress);

        var pharmacyEvent = Assert.Single(events, item => item.Source == "pharmacy");
        Assert.Equal("drug.created", pharmacyEvent.Action);
        Assert.Equal(actorId, pharmacyEvent.ActorId);
        Assert.Null(pharmacyEvent.PatientId);
        Assert.Equal("127.0.0.2", pharmacyEvent.IpAddress);
        Assert.Empty(await rxDb.AuditOutbox.ToListAsync());
    }

    [Fact]
    public async Task NotificationAdapter_PersistsThroughPortalNotificationService()
    {
        var portalFactory = TestPortalDbFactory.Create();
        var service = new NotificationService(portalFactory, new FixedTimeProvider(Now));
        var adapter = new InProcessNotificationApiClient(
            service,
            NullLogger<InProcessNotificationApiClient>.Instance);

        var recipientId = Guid.NewGuid();
        await adapter.PushAsync(recipientId, "InApp", "Prescription ready", "Pick up at pharmacy.");

        var notification = Assert.Single(await service.ListForUserAsync(recipientId));
        Assert.Equal("InApp", notification.Channel);
        Assert.Equal("Prescription ready", notification.Title);
        Assert.Equal("Pick up at pharmacy.", notification.Body);
        Assert.Equal("prescriptions", notification.SourceModule);
        Assert.Equal(Now, notification.CreatedAtUtc);
    }

    [Fact]
    public async Task ConsentCheckEndpoint_ReturnsCanonicalScopeAwareDecisionForCallingStaff()
    {
        var patientId = Guid.NewGuid();
        var staff = Staff(FacilityId);
        var store = new InMemoryConsentGrantStore();
        var staffStore = new InMemoryStaffUserStore();
        await staffStore.AddAsync(staff);
        await store.AddAsync(Grant(patientId, FacilityId, ConsentScope.Prescriptions, Now.AddMinutes(15)));

        var timeProvider = new FixedTimeProvider(Now);
        var controller = new ConsentsController(
            store,
            new InMemoryPatientStore(),
            staffStore,
            new ConsentGrantChecker(store, timeProvider),
            new InMemoryAuditLogger(NullLogger<InMemoryAuditLogger>.Instance),
            new LoggingNotificationSender(NullLogger<LoggingNotificationSender>.Instance),
            Options.Create(new ConsentOptions()),
            timeProvider)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim("sub", staff.Id.ToString()),
                        new Claim("role", AuthorizationRoles.Doctor),
                        new Claim("facility_id", FacilityId.ToString())
                    ], "Test"))
                }
            }
        };

        var allowed = Assert.IsType<OkObjectResult>(
            (await controller.Check(patientId, staff.Id, "prescriptions.create", CancellationToken.None)).Result);
        Assert.True(Assert.IsType<ConsentCheckResponseDTO>(allowed.Value).Permitted);

        var unrelatedScope = Assert.IsType<OkObjectResult>(
            (await controller.Check(patientId, staff.Id, "clinical.note", CancellationToken.None)).Result);
        Assert.False(Assert.IsType<ConsentCheckResponseDTO>(unrelatedScope.Value).Permitted);

        var forged = await controller.Check(patientId, Guid.NewGuid(), "prescriptions.create", CancellationToken.None);
        Assert.IsType<ForbidResult>(forged.Result);
    }

    private static StaffUser Staff(Guid facilityId)
    {
        var staff = new StaffUser
        {
            Id = Guid.NewGuid(),
            FullName = "Dr. Selam Tesfaye",
            PhoneNumber = "0911000001",
            NormalizedPhone = "0911000001",
            PasswordHash = "test-hash",
            IsActive = true
        };
        var membership = new StaffFacilityMembership
        {
            StaffUserId = staff.Id,
            FacilityId = facilityId,
            Roles = [AuthorizationRoles.Doctor],
            Status = StaffMembershipStatuses.Active
        };
        staff.Memberships.Add(membership);
        return staff;
    }

    private static ConsentGrant Grant(Guid patientId, Guid facilityId, ConsentScope scope, DateTimeOffset expiresAt) => new()
    {
        PatientId = patientId,
        FacilityId = facilityId,
        Scope = scope,
        Purpose = "Clinical care",
        FaydaSubject = "3078213602903794",
        IdentityVerifiedAt = Now.AddMinutes(-5),
        ExpiresAt = expiresAt,
        Status = ConsentStatus.Active,
        CreatedAt = Now.AddMinutes(-5)
    };

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
