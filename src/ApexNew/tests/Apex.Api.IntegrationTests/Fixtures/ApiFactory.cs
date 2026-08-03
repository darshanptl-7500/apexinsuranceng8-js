using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Apex.Api.IntegrationTests.Fixtures;

/// <summary>
/// Boots <c>Apex.Api</c> via <see cref="WebApplicationFactory{TEntryPoint}"/> against a
/// Testcontainers-backed SQL Server. Overrides configuration with the Testcontainers
/// connection string and empty Key Vault URI so the boot-time probe self-skips.
/// </summary>
// Anchored to Apex.Api.AssemblyMarker (not Program) because Apex.Api and Apex.Yarp both
// declare a top-level `public partial class Program`, which is ambiguous when both are
// referenced from this test project.
public sealed class ApiFactory : WebApplicationFactory<Apex.Api.AssemblyMarker>, IAsyncLifetime
{
    private readonly SqlServerFixture _sql = new();

    public string ConnectionString => _sql.ConnectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, cfg) =>
        {
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:ConnectionString"] = _sql.ConnectionString,
                ["Database:CommandTimeoutSeconds"] = "30",
                ["KeyVault:Uri"] = string.Empty
            });
        });
    }

    public async Task InitializeAsync() => await _sql.InitializeAsync();

    public new async Task DisposeAsync()
    {
        await _sql.DisposeAsync();
        await base.DisposeAsync();
    }

    public Task ResetAsync() => _sql.ResetAsync();
}
