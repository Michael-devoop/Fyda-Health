using FydaHealth.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FydaHealth.Api.Modules.Laboratory.Services;

public sealed class LaboratoryDbContextFactory : IDesignTimeDbContextFactory<LaboratoryDbContext>
{
    public LaboratoryDbContext CreateDbContext(string[] args)
    {
        var configuration = DesignTimeConfiguration.Create();
        var connectionString = DesignTimeConfiguration.GetRequiredConnectionString(configuration);

        var options = new DbContextOptionsBuilder<LaboratoryDbContext>();
        options.UseModuleDb(connectionString, LaboratoryDbContext.Schema);
        return new LaboratoryDbContext(options.Options);
    }
}
