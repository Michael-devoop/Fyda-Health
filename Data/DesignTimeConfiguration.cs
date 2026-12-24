using Microsoft.Extensions.Configuration;

namespace FydaHealth.Api.Data;

/// <summary>
/// Builds configuration for `dotnet ef` design-time factories without booting the web host.
/// Reads appsettings, user secrets (UserSecretsId in the csproj) and environment variables.
/// </summary>
public static class DesignTimeConfiguration
{
    public static IConfigurationRoot Create() =>
        new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets(typeof(DesignTimeConfiguration).Assembly)
            .AddEnvironmentVariables()
            .Build();

    public static string GetRequiredConnectionString(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("FydaHealth");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Set ConnectionStrings:FydaHealth with `dotnet user-secrets set` or the ConnectionStrings__FydaHealth environment variable.");
        }

        return connectionString;
    }
}
