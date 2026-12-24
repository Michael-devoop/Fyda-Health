using Microsoft.EntityFrameworkCore;

namespace FydaHealth.Api.Data;

/// <summary>
/// One PostgreSQL database (fydahealth), one schema per module. Each module's DbContext
/// keeps its own migrations history table inside its schema so migrations stay independent.
/// </summary>
public static class FydaDatabaseExtensions
{
    public const string MigrationsHistoryTable = "__ef_migrations_history";

    public static DbContextOptionsBuilder UseModuleDb(
        this DbContextOptionsBuilder options, string connectionString, string schema)
    {
        return options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable(MigrationsHistoryTable, schema));
    }

    public static DbContextOptionsBuilder UseAppDb(this DbContextOptionsBuilder options, string connectionString)
        => options.UseModuleDb(connectionString, AppDbContext.Schema);
}
