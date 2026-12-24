using FydaHealth.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FaydaHealth.Prescriptions.Services;

public sealed class PrescriptionDbContextFactory : IDesignTimeDbContextFactory<PrescriptionDbContext>
{
    public PrescriptionDbContext CreateDbContext(string[] args)
    {
        var configuration = DesignTimeConfiguration.Create();
        var connectionString = DesignTimeConfiguration.GetRequiredConnectionString(configuration);

        var options = new DbContextOptionsBuilder<PrescriptionDbContext>();
        options.UseModuleDb(connectionString, PrescriptionDbContext.Schema);
        return new PrescriptionDbContext(options.Options);
    }
}
