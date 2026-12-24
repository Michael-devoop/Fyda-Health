using FydaHealth.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FaydaHealth.Pharmacy.Services;

public sealed class PharmacyDbContextFactory : IDesignTimeDbContextFactory<PharmacyDbContext>
{
    public PharmacyDbContext CreateDbContext(string[] args)
    {
        var configuration = DesignTimeConfiguration.Create();
        var connectionString = DesignTimeConfiguration.GetRequiredConnectionString(configuration);

        var options = new DbContextOptionsBuilder<PharmacyDbContext>();
        options.UseModuleDb(connectionString, PharmacyDbContext.Schema);
        return new PharmacyDbContext(options.Options);
    }
}
