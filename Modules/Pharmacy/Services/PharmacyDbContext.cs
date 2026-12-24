using FydaHealth.Api.Data;
using FaydaHealth.Pharmacy.Models;
using Microsoft.EntityFrameworkCore;

namespace FaydaHealth.Pharmacy.Services;

/// <summary>
/// THIS module's own DbContext — it owns exactly two tables and queries no other
/// module's data (cross-module access is API-only). Tables live in the `pharmacy`
/// schema of the shared fydahealth database; migrations are kept in this context's
/// own history table.
/// </summary>
public class PharmacyDbContext(DbContextOptions<PharmacyDbContext> options) : DbContext(options)
{
    public const string Schema = "pharmacy";

    public DbSet<Drug> Drugs => Set<Drug>();
    public DbSet<DrugVersion> DrugVersions => Set<DrugVersion>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema(Schema);
        model.UseSnakeCaseNames();

        model.Entity<Drug>(entity =>
        {
            entity.ToTable("drugs");
            entity.HasKey(d => d.Id).HasName("pk_drugs");

            entity.Property(d => d.PriceEtb).HasPrecision(10, 2);
            // Status enum stored as text so history stays readable (FR-608).
            entity.Property(d => d.Status).HasConversion<string>();

            entity.HasIndex(d => new { d.Name, d.Strength, d.Form })
                .IsUnique()
                .HasDatabaseName("ux_drugs_name_strength_form"); // No duplicate catalog entries
            entity.HasIndex(d => d.Status)
                .HasDatabaseName("ix_drugs_status"); // status=active|expired|recalled listings
        });

        model.Entity<DrugVersion>(entity =>
        {
            entity.ToTable("drug_versions");
            entity.HasKey(v => v.Id).HasName("pk_drug_versions");

            entity.Property(v => v.PriceEtb).HasPrecision(10, 2);

            // Immutable history rows stay tied to their drug; deleting a drug is never allowed.
            entity.HasOne<Drug>()
                .WithMany()
                .HasForeignKey(v => v.DrugId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_drug_versions_drug_id");

            entity.HasIndex(v => new { v.DrugId, v.VersionNumber })
                .IsUnique()
                .HasDatabaseName("ux_drug_versions_drug_id_version_number");
        });
    }
}
