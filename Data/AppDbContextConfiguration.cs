using Microsoft.EntityFrameworkCore;

namespace FydaHealth.Api.Data;

/// <summary>
/// One PostgreSQL database (fydahealth), one schema per module. Each module's DbContext
/// keeps its own migrations history table inside its schema so migrations stay independent.
/// </summary>
public static class AppDbContextConfiguration
{
    public static DbContextOptionsBuilder UseAppDb(this DbContextOptionsBuilder options, string connectionString)
    {
        return options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable("__ef_migrations_history", AppDbContext.Schema));
    }
}
