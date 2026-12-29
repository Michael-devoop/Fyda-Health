using FydaHealth.Api.Data;
using FydaHealth.Api.Modules.Audit.Services;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FydaHealth.Api.Modules.Laboratory.Services;
using FydaHealth.Api.Modules.PatientPortal.Services;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydaHealth.Pharmacy.Services;
using FaydaHealth.Prescriptions.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Xunit;

namespace FydaHealth.Api.Tests;

internal static class PostgresTestSettings
{
    private const string ConnectionStringName = "FydaHealthTest";
    private static readonly Lazy<string?> Value = new(LoadConnectionString);

    public static string? ConnectionString => Value.Value;

    public static bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);

    private static string? LoadConnectionString()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(typeof(PostgresTestSettings).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();

        return configuration.GetConnectionString(ConnectionStringName);
    }
}

/// <summary>
/// Marks an integration test that requires a real PostgreSQL database. The connection is
/// read from <c>ConnectionStrings__FydaHealthTest</c> or the test project's user secret
/// <c>ConnectionStrings:FydaHealthTest</c>. The fixture refuses databases whose name does
/// not end in <c>_test</c> because it drops and recreates every module schema.
/// </summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (!PostgresTestSettings.IsConfigured)
        {
            Skip = "Set ConnectionStrings__FydaHealthTest or user secret ConnectionStrings:FydaHealthTest to run PostgreSQL integration tests.";
        }
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresTestDatabase>
{
    public const string Name = PostgresTestDatabase.CollectionName;
}

public sealed class PostgresTestDatabase : IAsyncLifetime
{
    public const string CollectionName = "PostgreSQL integration";
    public static readonly string[] ModuleSchemas =
    [
        "core",
        "identity",
        "pharmacy",
        "prescriptions",
        "audit",
        "clinical",
        "laboratory",
        "portal"
    ];

    private readonly string? _connectionString = PostgresTestSettings.ConnectionString;

    public string ConnectionString => _connectionString
        ?? throw new InvalidOperationException("PostgreSQL test connection string is not configured.");

    public bool Enabled => _connectionString is not null;

    public async Task InitializeAsync()
    {
        if (_connectionString is null)
        {
            return;
        }

        ValidateTestDatabaseName(_connectionString);
        await DropModuleSchemasAsync();
        await MigrateAllModulesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>Clears data left by a previous test while preserving the migrated schema.</summary>
    public async Task ResetAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            DO $reset$
            DECLARE
                item record;
            BEGIN
                FOR item IN
                    SELECT table_schema, table_name
                    FROM information_schema.tables
                    WHERE table_type = 'BASE TABLE'
                      AND table_schema = ANY(ARRAY['core','identity','pharmacy','prescriptions','audit','clinical','laboratory','portal'])
                      AND table_name <> '__ef_migrations_history'
                LOOP
                    EXECUTE format('TRUNCATE TABLE %I.%I RESTART IDENTITY CASCADE', item.table_schema, item.table_name);
                END LOOP;
            END
            $reset$;
            """,
            connection);
        await command.ExecuteNonQueryAsync();
    }

    public DbContextOptions<TContext> OptionsFor<TContext>(string schema)
        where TContext : DbContext
    {
        var builder = new DbContextOptionsBuilder<TContext>();
        builder.UseModuleDb(ConnectionString, schema);
        return builder.Options;
    }

    private static void ValidateTestDatabaseName(string connectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (string.IsNullOrWhiteSpace(builder.Database)
            || !builder.Database.EndsWith("_test", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"PostgreSQL integration tests require a database name ending in '_test'; got '{builder.Database}'. "
                + "The fixture drops and recreates every module schema.");
        }
    }

    private async Task DropModuleSchemasAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        foreach (var schema in ModuleSchemas)
        {
            await using var command = new NpgsqlCommand($"DROP SCHEMA IF EXISTS \"{schema}\" CASCADE;", connection);
            await command.ExecuteNonQueryAsync();
        }
    }

    private async Task MigrateAllModulesAsync()
    {
        // Core first: identity's refresh-token facility snapshot migration reads core.facilities.
        await MigrateAsync(new AppDbContext(OptionsFor<AppDbContext>(AppDbContext.Schema)));
        await MigrateAsync(new PharmacyDbContext(OptionsFor<PharmacyDbContext>(PharmacyDbContext.Schema)));
        await MigrateAsync(new PrescriptionDbContext(OptionsFor<PrescriptionDbContext>(PrescriptionDbContext.Schema)));
        await MigrateAsync(new IdentityDbContext(OptionsFor<IdentityDbContext>(IdentityDbContext.Schema)));
        await MigrateAsync(new AuditDbContext(OptionsFor<AuditDbContext>(AuditDbContext.Schema)));
        await MigrateAsync(new ClinicalDbContext(OptionsFor<ClinicalDbContext>(ClinicalDbContext.Schema)));
        await MigrateAsync(new LaboratoryDbContext(OptionsFor<LaboratoryDbContext>(LaboratoryDbContext.Schema)));
        await MigrateAsync(new PortalDbContext(OptionsFor<PortalDbContext>(PortalDbContext.Schema)));
    }

    private static async Task MigrateAsync(DbContext db)
    {
        await using (db)
        {
            await db.Database.MigrateAsync();
        }
    }
}

internal sealed class TestTimeProvider(DateTimeOffset now) : TimeProvider
{
    private DateTimeOffset _now = now;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan duration) => _now = _now.Add(duration);
}
