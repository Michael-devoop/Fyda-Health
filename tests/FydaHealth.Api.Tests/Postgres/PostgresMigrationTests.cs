using FydaHealth.Api.Data;
using FydaHealth.Api.Modules.Audit.Services;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FydaHealth.Api.Modules.Laboratory.Services;
using FydaHealth.Api.Modules.PatientPortal.Services;
using FaydHealth.Api.Modules.IdentityConsent.Models;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydaHealth.Pharmacy.Services;
using FaydaHealth.Prescriptions.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;

namespace FydaHealth.Api.Tests;

[Collection(PostgresTestDatabase.CollectionName)]
public sealed class PostgresMigrationTests(PostgresTestDatabase database)
{
    [PostgresFact]
    public async Task AllModuleMigrations_ApplyCleanlyToFreshDatabase_WithoutPendingModelChanges()
    {
        await database.ResetAsync();

        var appliedCounts = new[]
        {
            await AssertSyncedAsync(new AppDbContext(database.OptionsFor<AppDbContext>(AppDbContext.Schema))),
            await AssertSyncedAsync(new PharmacyDbContext(database.OptionsFor<PharmacyDbContext>(PharmacyDbContext.Schema))),
            await AssertSyncedAsync(new PrescriptionDbContext(database.OptionsFor<PrescriptionDbContext>(PrescriptionDbContext.Schema))),
            await AssertSyncedAsync(new IdentityDbContext(database.OptionsFor<IdentityDbContext>(IdentityDbContext.Schema))),
            await AssertSyncedAsync(new AuditDbContext(database.OptionsFor<AuditDbContext>(AuditDbContext.Schema))),
            await AssertSyncedAsync(new ClinicalDbContext(database.OptionsFor<ClinicalDbContext>(ClinicalDbContext.Schema))),
            await AssertSyncedAsync(new LaboratoryDbContext(database.OptionsFor<LaboratoryDbContext>(LaboratoryDbContext.Schema))),
            await AssertSyncedAsync(new PortalDbContext(database.OptionsFor<PortalDbContext>(PortalDbContext.Schema)))
        };
        Assert.All(appliedCounts, count => Assert.True(count > 0));

        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();

        var tables = await QueryStringsAsync(
            connection,
            """
            SELECT table_schema || '.' || table_name
            FROM information_schema.tables
            WHERE table_type = 'BASE TABLE'
              AND table_schema = ANY(@schemas)
            """,
            ("schemas", PostgresTestDatabase.ModuleSchemas));

        var expectedTables = new[]
        {
            "audit.audit_alerts",
            "audit.audit_events",
            "audit.audit_exports",
            "clinical.addenda",
            "clinical.clinical_audit_logs",
            "clinical.clinical_entries",
            "clinical.clinical_notifications",
            "clinical.encounters",
            "clinical.facility_histories",
            "clinical.visit_attachments",
            "clinical.visit_vitals",
            "core.facilities",
            "core.staff_members",
            "core.system_policies",
            "identity.consent_grants",
            "identity.consent_requests",
            "identity.otp_challenges",
            "identity.otp_send_windows",
            "identity.patient_identities",
            "identity.patients",
            "identity.staff_facility_memberships",
            "identity.staff_refresh_tokens",
            "identity.staff_users",
            "laboratory.lab_orders",
            "laboratory.lab_results",
            "pharmacy.drug_versions",
            "pharmacy.drugs",
            "portal.notifications",
            "portal.patient_devices",
            "portal.patient_preferences",
            "prescriptions.audit_outbox",
            "prescriptions.dispensation_items",
            "prescriptions.dispensations",
            "prescriptions.medication_schedules",
            "prescriptions.prescription_items",
            "prescriptions.prescriptions"
        };
        Assert.All(expectedTables, table => Assert.Contains(table, tables));

        foreach (var schema in PostgresTestDatabase.ModuleSchemas)
        {
            Assert.Contains($"{schema}.__ef_migrations_history", tables);
        }
        Assert.DoesNotContain("public.__ef_migrations_history", tables);

        var legacyStaffColumns = await QueryStringsAsync(
            connection,
            """
            SELECT column_name
            FROM information_schema.columns
            WHERE table_schema = 'identity'
              AND table_name = 'staff_users'
              AND column_name IN ('facility_id', 'roles')
            """);
        Assert.Empty(legacyStaffColumns);

        var membershipColumns = await QueryStringsAsync(
            connection,
            """
            SELECT column_name
            FROM information_schema.columns
            WHERE table_schema = 'identity'
              AND table_name = 'staff_facility_memberships'
            """);
        Assert.Contains("facility_id", membershipColumns);
        Assert.Contains("roles", membershipColumns);
        Assert.Contains("status", membershipColumns);

        var tokenColumns = await QueryStringsAsync(
            connection,
            """
            SELECT column_name
            FROM information_schema.columns
            WHERE table_schema = 'identity'
              AND table_name = 'staff_refresh_tokens'
            """);
        Assert.Contains("membership_id_snapshot", tokenColumns);
        Assert.Contains("roles_snapshot", tokenColumns);

        var membershipConstraints = await QueryStringsAsync(
            connection,
            """
            SELECT conname
            FROM pg_constraint
            WHERE connamespace = 'identity'::regnamespace
            """);
        Assert.Contains("ck_staff_facility_memberships_roles_valid", membershipConstraints);
        Assert.Contains("ck_staff_facility_memberships_status_valid", membershipConstraints);
        Assert.Contains("ck_staff_facility_memberships_facility_not_empty", membershipConstraints);
        Assert.Contains("ck_staff_refresh_tokens_roles_snapshot_valid", membershipConstraints);
    }

    [PostgresFact]
    public async Task StaffMembershipMigration_BackfillsLegacyStaffAndRefreshTokenSnapshots()
    {
        await database.ResetAsync();
        var options = database.OptionsFor<IdentityDbContext>(IdentityDbContext.Schema);

        await using (var connection = new NpgsqlConnection(database.ConnectionString))
        {
            await connection.OpenAsync();
            await using var drop = new NpgsqlCommand("DROP SCHEMA IF EXISTS identity CASCADE;", connection);
            await drop.ExecuteNonQueryAsync();
        }

        await using (var db = new IdentityDbContext(options))
        {
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("20261228113025_AddStaffMultiRoleAndRoleSnapshots");
        }

        var staffId = Guid.NewGuid();
        var facilityId = Guid.NewGuid();
        var orphanFacilityId = Guid.NewGuid();
        var tokenId = Guid.NewGuid();
        var orphanTokenId = Guid.NewGuid();
        var familyId = Guid.NewGuid();
        var createdAt = DateTimeOffset.UtcNow.AddMinutes(-5);
        var expiresAt = createdAt.AddDays(7);

        await using (var connection = new NpgsqlConnection(database.ConnectionString))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO identity.staff_users
                    (id, full_name, phone_number, normalized_phone, password_hash, roles, facility_id, is_active)
                VALUES
                    (@staffId, 'Legacy Doctor', '0911223344', '0911223344', 'legacy-password-hash',
                     ARRAY['Doctor', 'Nurse']::text[], @facilityId, true);

                INSERT INTO identity.staff_refresh_tokens
                    (id, staff_user_id, family_id, token_hash, roles_snapshot, facility_id_snapshot,
                     facility_name_snapshot, facility_type_snapshot, created_at, expires_at)
                VALUES
                    (@tokenId, @staffId, @familyId, 'legacy-token-hash-1', ARRAY['Doctor']::text[],
                     @facilityId, 'Legacy Hospital', 'Hospital', @createdAt, @expiresAt),
                    (@orphanTokenId, @staffId, @familyId, 'legacy-token-hash-2', ARRAY['Doctor']::text[],
                     @orphanFacilityId, 'Removed Facility', 'Clinic', @createdAt, @expiresAt);
                """,
                connection);
            command.Parameters.AddWithValue("staffId", staffId);
            command.Parameters.AddWithValue("facilityId", facilityId);
            command.Parameters.AddWithValue("orphanFacilityId", orphanFacilityId);
            command.Parameters.AddWithValue("tokenId", tokenId);
            command.Parameters.AddWithValue("orphanTokenId", orphanTokenId);
            command.Parameters.AddWithValue("familyId", familyId);
            command.Parameters.AddWithValue("createdAt", createdAt);
            command.Parameters.AddWithValue("expiresAt", expiresAt);
            await command.ExecuteNonQueryAsync();
        }

        await using (var db = new IdentityDbContext(options))
        {
            await db.Database.MigrateAsync();

            var staff = await db.StaffUsers
                .Include(user => user.Memberships)
                .SingleAsync(user => user.Id == staffId);
            Assert.Equal("Legacy Doctor", staff.FullName);
            Assert.True(staff.IsActive);

            var membership = Assert.Single(staff.Memberships);
            Assert.Equal(facilityId, membership.FacilityId);
            Assert.Equal(["Doctor", "Nurse"], membership.Roles);
            Assert.Equal(StaffMembershipStatuses.Active, membership.Status);
            Assert.NotNull(membership.VerifiedAt);
            Assert.Null(membership.VerifiedBy);

            var matchedToken = await db.StaffRefreshTokens.SingleAsync(token => token.Id == tokenId);
            Assert.Equal(membership.Id, matchedToken.MembershipIdSnapshot);
            Assert.Equal(["Doctor"], matchedToken.RolesSnapshot);

            // Tokens whose facility no longer has a staff membership still get a non-empty
            // synthetic membership snapshot so downstream revocation/refresh remains scoped.
            var orphanToken = await db.StaffRefreshTokens.SingleAsync(token => token.Id == orphanTokenId);
            Assert.NotEqual(Guid.Empty, orphanToken.MembershipIdSnapshot);
            Assert.NotEqual(membership.Id, orphanToken.MembershipIdSnapshot);

            var expected = db.Database.GetMigrations().ToList();
            var applied = (await db.Database.GetAppliedMigrationsAsync()).ToList();
            Assert.Equal(expected, applied);
        }

        await using (var connection = new NpgsqlConnection(database.ConnectionString))
        {
            await connection.OpenAsync();
            var legacyColumns = await QueryStringsAsync(
                connection,
                """
                SELECT column_name
                FROM information_schema.columns
                WHERE table_schema = 'identity'
                  AND table_name = 'staff_users'
                  AND column_name IN ('facility_id', 'roles')
                """);
            Assert.Empty(legacyColumns);
        }
    }

    private static async Task<int> AssertSyncedAsync(DbContext db)
    {
        await using (db)
        {
            var expected = db.Database.GetMigrations().ToList();
            var applied = (await db.Database.GetAppliedMigrationsAsync()).ToList();
            Assert.NotEmpty(expected);
            Assert.Equal(expected, applied);
            Assert.False(db.Database.HasPendingModelChanges());
            return applied.Count;
        }
    }

    private static async Task<List<string>> QueryStringsAsync(
        NpgsqlConnection connection,
        string sql,
        params (string Name, object Value)[] parameters)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        var results = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(reader.GetString(0));
        }
        return results;
    }
}
