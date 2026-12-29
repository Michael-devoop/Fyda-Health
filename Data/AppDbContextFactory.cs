using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FydaHealth.Api.Data;

/// <summary>
/// Allows `dotnet ef migrations add ...` / `database update` to construct AppDbContext
/// without booting the whole web host (which requires JWT settings and seeds other stores).
/// Reads the connection string from user secrets or ConnectionStrings__FydaHealth.
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var configuration = DesignTimeConfiguration.Create();
        var connectionString = DesignTimeConfiguration.GetRequiredConnectionString(configuration);

        var options = new DbContextOptionsBuilder<AppDbContext>();
        options.UseAppDb(connectionString);
        return new AppDbContext(options.Options);
    }
}
