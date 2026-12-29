using FydaHealth.Api.Data;
using FydaHealth.Api.Modules.Facilities.DTOs;
using FydaHealth.Api.Modules.Facilities.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using Microsoft.EntityFrameworkCore;

namespace FydaHealth.Api.Modules.Facilities.Services;

public class FacilityService(
    AppDbContext db,
    IStaffRefreshTokenService? refreshTokenService = null) : IFacilityService
{
    public async Task<(FacilityDto? Facility, string? Error)> RegisterFacilityAsync(CreateFacilityRequest request, CancellationToken cancellationToken = default)
    {
        // Check if license number already exists
        var exists = await db.Facilities.AnyAsync(f => f.LicenseNumber == request.LicenseNumber, cancellationToken);
        if (exists)
        {
            return (null, "DUPLICATE_LICENSE");
        }

        var facility = new Facility
        {
            Name = request.Name.Trim(),
            Type = request.Type.Trim(),
            LicenseNumber = request.LicenseNumber.Trim(),
            Region = request.Region.Trim(),
            Address = request.Address.Trim(),
            ContactPhone = request.ContactPhone.Trim(),
            ContactEmail = request.ContactEmail.Trim(),
            Status = "Pending" // FR-203: Always starts as pending
        };

        db.Facilities.Add(facility);
        await db.SaveChangesAsync(cancellationToken);

        return (MapToDto(facility), null);
    }

    private static FacilityDto MapToDto(Facility f) => new()
    {
        FacilityId = f.FacilityId,
        Name = f.Name,
        Type = f.Type,
        LicenseNumber = f.LicenseNumber,
        Status = f.Status,
        CreatedAt = f.CreatedAt
    };
    public async Task<(FacilityDto? Facility, string? Error)> ApproveFacilityAsync(Guid facilityId, CancellationToken cancellationToken = default)
    {
        var facility = await db.Facilities.FindAsync([facilityId], cancellationToken);
        if (facility == null) return (null, "NOT_FOUND");
        if (facility.Status == "Verified") return (null, "ALREADY_VERIFIED");

        facility.Status = "Verified";
        facility.VerifiedAt = DateTimeOffset.UtcNow;
        facility.RejectionReason = null; // Clear any past rejection

        await db.SaveChangesAsync(cancellationToken);
        return (MapToDto(facility), null);
    }

    public async Task<(FacilityDto? Facility, string? Error)> RejectFacilityAsync(Guid facilityId, string reason, CancellationToken cancellationToken = default)
    {
        var facility = await db.Facilities.FindAsync([facilityId], cancellationToken);
        if (facility == null) return (null, "NOT_FOUND");
        if (facility.Status == "Verified") return (null, "ALREADY_VERIFIED");

        facility.Status = "Rejected";
        facility.RejectionReason = reason;

        await db.SaveChangesAsync(cancellationToken);
        return (MapToDto(facility), null);
    }

    public async Task<(FacilityDto? Facility, string? Error)> ChangeFacilityStatusAsync(Guid facilityId, string newStatus, CancellationToken cancellationToken = default)
    {
        var facility = await db.Facilities.FindAsync([facilityId], cancellationToken);
        if (facility == null) return (null, "NOT_FOUND");

        // Only allow changing to Suspended or reinstating to Verified
        if (newStatus != "Suspended" && newStatus != "Verified") return (null, "INVALID_STATUS");

        facility.Status = newStatus;
        await db.SaveChangesAsync(cancellationToken);
        if (newStatus == "Suspended" && refreshTokenService is not null)
        {
            await refreshTokenService.RevokeAllForFacilityAsync(facilityId, cancellationToken);
        }
        return (MapToDto(facility), null);
    }
    public async Task<IReadOnlyList<FacilityDto>> GetAllFacilitiesAsync(CancellationToken cancellationToken = default)
    {
        return await db.Facilities
            .AsNoTracking()
            .OrderBy(f => f.Name)
            .Select(f => new FacilityDto
            {
                FacilityId = f.FacilityId,
                Name = f.Name,
                Type = f.Type,
                LicenseNumber = f.LicenseNumber,
                Status = f.Status,
                CreatedAt = f.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<(FacilityDto? Facility, string? Error)> SuspendFacilityAsync(Guid facilityId, CancellationToken cancellationToken = default)
    {
        var facility = await db.Facilities.FindAsync([facilityId], cancellationToken);
        if (facility == null) return (null, "NOT_FOUND");
        if (facility.Status != "Verified") return (null, "NOT_VERIFIED");

        facility.Status = "Suspended";
        await db.SaveChangesAsync(cancellationToken);
        if (refreshTokenService is not null)
        {
            await refreshTokenService.RevokeAllForFacilityAsync(facilityId, cancellationToken);
        }
        return (MapToDto(facility), null);
    }

    public async Task<(FacilityDto? Facility, string? Error)> ReinstateFacilityAsync(Guid facilityId, CancellationToken cancellationToken = default)
    {
        var facility = await db.Facilities.FindAsync([facilityId], cancellationToken);
        if (facility == null) return (null, "NOT_FOUND");
        if (facility.Status != "Suspended") return (null, "NOT_SUSPENDED");

        facility.Status = "Verified";
        await db.SaveChangesAsync(cancellationToken);
        return (MapToDto(facility), null);
    }
}