---
plan: 05
phase: 01
title: Test infrastructure — skeleton DbContext, WebApplicationFactory + Testcontainers, Playwright, Respawn, seed
wave: 3
depends_on: [01, 02, 03, 04]
files_modified:
  - src/ApexNew/Apex.Infrastructure/Persistence/**
  - src/ApexNew/tests/Apex.Api.IntegrationTests/**
  - src/ApexNew/tests/Apex.E2E/**
  - src/ApexNew/tests/seed/**
autonomous: true
requirements: [FND-03, TST-01, TST-02, TST-03, TST-04]
must_haves:
  - "Skeleton ApexDbContext exists with an IEntityTypeConfiguration<T>-style mapping for a smoke entity — no EnsureCreated, no migrations"
  - "Apex.Api.IntegrationTests uses WebApplicationFactory<Program> + Testcontainers.MsSql to hit real HTTP + real SQL"
  - "YARP smoke test boots Apex.Yarp via WebApplicationFactory<Apex.Yarp.Program> and asserts /healthz returns 200"
  - "Apex.E2E Playwright project scaffolded with parallel workers, retries=2 in CI only, project-based sharding"
  - "Respawn resets non-reference tables between integration tests; versioned SQL seed script populates reference data"
  - "No test asserts expect(true).toBe(true) style placeholders (CLAUDE.md §Testing)"
---

<objective>
Deliver the full test infrastructure the rest of the milestone builds on. Skeleton `ApexDbContext` proves the FND-03 hand-aligned pattern (Guardrail 2 — no EnsureCreated, no migrations against Azure SQL). Integration tests use `WebApplicationFactory<Program>` against a Testcontainers-hosted MSSQL server (D-11, D-19), with Respawn resetting non-reference data between tests (D-18) and a versioned SQL seed populating reference data. Playwright E2E project is scaffolded per D-20 with workers=CPU count, retries=2 on CI only, project-based sharding by feature module. All test projects live under `src/ApexNew/tests/`.
</objective>

<tasks>

### Task 1 — Skeleton `ApexDbContext` with a single smoke entity (FND-03, Guardrail 2)

<action>
Add to `Apex.Infrastructure`:
- `src/ApexNew/Apex.Infrastructure/Persistence/ApexDbContext.cs`:
  ```csharp
  using Microsoft.EntityFrameworkCore;

  namespace Apex.Infrastructure.Persistence;

  public sealed class ApexDbContext(DbContextOptions<ApexDbContext> options) : DbContext(options)
  {
      public DbSet<HealthProbeEntity> HealthProbes => Set<HealthProbeEntity>();

      protected override void OnModelCreating(ModelBuilder modelBuilder)
      {
          modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApexDbContext).Assembly);
      }
  }

  public sealed class HealthProbeEntity
  {
      public int Id { get; set; }
      public DateTimeOffset CreatedUtc { get; set; }
  }
  ```
- `src/ApexNew/Apex.Infrastructure/Persistence/Configurations/HealthProbeEntityConfiguration.cs`:
  ```csharp
  using Microsoft.EntityFrameworkCore;
  using Microsoft.EntityFrameworkCore.Metadata.Builders;

  namespace Apex.Infrastructure.Persistence.Configurations;

  public sealed class HealthProbeEntityConfiguration : IEntityTypeConfiguration<HealthProbeEntity>
  {
      public void Configure(EntityTypeBuilder<HealthProbeEntity> b)
      {
          b.ToTable("HealthProbe", schema: "apex");
          b.HasKey(x => x.Id);
          b.Property(x => x.CreatedUtc).IsRequired();
      }
  }
  ```
- `src/ApexNew/Apex.Infrastructure/DependencyInjection/InfrastructureServiceCollectionExtensions.cs`:
  ```csharp
  using Microsoft.EntityFrameworkCore;
  using Microsoft.Extensions.Configuration;
  using Microsoft.Extensions.DependencyInjection;
  using Apex.Infrastructure.Persistence;

  namespace Apex.Infrastructure.DependencyInjection;

  public static class InfrastructureServiceCollectionExtensions
  {
      public static IServiceCollection AddApexInfrastructure(this IServiceCollection services, IConfiguration config)
      {
          var cs = config["Database:ConnectionString"];
          services.AddDbContext<ApexDbContext>(o =>
          {
              if (!string.IsNullOrWhiteSpace(cs))
                  o.UseSqlServer(cs);
          });
          return services;
      }
  }
  ```
Wire from `Apex.Api/Program.cs`: `builder.Services.AddApexInfrastructure(builder.Configuration);` before `builder.Build()`.

**HARD constraint (Guardrail 2):** anywhere in the solution, `Database.EnsureCreated`, `EnsureCreatedAsync`, or `Database.Migrate` calls are FORBIDDEN and must fail architecture tests.
</action>
<read_first>
- CLAUDE.md (Guardrail 2)
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (FND-03 mapping)
- src/ApexNew/Apex.Infrastructure/Apex.Infrastructure.csproj
- src/ApexNew/Apex.Api/Program.cs
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/Apex.Infrastructure/Persistence/ApexDbContext.cs`
- `test -f src/ApexNew/Apex.Infrastructure/Persistence/Configurations/HealthProbeEntityConfiguration.cs`
- `grep -q 'ApplyConfigurationsFromAssembly' src/ApexNew/Apex.Infrastructure/Persistence/ApexDbContext.cs`
- `grep -q 'AddApexInfrastructure' src/ApexNew/Apex.Api/Program.cs`
- No forbidden calls: `! grep -rE 'EnsureCreated|Database\.Migrate\(' src/ApexNew/`
</acceptance_criteria>

### Task 2 — Add `NoEfMigrationsRule` to architecture tests

<action>
Append to `src/ApexNew/tests/Apex.Architecture.Tests/BannedPackageRules.cs` (same test class OK) or add a new file `NoEfMigrationsRule.cs`:
```csharp
using System.IO;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace Apex.Architecture.Tests;

public class NoEfMigrationsRule
{
    [Fact]
    public void No_source_may_call_EnsureCreated_or_Migrate()
    {
        var root = FindSolutionRoot();
        var files = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}tests{Path.DirectorySeparatorChar}Apex.Architecture.Tests{Path.DirectorySeparatorChar}"));
        foreach (var f in files)
        {
            var content = File.ReadAllText(f);
            content.Should().NotContain("EnsureCreated",   $"{f} must not call EnsureCreated (Guardrail 2)");
            content.Should().NotContain("Database.Migrate", $"{f} must not call Database.Migrate (Guardrail 2)");
        }
    }

    private static string FindSolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Apex.sln"))) dir = dir.Parent;
        return dir!.FullName;
    }
}
```
</action>
<read_first>
- CLAUDE.md (Guardrail 2)
- src/ApexNew/tests/Apex.Architecture.Tests/BannedPackageRules.cs
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/tests/Apex.Architecture.Tests/NoEfMigrationsRule.cs`
- `grep -q 'EnsureCreated' src/ApexNew/tests/Apex.Architecture.Tests/NoEfMigrationsRule.cs`
- `dotnet test src/ApexNew/tests/Apex.Architecture.Tests/Apex.Architecture.Tests.csproj -c Debug` exits 0
</acceptance_criteria>

### Task 3 — Create `Apex.Api.IntegrationTests` (WebApplicationFactory + Testcontainers + Respawn)

<action>
From `src/ApexNew/`:
```
dotnet new xunit -n Apex.Api.IntegrationTests -o tests/Apex.Api.IntegrationTests -f net10.0
dotnet sln Apex.sln add tests/Apex.Api.IntegrationTests/Apex.Api.IntegrationTests.csproj
```
Package references (no Version=): `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `Microsoft.AspNetCore.Mvc.Testing`, `FluentAssertions`, `Moq`, `coverlet.collector`, `Testcontainers`, `Testcontainers.MsSql`, `Respawn`, `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.SqlServer`.
Project references: `Apex.Api`, `Apex.Infrastructure`, `Apex.Yarp`.
Delete default `UnitTest1.cs`.

Create `tests/Apex.Api.IntegrationTests/Fixtures/SqlServerFixture.cs`:
```csharp
using System.IO;
using Microsoft.Data.SqlClient;
using Respawn;
using Testcontainers.MsSql;
using Xunit;

namespace Apex.Api.IntegrationTests.Fixtures;

public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    public string ConnectionString => _container.GetConnectionString();
    private Respawner? _respawner;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        // Baseline seed for reference/lookup data (D-18)
        var seedPath = Path.Combine(FindSolutionRoot(), "tests", "seed", "001_baseline_reference.sql");
        if (File.Exists(seedPath))
        {
            await using var conn = new SqlConnection(ConnectionString);
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = await File.ReadAllTextAsync(seedPath);
            await cmd.ExecuteNonQueryAsync();
        }
        await using (var conn = new SqlConnection(ConnectionString))
        {
            await conn.OpenAsync();
            _respawner = await Respawner.CreateAsync(conn, new RespawnerOptions
            {
                TablesToIgnore = new[] { new Respawn.Graph.Table("apex", "RefLookup") },
                DbAdapter = DbAdapter.SqlServer
            });
        }
    }

    public async Task ResetAsync()
    {
        if (_respawner is null) return;
        await using var conn = new SqlConnection(ConnectionString);
        await conn.OpenAsync();
        await _respawner.ResetAsync(conn);
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    private static string FindSolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Apex.sln"))) dir = dir.Parent;
        return dir!.FullName;
    }
}
```

Create `tests/Apex.Api.IntegrationTests/Fixtures/ApiFactory.cs`:
```csharp
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Apex.Api.IntegrationTests.Fixtures;

public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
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
                ["KeyVault:Uri"] = ""
            });
        });
    }

    public async Task InitializeAsync() => await _sql.InitializeAsync();
    public new async Task DisposeAsync() { await _sql.DisposeAsync(); await base.DisposeAsync(); }
    public Task ResetAsync() => _sql.ResetAsync();
}
```

Create `tests/Apex.Api.IntegrationTests/HealthzTests.cs`:
```csharp
using System.Net;
using System.Net.Http.Json;
using Apex.Api.IntegrationTests.Fixtures;
using FluentAssertions;
using Xunit;

namespace Apex.Api.IntegrationTests;

public sealed class HealthzTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Healthz_returns_ok()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/healthz");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        body!["status"].Should().Be("ok");
    }
}
```

Create `tests/Apex.Api.IntegrationTests/YarpSmokeTests.cs`:
```csharp
using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Apex.Api.IntegrationTests;

public sealed class YarpSmokeTests : IClassFixture<WebApplicationFactory<Apex.Yarp.AssemblyMarker>>
{
    private readonly WebApplicationFactory<Apex.Yarp.AssemblyMarker> _factory;
    public YarpSmokeTests(WebApplicationFactory<Apex.Yarp.AssemblyMarker> factory) => _factory = factory;

    [Fact]
    public async Task Yarp_healthz_returns_ok()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/healthz");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
```
Note: `WebApplicationFactory<T>` needs a typeof anchor from the target project. `Apex.Yarp.AssemblyMarker` was created in plan 01-02 Task 3 — verify it exists and expose `Program` as `public partial class Program` (already done in plan 01-03 Task 2).
</action>
<read_first>
- src/ApexNew/Apex.Api/Program.cs
- src/ApexNew/Apex.Yarp/Program.cs
- src/ApexNew/Apex.Yarp/AssemblyMarker.cs
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-11, D-18, D-19)
- CLAUDE.md (§Testing)
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/tests/Apex.Api.IntegrationTests/Apex.Api.IntegrationTests.csproj`
- `grep -q 'Testcontainers.MsSql' src/ApexNew/tests/Apex.Api.IntegrationTests/Apex.Api.IntegrationTests.csproj`
- `grep -q 'Respawn' src/ApexNew/tests/Apex.Api.IntegrationTests/Apex.Api.IntegrationTests.csproj`
- `grep -q 'Microsoft.AspNetCore.Mvc.Testing' src/ApexNew/tests/Apex.Api.IntegrationTests/Apex.Api.IntegrationTests.csproj`
- `test -f src/ApexNew/tests/Apex.Api.IntegrationTests/Fixtures/SqlServerFixture.cs`
- `test -f src/ApexNew/tests/Apex.Api.IntegrationTests/Fixtures/ApiFactory.cs`
- `test -f src/ApexNew/tests/Apex.Api.IntegrationTests/HealthzTests.cs`
- `test -f src/ApexNew/tests/Apex.Api.IntegrationTests/YarpSmokeTests.cs`
- `grep -q 'mcr.microsoft.com/mssql/server' src/ApexNew/tests/Apex.Api.IntegrationTests/Fixtures/SqlServerFixture.cs`
- No `expect(true).toBe(true)` style asserts: `! grep -rn 'Should().BeTrue().*true' src/ApexNew/tests/`
</acceptance_criteria>

### Task 4 — Versioned SQL seed script for reference data (D-18)

<action>
Create `src/ApexNew/tests/seed/001_baseline_reference.sql`:
```sql
-- D-18: baseline reference/lookup seed for integration tests. Applied on Testcontainer start.
IF SCHEMA_ID('apex') IS NULL EXEC('CREATE SCHEMA apex');
IF OBJECT_ID('apex.RefLookup') IS NULL
    CREATE TABLE apex.RefLookup ( Code NVARCHAR(32) NOT NULL PRIMARY KEY, DisplayName NVARCHAR(128) NOT NULL );
IF OBJECT_ID('apex.HealthProbe') IS NULL
    CREATE TABLE apex.HealthProbe ( Id INT IDENTITY(1,1) PRIMARY KEY, CreatedUtc DATETIMEOFFSET NOT NULL );
MERGE apex.RefLookup AS t
USING (VALUES ('ACTIVE','Active'), ('INACTIVE','Inactive')) AS s(Code, DisplayName)
ON t.Code = s.Code
WHEN NOT MATCHED THEN INSERT (Code, DisplayName) VALUES (s.Code, s.DisplayName);
```
Add `src/ApexNew/tests/seed/README.md` explaining that scripts are numbered `NNN_name.sql`, applied in order at container start, and that Respawn resets all tables NOT listed in `TablesToIgnore` between tests — so reference tables live here, non-reference data lives per-test.
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-18)
- CLAUDE.md (Guardrail 2)
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/tests/seed/001_baseline_reference.sql`
- `test -f src/ApexNew/tests/seed/README.md`
- `grep -q 'apex.HealthProbe' src/ApexNew/tests/seed/001_baseline_reference.sql`
- `grep -q 'RefLookup' src/ApexNew/tests/seed/001_baseline_reference.sql`
</acceptance_criteria>

### Task 5 — Create `Apex.E2E` Playwright project (D-20)

<action>
From `src/ApexNew/`:
```
dotnet new xunit -n Apex.E2E -o tests/Apex.E2E -f net10.0
dotnet sln Apex.sln add tests/Apex.E2E/Apex.E2E.csproj
```
Package refs (no Version=): `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `Microsoft.Playwright`, `FluentAssertions`, `coverlet.collector`.

Create `tests/Apex.E2E/playwright.config.cs` (xUnit-driven Playwright config — read runtime knobs from env):
```csharp
namespace Apex.E2E;

public static class PlaywrightConfig
{
    public static bool IsCi        => Environment.GetEnvironmentVariable("CI") == "true";
    public static int  Retries     => IsCi ? 2 : 0;
    public static int  Workers     => IsCi ? Environment.ProcessorCount : Math.Max(1, Environment.ProcessorCount / 2);
    public static string BaseUrl   => Environment.GetEnvironmentVariable("APEX_E2E_BASE_URL") ?? "http://localhost:5000";
}
```

Create `tests/Apex.E2E/SmokeTests.cs`:
```csharp
using FluentAssertions;
using Microsoft.Playwright;
using Xunit;

namespace Apex.E2E;

[Trait("Category", "Smoke")]
[Trait("Feature", "Foundation")]
public sealed class SmokeTests : IAsyncLifetime
{
    private IPlaywright? _pw;
    private IBrowser? _browser;

    public async Task InitializeAsync()
    {
        _pw = await Playwright.CreateAsync();
        _browser = await _pw.Chromium.LaunchAsync();
    }

    public async Task DisposeAsync()
    {
        if (_browser is not null) await _browser.CloseAsync();
        _pw?.Dispose();
    }

    [Fact]
    public async Task Root_returns_success()
    {
        // Smoke: staging slot must respond. See D-17: E2E runs against deployed staging slot.
        var ctx  = await _browser!.NewContextAsync();
        var page = await ctx.NewPageAsync();
        var resp = await page.GotoAsync($"{PlaywrightConfig.BaseUrl}/healthz");
        resp.Should().NotBeNull();
        resp!.Ok.Should().BeTrue();
    }
}
```

Create `tests/Apex.E2E/README.md` documenting:
- D-20: workers = CPU count in CI, half in dev; project-based sharding by `[Trait("Feature", ...)]`; retries=2 in CI only.
- D-17: E2E runs against the deployed staging slot after `deploy.yml`, not against a WebApplicationFactory host.
- Install browsers via `pwsh bin/Debug/net10.0/playwright.ps1 install` (referenced by CI in plan 01-06).
- Deterministic seed: E2E uses the same versioned seed under `tests/seed/` refreshed on staging DB before each run (owned by plan 01-06 deploy pipeline).

Add xUnit collection with `[assembly: CollectionBehavior(MaxParallelThreads = Environment.ProcessorCount)]` in `tests/Apex.E2E/AssemblyInfo.cs`.
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-17, D-18, D-20)
- CLAUDE.md (§Testing — Playwright, no expect(true) placeholders)
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/tests/Apex.E2E/Apex.E2E.csproj`
- `grep -q 'Microsoft.Playwright' src/ApexNew/tests/Apex.E2E/Apex.E2E.csproj`
- `test -f src/ApexNew/tests/Apex.E2E/playwright.config.cs`
- `test -f src/ApexNew/tests/Apex.E2E/SmokeTests.cs`
- `test -f src/ApexNew/tests/Apex.E2E/README.md`
- `grep -q 'Retries.*IsCi.*2' src/ApexNew/tests/Apex.E2E/playwright.config.cs`
- `grep -q 'Environment.ProcessorCount' src/ApexNew/tests/Apex.E2E/playwright.config.cs`
- No placeholder specs: `! grep -rn 'expect(true).toBe(true)' src/ApexNew/tests/`
</acceptance_criteria>

</tasks>

<verification>
```
# Full solution build
dotnet build src/ApexNew/Apex.sln -c Release --no-restore /warnaserror
# Unit + architecture tests (no Docker needed)
dotnet test src/ApexNew/Apex.sln --no-build -c Release \
  --filter "FullyQualifiedName!~IntegrationTests&FullyQualifiedName!~Apex.E2E" \
  --logger trx
# Integration tests (requires Docker — Testcontainers pulls mcr.microsoft.com/mssql/server)
dotnet test src/ApexNew/tests/Apex.Api.IntegrationTests/Apex.Api.IntegrationTests.csproj \
  -c Release --logger trx
# E2E project must at least build; browsers not required to run smoke in this plan's local verify:
dotnet build src/ApexNew/tests/Apex.E2E/Apex.E2E.csproj -c Release
```
</verification>

<must_haves>
- Skeleton `ApexDbContext` uses `IEntityTypeConfiguration<T>` via `ApplyConfigurationsFromAssembly`; no `EnsureCreated` / no `Database.Migrate` anywhere (asserted by architecture test).
- `Apex.Api.IntegrationTests` exercises real HTTP + real SQL via `WebApplicationFactory<Program>` + Testcontainers.MsSql.
- YARP boots via `WebApplicationFactory<Apex.Yarp.AssemblyMarker>` and its `/healthz` returns 200.
- Respawn resets non-reference tables between tests; `tests/seed/001_baseline_reference.sql` seeds reference tables at container start.
- `Apex.E2E` scaffolded with D-20 parallelization: workers=CPU count in CI, retries=2 on CI only, project-based sharding via `[Trait("Feature", ...)]`.
- No placeholder `expect(true).toBe(true)` specs anywhere.
</must_haves>
