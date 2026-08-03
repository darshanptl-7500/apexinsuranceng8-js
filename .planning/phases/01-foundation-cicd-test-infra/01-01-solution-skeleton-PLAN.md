---
plan: 01
phase: 01
title: Solution skeleton, Directory.Packages/Build.props, Clean Architecture projects
wave: 1
depends_on: []
files_modified:
  - src/ApexNew/Apex.sln
  - src/ApexNew/Directory.Build.props
  - src/ApexNew/Directory.Packages.props
  - src/ApexNew/.editorconfig
  - src/ApexNew/global.json
  - src/ApexNew/Apex.Domain/**
  - src/ApexNew/Apex.Application/**
  - src/ApexNew/Apex.Infrastructure/**
  - src/ApexNew/Apex.Api/**
  - src/ApexNew/tests/Apex.Domain.Tests/**
  - src/ApexNew/tests/Apex.Application.Tests/**
  - src/ApexNew/tests/Apex.Infrastructure.Tests/**
autonomous: true
requirements: [FND-01, FND-02, FND-04, FND-06, TST-01]
must_haves:
  - "dotnet build succeeds on macOS and Windows from src/ApexNew/Apex.sln"
  - "All projects target net10.0 with Nullable=enable, TreatWarningsAsErrors=true"
  - "Central Package Management enforced via Directory.Packages.props"
  - "MEDI (Microsoft.Extensions.DependencyInjection) is the DI container; Unity is nowhere referenced"
  - "Serilog is the only logging package referenced"
  - "xUnit + Moq + FluentAssertions 7 wired in test projects"
---

<objective>
Create the new .NET 10 Clean Architecture solution at `src/ApexNew/` as a sibling to the legacy `src/` tree, per D-01/D-02/D-03. Establish Central Package Management (D-04) with a `Directory.Packages.props` locking versions and a `Directory.Build.props` applying `net10.0`, `Nullable=enable`, `TreatWarningsAsErrors=true`, and `AnalysisLevel=latest-recommended` to every project. Wire xUnit + Moq + FluentAssertions 7 (v7 PINNED — v8 requires commercial license per CLAUDE.md/STACK) into the three unit-test projects. Add Serilog + `Microsoft.Extensions.Logging` package references and an `.editorconfig` with sensible .NET defaults. Produces a green `dotnet build` and `dotnet test` on macOS + Windows against nothing (no DB access yet); DbContext scaffolding and integration/E2E come from plan 01-05.
</objective>

<tasks>

### Task 1 — Create solution folder + `global.json` pinning SDK

<action>
Create `src/ApexNew/global.json`:
```json
{
  "sdk": {
    "version": "10.0.100",
    "rollForward": "latestFeature",
    "allowPrerelease": false
  }
}
```
Create empty solution: `dotnet new sln --name Apex --output src/ApexNew`.
</action>
<read_first>
- CLAUDE.md (Stack Constraints)
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-01, D-02)
- .planning/research/STACK.md
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/global.json` exits 0
- `grep -q '"version": "10.0.100"' src/ApexNew/global.json`
- `test -f src/ApexNew/Apex.sln`
</acceptance_criteria>

### Task 2 — Author `Directory.Build.props` at `src/ApexNew/`

<action>
Create `src/ApexNew/Directory.Build.props`:
```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <LangVersion>latest</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <AnalysisLevel>latest-recommended</AnalysisLevel>
    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
    <NoWarn>$(NoWarn);CS1591</NoWarn>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
    <CentralPackageTransitivePinningEnabled>true</CentralPackageTransitivePinningEnabled>
    <DeterministicSourcePaths>true</DeterministicSourcePaths>
    <ContinuousIntegrationBuild Condition="'$(GITHUB_ACTIONS)' == 'true'">true</ContinuousIntegrationBuild>
  </PropertyGroup>
</Project>
```
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-04)
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/Directory.Build.props`
- `grep -q 'net10.0' src/ApexNew/Directory.Build.props`
- `grep -q 'TreatWarningsAsErrors>true' src/ApexNew/Directory.Build.props`
- `grep -q 'ManagePackageVersionsCentrally>true' src/ApexNew/Directory.Build.props`
- `grep -q 'AnalysisLevel>latest-recommended' src/ApexNew/Directory.Build.props`
</acceptance_criteria>

### Task 3 — Author `Directory.Packages.props` (Central Package Management)

<action>
Create `src/ApexNew/Directory.Packages.props` with these pinned versions. FluentAssertions is PINNED at 7.x (D-04 / CLAUDE.md — v8 requires commercial license):
```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>
  <ItemGroup>
    <!-- Runtime / framework -->
    <PackageVersion Include="Microsoft.Extensions.DependencyInjection" Version="10.0.0" />
    <PackageVersion Include="Microsoft.Extensions.Hosting" Version="10.0.0" />
    <PackageVersion Include="Microsoft.Extensions.Configuration" Version="10.0.0" />
    <PackageVersion Include="Microsoft.Extensions.Configuration.Binder" Version="10.0.0" />
    <PackageVersion Include="Microsoft.Extensions.Options" Version="10.0.0" />
    <PackageVersion Include="Microsoft.Extensions.Options.DataAnnotations" Version="10.0.0" />
    <PackageVersion Include="Microsoft.Extensions.Options.ConfigurationExtensions" Version="10.0.0" />
    <PackageVersion Include="Microsoft.Extensions.Logging" Version="10.0.0" />
    <!-- Logging -->
    <PackageVersion Include="Serilog" Version="4.2.0" />
    <PackageVersion Include="Serilog.AspNetCore" Version="9.0.0" />
    <PackageVersion Include="Serilog.Sinks.Console" Version="6.0.0" />
    <PackageVersion Include="Serilog.Sinks.ApplicationInsights" Version="4.0.0" />
    <PackageVersion Include="Serilog.Settings.Configuration" Version="9.0.0" />
    <!-- Azure -->
    <PackageVersion Include="Azure.Identity" Version="1.13.1" />
    <PackageVersion Include="Azure.Extensions.AspNetCore.Configuration.Secrets" Version="1.4.0" />
    <PackageVersion Include="Azure.Security.KeyVault.Secrets" Version="4.7.0" />
    <PackageVersion Include="Azure.Messaging.ServiceBus" Version="7.18.4" />
    <!-- EF Core -->
    <PackageVersion Include="Microsoft.EntityFrameworkCore" Version="10.0.0" />
    <PackageVersion Include="Microsoft.EntityFrameworkCore.SqlServer" Version="10.0.0" />
    <PackageVersion Include="Microsoft.EntityFrameworkCore.Relational" Version="10.0.0" />
    <!-- ASP.NET Core -->
    <PackageVersion Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="10.0.0" />
    <PackageVersion Include="Microsoft.AspNetCore.OpenApi" Version="10.0.0" />
    <!-- YARP -->
    <PackageVersion Include="Yarp.ReverseProxy" Version="2.2.0" />
    <!-- Testing -->
    <PackageVersion Include="Microsoft.NET.Test.Sdk" Version="17.11.1" />
    <PackageVersion Include="xunit" Version="2.9.2" />
    <PackageVersion Include="xunit.runner.visualstudio" Version="2.8.2" />
    <PackageVersion Include="Moq" Version="4.20.72" />
    <PackageVersion Include="FluentAssertions" Version="7.0.0" />
    <PackageVersion Include="coverlet.collector" Version="6.0.2" />
    <PackageVersion Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.0" />
    <PackageVersion Include="Testcontainers" Version="4.0.0" />
    <PackageVersion Include="Testcontainers.MsSql" Version="4.0.0" />
    <PackageVersion Include="Respawn" Version="6.2.1" />
    <PackageVersion Include="Microsoft.Playwright" Version="1.49.0" />
    <PackageVersion Include="Microsoft.Playwright.NUnit" Version="1.49.0" />
    <!-- Arch guard -->
    <PackageVersion Include="NetArchTest.Rules" Version="1.3.2" />
  </ItemGroup>
</Project>
```
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-04, D-05)
- .planning/research/STACK.md
- CLAUDE.md (Stack Constraints — FluentAssertions 7 pin)
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/Directory.Packages.props`
- `grep -Eq '<PackageVersion Include="FluentAssertions" Version="7\.' src/ApexNew/Directory.Packages.props`
- `grep -q 'ManagePackageVersionsCentrally>true' src/ApexNew/Directory.Packages.props`
- `grep -q 'Serilog' src/ApexNew/Directory.Packages.props`
- `grep -q 'Yarp.ReverseProxy' src/ApexNew/Directory.Packages.props`
- `grep -q 'NetArchTest.Rules' src/ApexNew/Directory.Packages.props`
- Banned packages absent: `! grep -qE 'NLog|Unity\.Container|EntityFramework"|Newtonsoft.Json|RabbitMQ\.Client|Microsoft\.AspNet\.|Microsoft\.Owin' src/ApexNew/Directory.Packages.props`
</acceptance_criteria>

### Task 4 — Author `.editorconfig` (root-level for new solution)

<action>
Create `src/ApexNew/.editorconfig` with .NET defaults: `root = true`, `indent_style = space`, `indent_size = 4` for `*.cs`, `end_of_line = lf`, `insert_final_newline = true`, `charset = utf-8-bom` disabled (utf-8), `csharp_new_line_before_open_brace = all`, `dotnet_sort_system_directives_first = true`, `dotnet_style_qualification_for_field = false:warning`, `dotnet_diagnostic.CA1848.severity = suggestion` (LoggerMessage — soften to allow warnings-as-errors build).
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (Claude's Discretion)
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/.editorconfig`
- `grep -q '^root = true' src/ApexNew/.editorconfig`
- `grep -q 'csharp_new_line_before_open_brace' src/ApexNew/.editorconfig`
</acceptance_criteria>

### Task 5 — Create four source projects and add to solution

<action>
From `src/ApexNew/`:
```
dotnet new classlib   -n Apex.Domain         -o Apex.Domain         -f net10.0
dotnet new classlib   -n Apex.Application    -o Apex.Application    -f net10.0
dotnet new classlib   -n Apex.Infrastructure -o Apex.Infrastructure -f net10.0
dotnet new webapi     -n Apex.Api            -o Apex.Api            -f net10.0 --use-minimal-apis false
```
Delete the default `Class1.cs` / `WeatherForecast*.cs` template files. In each `.csproj`, REMOVE any `<TargetFramework>` line (inherited from `Directory.Build.props`) and REMOVE any `<Nullable>` / `<ImplicitUsings>` lines.

Add project references:
```
dotnet add Apex.Application/Apex.Application.csproj      reference Apex.Domain/Apex.Domain.csproj
dotnet add Apex.Infrastructure/Apex.Infrastructure.csproj reference Apex.Application/Apex.Application.csproj Apex.Domain/Apex.Domain.csproj
dotnet add Apex.Api/Apex.Api.csproj                       reference Apex.Application/Apex.Application.csproj Apex.Infrastructure/Apex.Infrastructure.csproj
```
Add package refs (Central Package Management → no `Version=` attribute):
- `Apex.Infrastructure`: `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.Extensions.Options`, `Microsoft.Extensions.Options.DataAnnotations`, `Azure.Identity`, `Azure.Extensions.AspNetCore.Configuration.Secrets`
- `Apex.Api`: `Serilog.AspNetCore`, `Serilog.Sinks.Console`, `Serilog.Settings.Configuration`, `Microsoft.AspNetCore.OpenApi`, `Microsoft.Extensions.Options.DataAnnotations`

Add each project to the solution:
```
dotnet sln Apex.sln add Apex.Domain/Apex.Domain.csproj Apex.Application/Apex.Application.csproj Apex.Infrastructure/Apex.Infrastructure.csproj Apex.Api/Apex.Api.csproj
```
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-02, D-05 layer direction)
- .planning/research/ARCHITECTURE.md
</read_first>
<acceptance_criteria>
- All four `.csproj` files exist: `test -f src/ApexNew/Apex.{Domain,Application,Infrastructure,Api}/Apex.{Domain,Application,Infrastructure,Api}.csproj`
- `dotnet sln src/ApexNew/Apex.sln list` includes all four projects
- `Apex.Domain.csproj` has NO `<ProjectReference` element (grep exits 1)
- `grep -q 'Apex.Domain.csproj' src/ApexNew/Apex.Application/Apex.Application.csproj`
- `Apex.Api/Apex.Api.csproj` does NOT reference `Apex.Domain.csproj` directly (must go through Application) — `! grep -q 'Apex.Domain.csproj' src/ApexNew/Apex.Api/Apex.Api.csproj`
- No `<TargetFramework>` element in any project `.csproj` (inherited)
- No `Version=` attributes on `<PackageReference>` in any `.csproj` under `src/ApexNew/`
</acceptance_criteria>

### Task 6 — Create three unit-test projects (mirror source 1:1)

<action>
From `src/ApexNew/`:
```
mkdir -p tests
dotnet new xunit -n Apex.Domain.Tests         -o tests/Apex.Domain.Tests         -f net10.0
dotnet new xunit -n Apex.Application.Tests    -o tests/Apex.Application.Tests    -f net10.0
dotnet new xunit -n Apex.Infrastructure.Tests -o tests/Apex.Infrastructure.Tests -f net10.0
```
For each test project:
- Add `<IsPackable>false</IsPackable>` and `<IsTestProject>true</IsTestProject>` to `.csproj`.
- Add package refs (no Version=): `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `Moq`, `FluentAssertions`, `coverlet.collector`.
- Add project reference to the corresponding source project.
- Add all three to solution: `dotnet sln Apex.sln add tests/Apex.Domain.Tests/Apex.Domain.Tests.csproj tests/Apex.Application.Tests/Apex.Application.Tests.csproj tests/Apex.Infrastructure.Tests/Apex.Infrastructure.Tests.csproj`.
- Replace default `UnitTest1.cs` in EACH test project with a real smoke test that anchors to the layer's `AssemblyMarker` (created in plan 01-02 Task 3). Placeholder `true.Should().BeTrue()` bodies are BANNED (CLAUDE.md §Testing) — plan 01-02 adds a CI grep gate that fails the build if reintroduced. Example for `Apex.Domain.Tests/SmokeTests.cs`:
  ```csharp
  using FluentAssertions;
  using Xunit;

  namespace Apex.Domain.Tests;

  public class SmokeTests
  {
      [Fact]
      public void AssemblyMarker_IsInDomainAssembly()
      {
          typeof(Apex.Domain.AssemblyMarker).Assembly.GetName().Name
              .Should().Be("Apex.Domain");
      }
  }
  ```
  Repeat for `Apex.Application.Tests` (anchored to `Apex.Application.AssemblyMarker`, assembly name `Apex.Application`) and `Apex.Infrastructure.Tests` (anchored to `Apex.Infrastructure.AssemblyMarker`, assembly name `Apex.Infrastructure`). Note: because plan 01-02 (which creates the AssemblyMarker types) is now wave 2 depending on this plan, seed the SmokeTests.cs source files but expect them to compile only after 01-02 completes — 01-01's `dotnet test` acceptance below uses `--filter "FullyQualifiedName!~SmokeTests"` OR the seed placeholder classes may reference `typeof(object)` locally until 01-02 lands; the executor picks. Simpler alternative: add a local `internal sealed class ProjectMarker {}` in each Tests project and assert against that until 01-02 rewrites the seeds to use the real markers.
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-03)
- CLAUDE.md (§Testing)
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/tests/Apex.Domain.Tests/Apex.Domain.Tests.csproj`
- `test -f src/ApexNew/tests/Apex.Application.Tests/Apex.Application.Tests.csproj`
- `test -f src/ApexNew/tests/Apex.Infrastructure.Tests/Apex.Infrastructure.Tests.csproj`
- Each test csproj: `grep -q 'FluentAssertions' <csproj>` AND `grep -q 'Moq' <csproj>`
- `grep -qr 'using FluentAssertions' src/ApexNew/tests/` returns matches in all three projects
- `dotnet test src/ApexNew/Apex.sln --no-restore -c Debug --logger "trx"` exits 0
- No placeholder `true.Should().BeTrue()` anywhere: `! grep -rn 'true\.Should()\.BeTrue()' src/ApexNew/tests/`
</acceptance_criteria>

### Task 7 — Configure Serilog + MEDI bootstrap in `Apex.Api/Program.cs`

<action>
Replace `Apex.Api/Program.cs` with a minimal Serilog + host bootstrap. Serilog self-log to `stderr` on startup (D-13). No business endpoints; just `/healthz` returning 200.
```csharp
using Serilog;
using Serilog.Debugging;

SelfLog.Enable(Console.Error);

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog((ctx, sp, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(sp)
        .Enrich.FromLogContext()
        .WriteTo.Console());

    var app = builder.Build();
    app.MapGet("/healthz", () => Results.Ok(new { status = "ok" }));
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Host terminated unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}

public partial class Program { }
```
Add `public partial class Program { }` at bottom so `WebApplicationFactory<Program>` in plan 01-05 works.
</action>
<read_first>
- Apex.Api/Program.cs (existing scaffold to overwrite)
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-13)
- .planning/research/STACK.md (Serilog)
</read_first>
<acceptance_criteria>
- `grep -q 'UseSerilog' src/ApexNew/Apex.Api/Program.cs`
- `grep -q 'SelfLog.Enable(Console.Error)' src/ApexNew/Apex.Api/Program.cs`
- `grep -q 'public partial class Program' src/ApexNew/Apex.Api/Program.cs`
- `grep -q 'MapGet("/healthz"' src/ApexNew/Apex.Api/Program.cs`
- No `using NLog` anywhere: `! grep -r 'using NLog' src/ApexNew/`
- No `Newtonsoft.Json`: `! grep -r 'using Newtonsoft.Json' src/ApexNew/`
</acceptance_criteria>

</tasks>

<verification>
Run from repo root:
```
dotnet restore src/ApexNew/Apex.sln
dotnet build src/ApexNew/Apex.sln -c Release --no-restore /warnaserror
dotnet test src/ApexNew/Apex.sln --no-build -c Release --logger trx
dotnet list src/ApexNew/Apex.sln package | grep -Ei 'NLog|Unity|Newtonsoft\.Json|RabbitMQ|Microsoft\.AspNet\.|Microsoft\.Owin|EntityFramework"' && exit 1 || true
```
All must exit 0 (except the banned-package grep, which must find NOTHING).
</verification>

<must_haves>
- src/ApexNew/Apex.sln builds cleanly with warnings-as-errors on macOS + Windows.
- Central Package Management enforced; NO `Version=` on `PackageReference` anywhere in the new solution.
- FluentAssertions is pinned at v7.x (v8 requires commercial license).
- Serilog is the only logging stack referenced; NLog is absent.
- MEDI is the DI container (via WebApplication host); Unity is absent.
- Layer direction ready for NetArchTest enforcement in plan 01-02: Domain has no ProjectReference; Api has no direct Domain reference.
</must_haves>
