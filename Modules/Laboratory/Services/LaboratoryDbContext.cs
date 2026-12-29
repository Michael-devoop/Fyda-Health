using FydaHealth.Api.Data;
using FydaHealth.Api.Modules.Laboratory.Models;
using Microsoft.EntityFrameworkCore;

namespace FydaHealth.Api.Modules.Laboratory.Services;

/// <summary>
/// Owns the `laboratory` schema in the shared fydahealth database: a doctor's test
/// orders and the immutable, hash-stamped results attached to those orders. Results
/// are corrected only by inserting a new linked result, never by editing the old one.
/// No foreign keys cross into other module schemas; visit identity is a plain Guid and
/// visit/consent checks happen in the clinical module service.
/// </summary>
public class LaboratoryDbContext(DbContextOptions<LaboratoryDbContext> options) : DbContext(options)
{
    public const string Schema = "laboratory";

    public DbSet<LabOrder> LabOrders => Set<LabOrder>();
    public DbSet<LabResult> LabResults => Set<LabResult>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema(Schema);
        model.UseSnakeCaseNames();

        model.Entity<LabOrder>(entity =>
        {
            entity.ToTable("lab_orders", table =>
            {
                table.HasCheckConstraint("ck_lab_orders_status_valid", "status IN ('Ordered', 'Completed', 'Cancelled')");
                table.HasCheckConstraint("ck_lab_orders_required_text_not_blank", "btrim(doctor_id) <> '' AND btrim(facility_id) <> '' AND btrim(test) <> '' AND btrim(priority) <> ''");
                table.HasCheckConstraint("ck_lab_orders_encounter_not_empty", "encounter_id <> '00000000-0000-0000-0000-000000000000'");
            });
            entity.HasKey(order => order.OrderId).HasName("pk_lab_orders");
            entity.Ignore(order => order.VisitId);
            entity.Property(order => order.Status).HasConversion<string>();

            entity.HasIndex(order => new { order.EncounterId, order.OrderedAt })
                .HasDatabaseName("ix_lab_orders_encounter_id_ordered_at");
            entity.HasIndex(order => new { order.Status, order.OrderedAt })
                .HasDatabaseName("ix_lab_orders_status_ordered_at");
            entity.HasIndex(order => new { order.FacilityId, order.OrderedAt })
                .HasDatabaseName("ix_lab_orders_facility_id_ordered_at");
        });

        model.Entity<LabResult>(entity =>
        {
            entity.ToTable("lab_results", table =>
            {
                table.HasCheckConstraint(
                    "ck_lab_results_correction_not_self",
                    "correction_of_result_id IS NULL OR correction_of_result_id <> lab_id");
                table.HasCheckConstraint(
                    "ck_lab_results_required_text_not_blank",
                    "btrim(technician_id) <> '' AND btrim(test) <> '' AND btrim(value) <> '' AND btrim(unit) <> '' AND btrim(ref_range) <> '' AND btrim(status) <> ''");
                table.HasCheckConstraint(
                    "ck_lab_results_encounter_not_empty",
                    "encounter_id <> '00000000-0000-0000-0000-000000000000'");
            });
            entity.HasKey(result => result.LabId).HasName("pk_lab_results");

            entity.HasOne<LabOrder>()
                .WithMany()
                .HasForeignKey(result => result.OrderId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_lab_results_lab_orders_order_id");

            entity.HasOne<LabResult>()
                .WithMany()
                .HasForeignKey(result => result.CorrectionOfResultId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_lab_results_lab_results_correction_of_result_id");

            entity.HasIndex(result => new { result.EncounterId, result.RecordedAt })
                .HasDatabaseName("ix_lab_results_encounter_id_recorded_at");
            entity.HasIndex(result => result.OrderId)
                .HasDatabaseName("ix_lab_results_order_id");

            // FR-412: at most one initial result per order; FR-413: a result can be
            // corrected at most once (the correction itself is the new latest result).
            entity.HasIndex(result => result.OrderId)
                .IsUnique()
                .HasFilter("correction_of_result_id IS NULL")
                .HasDatabaseName("ux_lab_results_order_id_initial");
            entity.HasIndex(result => result.CorrectionOfResultId)
                .IsUnique()
                .HasFilter("correction_of_result_id IS NOT NULL")
                .HasDatabaseName("ux_lab_results_correction_of_result_id");
        });
    }
}
