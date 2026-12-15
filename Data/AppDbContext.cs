using FydaHealth.Api.Modules.Facilities.Models;
using FydaHealth.Api.Modules.Staff.Models;
using Microsoft.EntityFrameworkCore;
using FydaHealth.Api.Modules.Administration.Models;

namespace FydaHealth.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // DbSets (Database Tables)
    public DbSet<Facility> Facilities => Set<Facility>();
    public DbSet<Staff> StaffMembers => Set<Staff>();
    public DbSet<SystemPolicy> SystemPolicies => Set<SystemPolicy>();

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

        modelBuilder.Entity<SystemPolicy>(entity =>
        {
            entity.HasKey(p => p.PolicyId);
            entity.HasIndex(p => p.PolicyName).IsUnique();
        });
    }
}