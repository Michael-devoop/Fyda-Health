using FydaHealth.Api.Modules.ClinicalRecords.Services;
using Microsoft.EntityFrameworkCore;

namespace FydaHealth.Api.Tests;

internal sealed class TestClinicalDbFactory(DbContextOptions<ClinicalDbContext> options)
    : IDbContextFactory<ClinicalDbContext>
{
    public ClinicalDbContext CreateDbContext() => new(options);

    public Task<ClinicalDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(CreateDbContext());

    public static TestClinicalDbFactory Create() =>
        new(new DbContextOptionsBuilder<ClinicalDbContext>()
            .UseInMemoryDatabase($"clinical-tests-{Guid.NewGuid()}")
            .Options);
}

internal static class ClinicalTestDbExtensions
{
    public static async Task<List<TEntity>> AllAsync<TEntity>(this TestClinicalDbFactory factory)
        where TEntity : class
    {
        await using var db = factory.CreateDbContext();
        return await db.Set<TEntity>().AsNoTracking().ToListAsync();
    }
}
