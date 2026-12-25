using FydaHealth.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FaydHealth.Api.Modules.IdentityConsent.Services;

public sealed class IdentityDbContextFactory : IDesignTimeDbContextFactory<IdentityDbContext>
{
    public IdentityDbContext CreateDbContext(string[] args)
    {
        var configuration = DesignTimeConfiguration.Create();
        var connectionString = DesignTimeConfiguration.GetRequiredConnectionString(configuration);

        var options = new DbContextOptionsBuilder<IdentityDbContext>();
        options.UseModuleDb(connectionString, IdentityDbContext.Schema);
        return new IdentityDbContext(options.Options);
    }
}
