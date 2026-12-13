using FydaHealth.Api.Data;
using FydaHealth.Api.Modules.Staff.DTOs;
using FydaHealth.Api.Modules.Staff.Models;
using Microsoft.EntityFrameworkCore;

namespace FydaHealth.Api.Modules.Staff.Services;

public class StaffService(AppDbContext db) : IStaffService
{
    public async Task<(StaffDto? Staff, string? Error)> AddStaffAsync(Guid facilityId, CreateStaffRequest request, CancellationToken cancellationToken = default)
    {
        // 1. Verify Facility exists and is Verified (FR-203 check)
        var facility = await db.Facilities.FindAsync([facilityId], cancellationToken);
        if (facility == null) return (null, "FACILITY_NOT_FOUND");
        if (facility.Status != "Verified") return (null, "FACILITY_NOT_VERIFIED");

        // 2. Check unique license
        var licenseExists = await db.StaffMembers.AnyAsync(s => s.LicenseNumber == request.LicenseNumber, cancellationToken);
        if (licenseExists) return (null, "DUPLICATE_LICENSE");

        // 3. Create Staff (starts Inactive)
        var staff = new Models.Staff
        {
            FacilityId = facilityId,
            FullName = request.FullName.Trim(),
            LicenseNumber = request.LicenseNumber.Trim(),
            Role = request.Role.Trim(),
            Specialty = request.Specialty?.Trim(),
            ContactPhone = request.ContactPhone.Trim(),
            ContactEmail = request.ContactEmail.Trim(),
            Status = "Inactive"
        };

        db.StaffMembers.Add(staff);
        await db.SaveChangesAsync(cancellationToken);

        return (MapToDto(staff), null);
    }

    public async Task<IReadOnlyList<StaffDto>> GetStaffByFacilityAsync(Guid facilityId, string? status, CancellationToken cancellationToken = default)
    {
        var query = db.StaffMembers.AsNoTracking().Where(s => s.FacilityId == facilityId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(s => s.Status == status);
        }

        return await query
            .OrderBy(s => s.FullName)
            .Select(s => new StaffDto
            {
                StaffId = s.StaffId,
                FacilityId = s.FacilityId,
                FullName = s.FullName,
                Role = s.Role,
                LicenseNumber = s.LicenseNumber,
                Status = s.Status
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<(StaffDto? Staff, string? Error)> VerifyStaffAsync(Guid staffId, VerifyStaffRequest request, CancellationToken cancellationToken = default)
    {
        var staff = await db.StaffMembers.FindAsync([staffId], cancellationToken);
        if (staff == null) return (null, "NOT_FOUND");
        if (staff.Status == "Active") return (null, "ALREADY_ACTIVE");

        if (request.IsApproved)
        {
            staff.Status = "Active";
            staff.VerifiedAt = DateTimeOffset.UtcNow;
            staff.RejectionReason = null;
        }
        else
        {
            staff.Status = "Rejected";
            staff.RejectionReason = request.RejectionReason;
        }

        await db.SaveChangesAsync(cancellationToken);
        return (MapToDto(staff), null);
    }

    private static StaffDto MapToDto(Models.Staff s) => new()
    {
        StaffId = s.StaffId,
        FacilityId = s.FacilityId,
        FullName = s.FullName,
        Role = s.Role,
        LicenseNumber = s.LicenseNumber,
        Status = s.Status
    };

        public async Task<StaffDto?> GetStaffByIdAsync(Guid staffId, CancellationToken cancellationToken = default)
    {
        var staff = await db.StaffMembers.AsNoTracking().FirstOrDefaultAsync(s => s.StaffId == staffId, cancellationToken);
        return staff == null ? null : MapToDto(staff);
    }

    public async Task<(StaffDto? Staff, string? Error)> UpdateStaffAsync(Guid staffId, UpdateStaffRequest request, CancellationToken cancellationToken = default)
    {
        var staff = await db.StaffMembers.FindAsync([staffId], cancellationToken);
        if (staff == null) return (null, "NOT_FOUND");

        staff.FullName = request.FullName.Trim();
        staff.Specialty = request.Specialty?.Trim();
        staff.ContactPhone = request.ContactPhone.Trim();
        staff.ContactEmail = request.ContactEmail.Trim();

        await db.SaveChangesAsync(cancellationToken);
        return (MapToDto(staff), null);
    }

    public async Task<(StaffDto? Staff, string? Error)> UpdateStaffRolesAsync(Guid staffId, UpdateStaffRolesRequest request, CancellationToken cancellationToken = default)
    {
        var staff = await db.StaffMembers.FindAsync([staffId], cancellationToken);
        if (staff == null) return (null, "NOT_FOUND");
        
        // Basic validation for roles
        var validRoles = new[] { "Doctor", "Nurse", "Pharmacist", "LabTechnician" };
        if (!validRoles.Contains(request.Role)) return (null, "INVALID_ROLE");

        staff.Role = request.Role;
        await db.SaveChangesAsync(cancellationToken);
        return (MapToDto(staff), null);
    }

    public async Task<(StaffDto? Staff, string? Error)> DeactivateStaffAsync(Guid staffId, CancellationToken cancellationToken = default)
    {
        var staff = await db.StaffMembers.FindAsync([staffId], cancellationToken);
        if (staff == null) return (null, "NOT_FOUND");
        if (staff.Status == "Suspended") return (null, "ALREADY_DEACTIVATED");

        // FR-306: We don't delete them, we just mark them Suspended
        staff.Status = "Suspended";
        
        await db.SaveChangesAsync(cancellationToken);
        return (MapToDto(staff), null);
    }
}