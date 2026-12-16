using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public sealed class DevelopmentDataSeeder(
    IStaffUserStore staffUserStore,
    IPatientStore patientStore,
    IPasswordHasher passwordHasher)
{
    public static readonly Guid FacilityId = Guid.Parse("6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a11");

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if ((await staffUserStore.ListAsync(cancellationToken)).Count == 0)
        {
            var passwordHash = passwordHasher.Hash("Passw0rd!");
            var staff = new (string FullName, string Phone, string Role)[]
            {
                ("Dr. Selam Tesfaye", "0911000001", Shared.Authorization.AuthorizationRoles.Doctor),
                ("Nurse Hana Girma", "0911000002", Shared.Authorization.AuthorizationRoles.Nurse),
                ("Lab Tech Yonas Alemu", "0911000003", Shared.Authorization.AuthorizationRoles.LabTechnician),
                ("Pharmacist Meron Bekele", "0911000004", Shared.Authorization.AuthorizationRoles.Pharmacist),
                ("Admin Dawit Haile", "0911000005", Shared.Authorization.AuthorizationRoles.FacilityAdmin),
                ("Super Admin", "0911000006", Shared.Authorization.AuthorizationRoles.Admin)
            };

            foreach (var person in staff)
            {
                await staffUserStore.AddAsync(new StaffUser
                {
                    FullName = person.FullName,
                    PhoneNumber = person.Phone,
                    PasswordHash = passwordHash,
                    Role = person.Role,
                    FacilityId = FacilityId
                }, cancellationToken);
            }
        }

        if (await patientStore.FindByFaydaIdAsync("3078213602903794", cancellationToken) is null)
        {
            await patientStore.AddAsync(new Patient
            {
                FaydaId = "3078213602903794",
                FullName = "Almaz Bekele",
                DateOfBirth = new DateOnly(1992, 3, 11),
                Sex = "Female",
                Phone = "0911223344",
                Region = "Addis Ababa"
            }, cancellationToken);
        }

        if (await patientStore.FindByFaydaIdAsync("6250724964867341", cancellationToken) is null)
        {
            await patientStore.AddAsync(new Patient
            {
                FaydaId = "6250724964867341",
                FullName = "Dawit Tesfaye",
                DateOfBirth = new DateOnly(1988, 7, 2),
                Sex = "Male",
                Phone = "0911556677",
                Region = "Oromia"
            }, cancellationToken);
        }
    }
}
