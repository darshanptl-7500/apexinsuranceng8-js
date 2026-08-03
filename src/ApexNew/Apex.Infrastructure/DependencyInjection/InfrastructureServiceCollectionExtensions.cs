using Apex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Apex.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>
    /// Wires the skeleton <see cref="ApexDbContext"/>. Empty <c>Database:ConnectionString</c>
    /// leaves the context unprovidered — dev/test hosts still boot; integration tests supply the
    /// Testcontainers connection string via WebApplicationFactory.
    /// </summary>
    public static IServiceCollection AddApexInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var cs = configuration["Database:ConnectionString"];
        services.AddDbContext<ApexDbContext>(o =>
        {
            if (!string.IsNullOrWhiteSpace(cs))
            {
                o.UseSqlServer(cs);
            }
        });
        return services;
    }
}
