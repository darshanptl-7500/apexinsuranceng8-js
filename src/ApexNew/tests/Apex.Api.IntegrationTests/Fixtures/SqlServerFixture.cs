using System.IO;
using Microsoft.Data.SqlClient;
using Respawn;
using Respawn.Graph;
using Testcontainers.MsSql;

namespace Apex.Api.IntegrationTests.Fixtures;

/// <summary>
/// Testcontainers-hosted SQL Server (D-11 / D-19). Runs the versioned baseline seed once at
/// startup and configures a <see cref="Respawner"/> to reset non-reference tables between
/// tests (D-18). Reference/lookup tables listed in <see cref="TablesToIgnore"/> survive resets.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private static readonly Table[] TablesToIgnore =
    {
        new("apex", "RefLookup")
    };

    private readonly MsSqlContainer _container = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    private Respawner? _respawner;

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var seedPath = Path.Combine(FindSolutionRoot(), "tests", "seed", "001_baseline_reference.sql");
        if (File.Exists(seedPath))
        {
            var script = await File.ReadAllTextAsync(seedPath);
            await using var conn = new SqlConnection(ConnectionString);
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = script;
            await cmd.ExecuteNonQueryAsync();
        }

        await using (var conn = new SqlConnection(ConnectionString))
        {
            await conn.OpenAsync();
            _respawner = await Respawner.CreateAsync(conn, new RespawnerOptions
            {
                TablesToIgnore = TablesToIgnore,
                DbAdapter = DbAdapter.SqlServer
            });
        }
    }

    public async Task ResetAsync()
    {
        if (_respawner is null)
        {
            return;
        }
        await using var conn = new SqlConnection(ConnectionString);
        await conn.OpenAsync();
        await _respawner.ResetAsync(conn);
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    private static string FindSolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Apex.sln")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? throw new InvalidOperationException("Apex.sln not found walking up from test bin dir");
    }
}
