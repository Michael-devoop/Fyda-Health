using FydaHealth.Api.Modules.Audit.Services;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FydaHealth.Api.Modules.Laboratory.Services;
using FydaHealth.Api.Modules.PatientPortal.Services;
using FaydaHealth.Prescriptions.Services;
using Microsoft.EntityFrameworkCore;

namespace FydaHealth.Api.Tests;

internal sealed class TestMedicationReadService : IMedicationReadService
{
    public List<MedicationRequestSnapshot> Requests { get; } = [];
    public List<MedicationDispenseSnapshot> Dispenses { get; } = [];

    public Task<IReadOnlyList<MedicationRequestSnapshot>> GetRequestsAsync(
        Guid patientId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<MedicationRequestSnapshot>>(
            Requests.Where(item => item.PatientId == patientId).ToList());

    public Task<IReadOnlyList<MedicationDispenseSnapshot>> GetDispensesAsync(
        Guid patientId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<MedicationDispenseSnapshot>>(
            Dispenses.Where(item => item.PatientId == patientId).ToList());
}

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

internal sealed class TestLaboratoryDbFactory(DbContextOptions<LaboratoryDbContext> options)
    : IDbContextFactory<LaboratoryDbContext>
{
    public LaboratoryDbContext CreateDbContext() => new(options);

    public Task<LaboratoryDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(CreateDbContext());

    public static TestLaboratoryDbFactory Create() =>
        new(new DbContextOptionsBuilder<LaboratoryDbContext>()
            .UseInMemoryDatabase($"laboratory-tests-{Guid.NewGuid()}")
            .Options);
}

internal sealed class TestAuditDbFactory(DbContextOptions<AuditDbContext> options)
    : IDbContextFactory<AuditDbContext>
{
    public AuditDbContext CreateDbContext() => new(options);

    public Task<AuditDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(CreateDbContext());

    public static TestAuditDbFactory Create() =>
        new(new DbContextOptionsBuilder<AuditDbContext>()
            .UseInMemoryDatabase($"audit-tests-{Guid.NewGuid()}")
            .Options);
}

internal sealed class TestPortalDbFactory(DbContextOptions<PortalDbContext> options)
    : IDbContextFactory<PortalDbContext>
{
    public PortalDbContext CreateDbContext() => new(options);

    public Task<PortalDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(CreateDbContext());

    public static TestPortalDbFactory Create() =>
        new(new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase($"portal-tests-{Guid.NewGuid()}")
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

    public static async Task<List<TEntity>> AllAsync<TEntity>(this TestLaboratoryDbFactory factory)
        where TEntity : class
    {
        await using var db = factory.CreateDbContext();
        return await db.Set<TEntity>().AsNoTracking().ToListAsync();
    }

    public static async Task<List<TEntity>> AllAsync<TEntity>(this TestAuditDbFactory factory)
        where TEntity : class
    {
        await using var db = factory.CreateDbContext();
        return await db.Set<TEntity>().AsNoTracking().ToListAsync();
    }

    public static async Task<List<TEntity>> AllAsync<TEntity>(this TestPortalDbFactory factory)
        where TEntity : class
    {
        await using var db = factory.CreateDbContext();
        return await db.Set<TEntity>().AsNoTracking().ToListAsync();
    }
}
