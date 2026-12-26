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
            entity.ToTable("drugs", table =>
            {
                table.HasCheckConstraint("ck_drugs_status_valid", "status IN ('Active', 'Expired', 'Recalled')");
                table.HasCheckConstraint("ck_drugs_price_range", "price_etb >= 0 AND price_etb <= 1000000");
                table.HasCheckConstraint("ck_drugs_stock_range", "stock_quantity >= 0 AND stock_quantity <= 1000000");
                table.HasCheckConstraint("ck_drugs_low_stock_threshold_range", "low_stock_threshold >= 0 AND low_stock_threshold <= 100000");
                table.HasCheckConstraint("ck_drugs_refill_limit_range", "refill_limit >= 0 AND refill_limit <= 12");
                table.HasCheckConstraint("ck_drugs_max_quantity_per_line_range", "max_quantity_per_line >= 1 AND max_quantity_per_line <= 10000");
                table.HasCheckConstraint("ck_drugs_version_positive", "version >= 1");
            });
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
            entity.ToTable("drug_versions", table =>
            {
                table.HasCheckConstraint("ck_drug_versions_status_valid", "status IN ('Active', 'Expired', 'Recalled')");
                table.HasCheckConstraint("ck_drug_versions_version_number_positive", "version_number >= 1");
                table.HasCheckConstraint("ck_drug_versions_price_range", "price_etb >= 0 AND price_etb <= 1000000");
                table.HasCheckConstraint("ck_drug_versions_refill_limit_range", "refill_limit >= 0 AND refill_limit <= 12");
                table.HasCheckConstraint("ck_drug_versions_max_quantity_per_line_range", "max_quantity_per_line >= 1 AND max_quantity_per_line <= 10000");
                table.HasCheckConstraint("ck_drug_versions_identity_not_blank", "btrim(name) <> '' AND btrim(strength) <> '' AND btrim(form) <> ''");
                table.HasCheckConstraint("ck_drug_versions_change_reason_not_blank", "btrim(change_reason) <> ''");
            });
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
