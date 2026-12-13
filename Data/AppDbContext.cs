using FydaHealth.Api.Modules.Facilities.Models;
using FydaHealth.Api.Modules.Staff.Models;
using Microsoft.EntityFrameworkCore;

namespace FydaHealth.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // DbSets (Database Tables)
    public DbSet<Facility> Facilities => Set<Facility>();
    public DbSet<Staff> StaffMembers => Set<Staff>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Facility configuration
        modelBuilder.Entity<Facility>(entity =>
        {
            entity.HasKey(f => f.FacilityId);
            entity.HasIndex(f => f.LicenseNumber).IsUnique(); // No duplicate licenses
        });

        // Staff configuration
        modelBuilder.Entity<Staff>(entity =>
        {
            entity.HasKey(s => s.StaffId);
            entity.HasIndex(s => s.LicenseNumber).IsUnique(); // No duplicate licenses
        });
    }
}