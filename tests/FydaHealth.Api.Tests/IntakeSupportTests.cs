using System.Security.Claims;
using FydaHealth.Api.Common;
using FydaHealth.Api.Data;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FydaHealth.Api.Modules.Intake.Controllers;
using FydaHealth.Api.Modules.Intake.DTOs;
using FaydHealth.Api.Shared.Authorization.Consent;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FydaHealth.Api.Tests;

public sealed class IntakeSupportTests
{
    private const string Ip = "127.0.0.1";
    private const string FacilityA = "11111111-1111-1111-1111-111111111111";
    private const string FacilityB = "22222222-2222-2222-2222-222222222222";

    [Fact]
    public async Task Seeder_SeedsStaffAndPatientsIdempotently()
    {
        var db = CreateIdentityDb();
        var appDb = CreateAppDb();
        var staffStore = new PostgresStaffUserStore(db);
        var identityPatients = new PostgresPatientStore(db);
        var seeder = new DevelopmentDataSeeder(staffStore, identityPatients, new PasswordHasher(), appDb);

        await seeder.SeedAsync();
        await seeder.SeedAsync();

        Assert.Equal(9, await db.StaffUsers.CountAsync());
        Assert.Equal(2, await db.Patients.CountAsync());
        Assert.Equal(2, await appDb.Facilities.CountAsync());
        Assert.Contains(await appDb.Facilities.ToListAsync(), facility =>
            facility.FacilityId == DevelopmentDataSeeder.FacilityId &&
            facility.Name == "Fyda Health Central" &&
            facility.Type == "Hospital");
        Assert.Contains(await appDb.Facilities.ToListAsync(), facility =>
            facility.FacilityId == DevelopmentDataSeeder.PharmacyFacilityId &&
            facility.Name == "Fyda Health Pharmacy" &&
            facility.Type == "Pharmacy");

        var almaz = await identityPatients.FindByFaydaIdAsync("3078213602903794");
        var dawit = await identityPatients.FindByFaydaIdAsync("6250724964867341");
        Assert.NotNull(almaz);
        Assert.NotNull(dawit);
        Assert.Equal("Almaz Bekele", almaz!.FullName);
        Assert.Equal("Dawit Tesfaye", dawit!.FullName);

        var staff = await staffStore.ListAsync();
        Assert.Equal(9, staff.Sum(user => user.Memberships.Count));
        Assert.Contains(staff, user => user.Memberships.Any(m => m.Roles.Contains("Doctor") && m.FacilityId == DevelopmentDataSeeder.FacilityId));
        Assert.Contains(staff, user => user.Memberships.Any(m => m.Roles.Contains("Nurse") && m.FacilityId == DevelopmentDataSeeder.FacilityId));
        Assert.Contains(staff, user => user.FullName == "Pharmacist Rahel Tadesse" && user.Memberships.Any(m => m.Roles.Contains("Pharmacist")));
        Assert.Contains(staff, user => user.Memberships.Any(m => m.Roles.Contains("Receptionist") && m.FacilityId == DevelopmentDataSeeder.FacilityId));
        Assert.Contains(staff, user => user.Memberships.Any(m => m.Roles.Contains("FacilityAdmin") && m.FacilityId == DevelopmentDataSeeder.PharmacyFacilityId));
    }

    [Fact]
    public async Task ReceptionistCanRegisterLookupAndStartIntakeButCannotDoClinicalActions()
    {
        var sut = await CreateSutAsync();
        var receptionist = new ActorContext(
            "reception-1",
            "Receptionist",
            FacilityA,
            ConsentState.Granted,
            null);

        Assert.Contains("Receptionist", FaydHealth.Api.Shared.Authorization.AuthorizationRoles.Staff);

        var lookup = await sut.Service.FindPatientByFaydaId(sut.Patient.FaydaId, receptionist, Ip);
        Assert.Equal(sut.Patient.Id, lookup.PatientId);
        Assert.Equal(sut.Patient.Id, (await sut.Service.GetPatient(sut.Patient.Id, receptionist, Ip)).PatientId);

        var registered = await sut.Service.RegisterPatient(
            new RegisterPatientRequest
            {
                FaydaId = "1234567890123456",
                FullName = "New Patient",
                DateOfBirth = new DateOnly(1995, 2, 3),
                Sex = "Female",
                Phone = "0911000100",
                Region = "Addis Ababa"
            },
            receptionist,
            Ip);
        Assert.Equal("New Patient", registered.FullName);

        var visit = await sut.Service.OpenVisit(
            new OpenVisitRequest
            {
                PatientId = sut.Patient.Id,
                FacilityId = FacilityA,
                Reason = "New complaint",
                ConsentGranted = true
            },
            receptionist,
            Ip);
        Assert.Equal(sut.Patient.Id, visit.PatientId);

        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            sut.Service.RecordVitals(visit.VisitId, new RecordVitalsRequest { WeightKg = 70m }, receptionist, Ip))).StatusCode);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            sut.Service.RouteVisit(visit.VisitId, new RouteVisitRequest { DoctorId = "doctor-1" }, receptionist, Ip))).StatusCode);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            sut.Service.GetFacilityHistory(sut.Patient.Id, FacilityA, receptionist, Ip))).StatusCode);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(() =>
            sut.Service.GetPatientHistory(sut.Patient.Id, null, null, null, null, null, 1, 50, receptionist, Ip))).StatusCode);
    }

    [Fact]
    public async Task LookupPatient_ByFaydaId_IsCaseInsensitiveAndRoleChecked()
    {
        var sut = await CreateSutAsync();
        var nurse = new ActorContext("nurse-1", "Nurse", FacilityA, ConsentState.Granted, true);

        var found = await sut.Service.FindPatientByFaydaId("  fayda-00000001  ", nurse, Ip);
        Assert.Equal(sut.Patient.Id, found.PatientId);
        Assert.Equal(sut.Patient.FaydaId, found.FaydaId);
        Assert.Contains(
            await sut.Factory.AllAsync<AuditLog>(),
            log => log.Action == "PatientRead" && log.Resource == sut.Patient.Id.ToString());

        var doctor = new ActorContext("doctor-1", "Doctor", FacilityA, ConsentState.Granted, null);
        Assert.Equal(sut.Patient.Id, (await sut.Service.FindPatientByFaydaId("FAYDA-00000001", doctor, Ip)).PatientId);

        var labTech = new ActorContext("tech-1", "LabTechnician", FacilityA, ConsentState.Granted, null);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(
            () => sut.Service.FindPatientByFaydaId("FAYDA-00000001", labTech, Ip))).StatusCode);

        Assert.Equal(404, (await Assert.ThrowsAsync<ClinicalRecordException>(
            () => sut.Service.FindPatientByFaydaId("FAYDA-99999999", nurse, Ip))).StatusCode);
        Assert.Equal(400, (await Assert.ThrowsAsync<ClinicalRecordException>(
            () => sut.Service.FindPatientByFaydaId("   ", nurse, Ip))).StatusCode);
    }

    [Fact]
    public async Task DoctorsDirectory_ReturnsActiveDoctorsInActorFacilityOnly()
    {
        var facilityA = Guid.NewGuid();
        var facilityB = Guid.NewGuid();
        var db = CreateIdentityDb();
        var staffStore = new PostgresStaffUserStore(db);
        var doctorA = await AddStaffAsync(staffStore, "Dr. Zed", "0911000011", "Doctor", facilityA);
        var doctorB = await AddStaffAsync(staffStore, "Dr. Abebe", "0911000012", "Doctor", facilityA);
        await AddStaffAsync(staffStore, "Dr. Other", "0911000013", "Doctor", facilityB);
        await AddStaffAsync(staffStore, "Dr. Inactive", "0911000014", "Doctor", facilityA, isActive: false);
        var nurse = await AddStaffAsync(staffStore, "Nurse Hana", "0911000015", "Nurse", facilityA);
        var pharmacist = await AddStaffAsync(staffStore, "Pharmacist Meron", "0911000016", "Pharmacist", facilityA);

        var service = CreateService(TestClinicalDbFactory.Create(), new PostgresPatientStore(db));

        var controller = CreateController(service, staffStore, nurse.Id, "Nurse", facilityA);
        var result = await controller.ListDoctors(CancellationToken.None);
        var payload = Assert.IsType<ApiResponse<IReadOnlyList<DoctorSummaryDto>>>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.True(payload.Success);
        Assert.Equal(new[] { doctorB.Id.ToString(), doctorA.Id.ToString() }, payload.Data!.Select(d => d.DoctorId).ToArray());
        Assert.Equal("Dr. Abebe", payload.Data![0].FullName);
        Assert.All(payload.Data!, doctor => Assert.Equal(facilityA.ToString(), doctor.FacilityId));

        var doctorController = CreateController(service, staffStore, doctorA.Id, "Doctor", facilityA);
        var doctorResult = await doctorController.ListDoctors(CancellationToken.None);
        var doctorPayload = Assert.IsType<ApiResponse<IReadOnlyList<DoctorSummaryDto>>>(
            Assert.IsType<OkObjectResult>(doctorResult.Result).Value);
        Assert.Equal(2, doctorPayload.Data!.Count);

        var pharmacistController = CreateController(service, staffStore, pharmacist.Id, "Pharmacist", facilityA);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(
            () => pharmacistController.ListDoctors(CancellationToken.None))).StatusCode);

        var noFacilityController = CreateController(service, staffStore, nurse.Id, "Nurse", null);
        Assert.Equal(400, (await Assert.ThrowsAsync<ClinicalRecordException>(
            () => noFacilityController.ListDoctors(CancellationToken.None))).StatusCode);
    }

    [Fact]
    public async Task IntakeFlow_SeededPatient_LookupHistoryVitalsRouteAndQueue()
    {
        var db = CreateIdentityDb();
        var staffStore = new PostgresStaffUserStore(db);
        var identityPatients = new PostgresPatientStore(db);
        await new DevelopmentDataSeeder(staffStore, identityPatients, new PasswordHasher(), CreateAppDb()).SeedAsync();

        var facilityId = DevelopmentDataSeeder.FacilityId.ToString();
        var staff = await staffStore.ListAsync();
        var doctor = Assert.Single(staff, user => user.Memberships.Any(m => m.Roles.Contains("Doctor")));
        var nurse = Assert.Single(staff, user => user.Memberships.Any(m => m.Roles.Contains("Nurse")));

        var service = CreateService(TestClinicalDbFactory.Create(), identityPatients);
        var lookupController = CreateController(service, staffStore, nurse.Id, "Nurse", DevelopmentDataSeeder.FacilityId);
        var lookupResult = await lookupController.LookupPatient(new LookupPatientRequest { FaydaId = "3078213602903794" });
        var payload = Assert.IsType<ApiResponse<PatientDto>>(Assert.IsType<OkObjectResult>(lookupResult.Result).Value);
        Assert.Equal("Almaz Bekele", payload.Data!.FullName);

        var nurseActor = new ActorContext(nurse.Id.ToString(), "Nurse", facilityId, ConsentState.Granted, true);
        var doctorActor = new ActorContext(doctor.Id.ToString(), "Doctor", facilityId, ConsentState.Granted, null);

        var beforeVisit = await service.GetFacilityHistory(payload.Data.PatientId, facilityId, nurseActor, Ip);
        Assert.False(beforeVisit.Exists);
        Assert.Empty(beforeVisit.Visits);

        var visit = await service.OpenVisit(new OpenVisitRequest
        {
            PatientId = payload.Data.PatientId,
            FaydaId = payload.Data.FaydaId,
            FacilityId = facilityId,
            Reason = "Headache and fever",
            OtpVerified = true,
            FaydaVerified = true,
            ConsentGranted = true
        }, nurseActor, Ip);
        Assert.True(visit.IsNewFacilityHistory);
        Assert.Equal(EncounterStatus.Open, visit.Status);
        Assert.True(visit.FaydaVerified);
        Assert.True(visit.OtpVerified);
        Assert.True(visit.ConsentVerified);

        var vitals = await service.RecordVitals(visit.VisitId, new RecordVitalsRequest
        {
            WeightKg = 68m,
            HeightCm = 165m,
            BpSystolic = 118,
            BpDiastolic = 76,
            TemperatureC = 37.1m,
            PulseBpm = 82,
            OxygenSaturationPct = 98m
        }, nurseActor, Ip);
        Assert.Equal("118/76", vitals.BloodPressure);

        var routed = await service.RouteVisit(visit.VisitId, new RouteVisitRequest { DoctorId = doctor.Id.ToString() }, nurseActor, Ip);
        Assert.Equal(EncounterStatus.InQueue, routed.Status);
        Assert.Equal(doctor.Id.ToString(), routed.DoctorId);

        var queue = await service.GetDoctorQueue(doctor.Id.ToString(), doctorActor, Ip);
        var queued = Assert.Single(queue);
        Assert.Equal(visit.VisitId, queued.VisitId);
        Assert.Equal("Headache and fever", queued.Reason);
        Assert.Equal("118/76", queued.LatestVitals?.BloodPressure);
        Assert.Equal(37.1m, queued.LatestVitals?.TemperatureC);

        var afterVisit = await service.GetFacilityHistory(payload.Data.PatientId, facilityId, nurseActor, Ip);
        Assert.True(afterVisit.Exists);
        Assert.Equal(visit.VisitId, Assert.Single(afterVisit.Visits).VisitId);

        var otherFacilityNurse = new ActorContext("nurse-2", "Nurse", FacilityB, ConsentState.Granted, true);
        Assert.Equal(403, (await Assert.ThrowsAsync<ClinicalRecordException>(
            () => service.GetFacilityHistory(payload.Data.PatientId, facilityId, otherFacilityNurse, Ip))).StatusCode);
    }

    private static IdentityDbContext CreateIdentityDb() =>
        new(new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase($"identity-tests-{Guid.NewGuid()}")
            .Options);

    private static AppDbContext CreateAppDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"app-tests-{Guid.NewGuid()}")
            .Options);

    private static ClinicalRecordsService CreateService(
        TestClinicalDbFactory factory,
        IPatientStore patients,
        InMemoryConsentGrantStore? grants = null) =>
        new(
            factory,
            TestLaboratoryDbFactory.Create(),
            patients,
            new ConsentGrantChecker(grants ?? new InMemoryConsentGrantStore(), TimeProvider.System),
            new TestMedicationReadService(),
            TimeProvider.System);

    private static async Task<StaffUser> AddStaffAsync(
        PostgresStaffUserStore store,
        string fullName,
        string phoneNumber,
        string role,
        Guid facilityId,
        bool isActive = true)
    {
        var membership = new StaffFacilityMembership
        {
            FacilityId = facilityId,
            Roles = [role],
            Status = StaffMembershipStatuses.Active
        };
        var user = new StaffUser
        {
            FullName = fullName,
            PhoneNumber = phoneNumber,
            PasswordHash = "hash",
            IsActive = isActive,
            Memberships = [membership]
        };
        membership.StaffUserId = user.Id;
        await store.AddAsync(user);
        return user;
    }

    private static IntakeController CreateController(
        IClinicalRecordsService service,
        IStaffUserStore staffStore,
        Guid actorId,
        string role,
        Guid? facilityId)
    {
        var claims = new List<Claim>
        {
            new("sub", actorId.ToString()),
            new("role", role)
        };
        if (facilityId is { } facility) claims.Add(new Claim("facility_id", facility.ToString()));

        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"))
        };
        return new IntakeController(service, staffStore)
        {
            ControllerContext = new ControllerContext { HttpContext = http }
        };
    }

    private static async Task<Sut> CreateSutAsync()
    {
        var db = CreateIdentityDb();
        var patients = new PostgresPatientStore(db);
        var patient = new Patient
        {
            FaydaId = "FAYDA-00000001",
            FullName = "Test Patient",
            DateOfBirth = new DateOnly(1990, 1, 1),
            Sex = "Other",
            Phone = "1234567890",
            Region = "Test"
        };
        await patients.AddAsync(patient);
        var factory = TestClinicalDbFactory.Create();
        return new Sut(factory, CreateService(factory, patients), patient);
    }

    private sealed record Sut(
        TestClinicalDbFactory Factory,
        ClinicalRecordsService Service,
        Patient Patient);
}
