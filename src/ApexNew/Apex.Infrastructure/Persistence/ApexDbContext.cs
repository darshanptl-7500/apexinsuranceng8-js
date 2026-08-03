using Microsoft.EntityFrameworkCore;

namespace Apex.Infrastructure.Persistence;

/// <summary>
/// Skeleton EF Core context (FND-03 / Guardrail 2).
/// The schema is authoritative in <c>database/</c>. This context binds C# types to those tables
/// via <see cref="IEntityTypeConfiguration{TEntity}"/>. The forbidden schema-mutation APIs are
/// enforced by the architecture-test rule in the Apex.Architecture.Tests project.
/// </summary>
public sealed class ApexDbContext(DbContextOptions<ApexDbContext> options) : DbContext(options)
{
    public DbSet<HealthProbeEntity> HealthProbes => Set<HealthProbeEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApexDbContext).Assembly);
    }
}

/// <summary>
/// Smoke entity so the DbContext and Testcontainers integration path have at least one binding
/// to exercise. Replaced/expanded per business slice as later phases port their tables.
/// </summary>
public sealed class HealthProbeEntity
{
    public int Id { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
}
