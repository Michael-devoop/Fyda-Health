using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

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
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets<AppDbContextFactory>()
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("FydaHealth");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Set ConnectionStrings:FydaHealth with `dotnet user-secrets set` or the ConnectionStrings__FydaHealth environment variable.");
        }

        var options = new DbContextOptionsBuilder<AppDbContext>();
        options.UseAppDb(connectionString);
        return new AppDbContext(options.Options);
    }
}
