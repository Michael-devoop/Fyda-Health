using FydaHealth.Api.Data;
using FydaHealth.Api.Modules.Facilities.Models;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using Microsoft.EntityFrameworkCore;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public sealed class DevelopmentDataSeeder(
    IStaffUserStore staffUserStore,
    IPatientStore patientStore,
    IPasswordHasher passwordHasher,
    AppDbContext appDb,
    IConfiguration? configuration = null)
{
    public static readonly Guid FacilityId = Guid.Parse("6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a11");
    public static readonly Guid PharmacyFacilityId = Guid.Parse("6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a22");

    /// <summary>The made-up numbers seeded below. They may belong to real people, so they are never texted.</summary>
    public static readonly IReadOnlySet<string> PlaceholderPhones = new HashSet<string>
    {
        "0911000001", "0911000002", "0911000003", "0911000004", "0911000005", "0911000006",
        "0911000007", "0911000008", "0911000009", "0911223344", "0911556677"
    };

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await EnsureFacilityAsync(
            FacilityId,
            "Fyda Health Central",
            "Hospital",
            "DEV-HOSP-001",
            "Addis Ababa",
            "Bole Road, Addis Ababa",
            "+251911000001",
            "central@fydahealth.local",
            cancellationToken);
        await EnsureFacilityAsync(
            PharmacyFacilityId,
            "Fyda Health Pharmacy",
            "Pharmacy",
            "DEV-PHARM-001",
            "Addis Ababa",
            "Bole Medhanialem, Addis Ababa",
            "+251911000002",
            "pharmacy@fydahealth.local",
            cancellationToken);

        var staff = new (string FullName, string Phone, string[] Roles, Guid FacilityId)[]
        {
            ("Dr. Selam Tesfaye", "0911000001", [Shared.Authorization.AuthorizationRoles.Doctor], FacilityId),
            ("Nurse Hana Girma", "0911000002", [Shared.Authorization.AuthorizationRoles.Nurse], FacilityId),
            ("Lab Tech Yonas Alemu", "0911000003", [Shared.Authorization.AuthorizationRoles.LabTechnician], FacilityId),
            ("Pharmacist Meron Bekele", "0911000004", [Shared.Authorization.AuthorizationRoles.Pharmacist], FacilityId),
            ("Pharmacist Rahel Tadesse", "0911000007", [Shared.Authorization.AuthorizationRoles.Pharmacist], FacilityId),
            ("Admin Dawit Haile", FacilityAdminPhone(), [Shared.Authorization.AuthorizationRoles.FacilityAdmin], FacilityId),
            ("Super Admin", SuperAdminPhone(), [Shared.Authorization.AuthorizationRoles.Admin], FacilityId),
            ("Receptionist Selamawit Kassa", "0911000008", [Shared.Authorization.AuthorizationRoles.Receptionist], FacilityId),
            ("Pharmacy Admin Liya Bekele", "0911000009", [Shared.Authorization.AuthorizationRoles.FacilityAdmin], PharmacyFacilityId)
        };

        // Seed missing accounts/memberships individually so a partially seeded database
        // converges without duplicating staff accounts on restart.
        var passwordHash = passwordHasher.Hash(configuration?["Demo:SeedPassword"] ?? "Passw0rd!");
        foreach (var person in staff)
        {
            var existing = await staffUserStore.FindByPhoneAsync(person.Phone, cancellationToken);
            if (existing is null)
            {
                var account = new StaffUser
                {
                    FullName = person.FullName,
                    PhoneNumber = person.Phone,
                    PasswordHash = passwordHash,
                    IsActive = true,
                    Memberships =
                    [
                        new StaffFacilityMembership
                        {
                            FacilityId = person.FacilityId,
                            Roles = person.Roles.ToList(),
                            Status = StaffMembershipStatuses.Active,
                            VerifiedAt = DateTimeOffset.UtcNow
                        }
                    ]
                };
                foreach (var membership in account.Memberships)
                {
                    membership.StaffUserId = account.Id;
                }
                await staffUserStore.AddAsync(account, cancellationToken);
                continue;
            }

            if (existing.FindMembership(person.FacilityId) is null)
            {
                existing.Memberships.Add(new StaffFacilityMembership
                {
                    StaffUserId = existing.Id,
                    FacilityId = person.FacilityId,
                    Roles = person.Roles.ToList(),
                    Status = StaffMembershipStatuses.Active,
                    VerifiedAt = DateTimeOffset.UtcNow
                });
                await staffUserStore.UpdateAsync(existing, cancellationToken);
            }
        }

        await MoveSuperAdminAsync(cancellationToken);

        await SeedPatientIfMissingAsync(new Patient
        {
            FaydaId = "3078213602903794",
            FullName = "Almaz Bekele",
            DateOfBirth = new DateOnly(1992, 3, 11),
            Sex = "Female",
            Phone = "0911223344",
            Region = "Addis Ababa"
        }, cancellationToken);

        await SeedPatientIfMissingAsync(new Patient
        {
            FaydaId = "6250724964867341",
            FullName = "Dawit Tesfaye",
            DateOfBirth = new DateOnly(1988, 7, 2),
            Sex = "Male",
            Phone = "0911556677",
            Region = "Oromia"
        }, cancellationToken);
    }

    private string FacilityAdminPhone() =>
        configuration?["Demo:FacilityAdminPhone"] is { Length: > 0 } phone ? phone : "0911000005";

    private const string PlaceholderSuperAdminPhone = "0911000006";

    private string SuperAdminPhone() =>
        configuration?["Demo:SuperAdminPhone"] is { Length: > 0 } phone ? phone : PlaceholderSuperAdminPhone;

    /// <summary>
    /// With a configured super admin number: gives that account the role even if it already
    /// existed, and deactivates the made-up super admin.
    /// </summary>
    private async Task MoveSuperAdminAsync(CancellationToken cancellationToken)
    {
        if (SuperAdminPhone() == PlaceholderSuperAdminPhone)
        {
            return;
        }

        var account = await staffUserStore.FindByPhoneAsync(SuperAdminPhone(), cancellationToken);
        var membership = account?.FindMembership(FacilityId);
        if (account is not null && membership is not null &&
            !membership.Roles.Contains(Shared.Authorization.AuthorizationRoles.Admin))
        {
            membership.Roles = [.. membership.Roles, Shared.Authorization.AuthorizationRoles.Admin];
            membership.Status = StaffMembershipStatuses.Active;
            await staffUserStore.UpdateAsync(account, cancellationToken);
        }

        var placeholder = await staffUserStore.FindByPhoneAsync(PlaceholderSuperAdminPhone, cancellationToken);
        if (placeholder is { IsActive: true })
        {
            placeholder.IsActive = false;
            await staffUserStore.UpdateAsync(placeholder, cancellationToken);
        }
    }

    private async Task EnsureFacilityAsync(
        Guid facilityId,
        string name,
        string type,
        string licenseNumber,
        string region,
        string address,
        string contactPhone,
        string contactEmail,
        CancellationToken cancellationToken)
    {
        var facility = await appDb.Facilities
            .FirstOrDefaultAsync(item => item.FacilityId == facilityId, cancellationToken);
        if (facility is null)
        {
            appDb.Facilities.Add(new Facility
            {
                FacilityId = facilityId,
                Name = name,
                Type = type,
                LicenseNumber = licenseNumber,
                Region = region,
                Address = address,
                ContactPhone = contactPhone,
                ContactEmail = contactEmail,
                Status = "Verified",
                CreatedAt = DateTimeOffset.UtcNow,
                VerifiedAt = DateTimeOffset.UtcNow
            });
        }
        else
        {
            facility.Name = name;
            facility.Type = type;
            facility.Status = "Verified";
            facility.VerifiedAt ??= DateTimeOffset.UtcNow;
        }

        await appDb.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedPatientIfMissingAsync(Patient patient, CancellationToken cancellationToken)
    {
        if (await patientStore.FindByFaydaIdAsync(patient.FaydaId, cancellationToken) is null)
        {
            await patientStore.AddAsync(patient, cancellationToken);
        }
    }
}
