using FydaHealth.Api.Data;
using FydaHealth.Api.Modules.Notifications.Models;
using FydaHealth.Api.Modules.PatientPortal.Models;
using Microsoft.EntityFrameworkCore;

namespace FydaHealth.Api.Modules.PatientPortal.Services;

/// <summary>
/// Owns the `portal` schema in the shared fydahealth database: patient notifications
/// produced by other modules, patient portal preferences, and registered patient devices.
/// </summary>
public class PortalDbContext(DbContextOptions<PortalDbContext> options) : DbContext(options)
{
    public const string Schema = "portal";

    public DbSet<PortalNotification> Notifications => Set<PortalNotification>();
    public DbSet<PatientPreferences> PatientPreferences => Set<PatientPreferences>();
    public DbSet<PatientDevice> PatientDevices => Set<PatientDevice>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema(Schema);
        model.UseSnakeCaseNames();

        model.Entity<PortalNotification>(entity =>
        {
            entity.ToTable("notifications");
            entity.HasKey(notification => notification.NotificationId).HasName("pk_notifications");

            entity.HasIndex(notification => new { notification.RecipientId, notification.CreatedAtUtc })
                .HasDatabaseName("ix_notifications_recipient_id_created_at_utc");
        });

        model.Entity<PatientPreferences>(entity =>
        {
            entity.ToTable("patient_preferences");
            entity.HasKey(preferences => preferences.PatientId).HasName("pk_patient_preferences");
        });

        model.Entity<PatientDevice>(entity =>
        {
            entity.ToTable("patient_devices");
            entity.HasKey(device => device.DeviceId).HasName("pk_patient_devices");

            entity.HasIndex(device => new { device.PatientId, device.RegisteredAtUtc })
                .HasDatabaseName("ix_patient_devices_patient_id_registered_at_utc");
        });
    }
}
