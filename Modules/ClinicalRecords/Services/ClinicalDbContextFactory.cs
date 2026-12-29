using FydaHealth.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FydaHealth.Api.Modules.ClinicalRecords.Services;

public sealed class ClinicalDbContextFactory : IDesignTimeDbContextFactory<ClinicalDbContext>
{
    public ClinicalDbContext CreateDbContext(string[] args)
    {
        var configuration = DesignTimeConfiguration.Create();
        var connectionString = DesignTimeConfiguration.GetRequiredConnectionString(configuration);

        var options = new DbContextOptionsBuilder<ClinicalDbContext>();
        options.UseModuleDb(connectionString, ClinicalDbContext.Schema);
        return new ClinicalDbContext(options.Options);
    }
}
