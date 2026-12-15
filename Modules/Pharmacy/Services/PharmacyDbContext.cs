using FaydaHealth.Pharmacy.Models;
using FaydaHealth.Pharmacy.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FaydaHealth.Pharmacy.Services;

/// <summary>
/// THIS module's own DbContext — it owns exactly two tables and queries no other
/// module's data (cross-module access is API-only). In the standalone API the database
/// is a private SQLite file; when merged into the host app, register this context (or
/// add the two DbSets + pairings to the host context) with the host's provider.
/// </summary>
public class PharmacyDbContext(DbContextOptions<PharmacyDbContext> options) : DbContext(options)
{
    public DbSet<Drug> Drugs => Set<Drug>();
    public DbSet<DrugVersion> DrugVersions => Set<DrugVersion>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Drug>().HasIndex(d => new { d.Name, d.Strength, d.Form }).IsUnique();
        model.Entity<DrugVersion>().HasIndex(v => new { v.DrugId, v.VersionNumber }).IsUnique();

        // Status enum stored as a string so history stays readable (FR-608).
        model.Entity<Drug>().Property(d => d.Status).HasConversion<string>();
    }
}
