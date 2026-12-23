using FydaHealth.Api.Modules.Facilities.Models;
using FydaHealth.Api.Modules.Staff.Models;
using Microsoft.EntityFrameworkCore;
using FydaHealth.Api.Modules.Administration.Models;

namespace FydaHealth.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public const string Schema = "core";

    // DbSets (Database Tables)
    public DbSet<Facility> Facilities => Set<Facility>();
    public DbSet<Staff> StaffMembers => Set<Staff>();
    public DbSet<SystemPolicy> SystemPolicies => Set<SystemPolicy>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.UseSnakeCaseNames();

        // Facility configuration
        modelBuilder.Entity<Facility>(entity =>
        {
            entity.HasKey(f => f.FacilityId).HasName("pk_facilities");
            entity.HasIndex(f => f.LicenseNumber)
                .IsUnique()
                .HasDatabaseName("ux_facilities_license_number"); // No duplicate licenses
        });

        // Staff configuration
        modelBuilder.Entity<Staff>(entity =>
        {
            entity.HasKey(s => s.StaffId).HasName("pk_staff_members");
            entity.HasIndex(s => s.LicenseNumber)
                .IsUnique()
                .HasDatabaseName("ux_staff_members_license_number"); // No duplicate licenses
            entity.HasIndex(s => new { s.FacilityId, s.Status })
                .HasDatabaseName("ix_staff_members_facility_id_status"); // Facility staff list filters (FR-305)
        });

        modelBuilder.Entity<SystemPolicy>(entity =>
        {
            entity.HasKey(p => p.PolicyId).HasName("pk_system_policies");
            entity.HasIndex(p => p.PolicyName)
                .IsUnique()
                .HasDatabaseName("ux_system_policies_policy_name");
        });
    }
}
