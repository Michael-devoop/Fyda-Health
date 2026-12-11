using FydaHealth.Api.Modules.Facilities.Models;
using Microsoft.EntityFrameworkCore;

namespace FydaHealth.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // We will add DbSets here as we build modules
    public DbSet<Facility> Facilities => Set<Facility>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Facility configuration
        modelBuilder.Entity<Facility>(entity =>
        {
            entity.HasKey(f => f.FacilityId);
            entity.HasIndex(f => f.LicenseNumber).IsUnique(); // No duplicate licenses
        });
    }
}