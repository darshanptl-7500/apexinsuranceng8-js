---
plan: 02
phase: 01
title: NetArchTest architectural guardrails (D-05) — dependency direction + banned packages
wave: 2
depends_on: [01]
files_modified:
  - src/ApexNew/tests/Apex.Architecture.Tests/**
  - src/ApexNew/Apex.sln
autonomous: true
requirements: [FND-01]
must_haves:
  - "Dependency direction from D-05 encoded and enforced by failing xUnit tests"
  - "Banned packages (NLog, Unity, Newtonsoft.Json, EF6, Microsoft.AspNet.*, Microsoft.Owin.*, RabbitMQ.Client) fail the build if reintroduced"
  - "Controllers in Apex.Api may not reference Apex.Infrastructure types"
  - "EF Core namespaces not referenced from Apex.Domain or Apex.Application"
---

<objective>
Add a dedicated `Apex.Architecture.Tests` xUnit project that uses `NetArchTest.Rules` to encode every architectural constraint from D-05. These tests run in the standard `dotnet test` pipeline and therefore in the PR gate defined by plan 01-06, so any regression fails the build. This plan is scoped tightly to guardrails — no runtime code is added.
</objective>

<tasks>

### Task 1 — Create `Apex.Architecture.Tests` xUnit project

<action>
From `src/ApexNew/`:
```
dotnet new xunit -n Apex.Architecture.Tests -o tests/Apex.Architecture.Tests -f net10.0
dotnet sln Apex.sln add tests/Apex.Architecture.Tests/Apex.Architecture.Tests.csproj
```
Add package refs (no Version=, CPM): `NetArchTest.Rules`, `FluentAssertions`, `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `coverlet.collector`.
Add project references to all four source projects: `Apex.Domain`, `Apex.Application`, `Apex.Infrastructure`, `Apex.Api`.
Delete default `UnitTest1.cs`.
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-05)
- src/ApexNew/Directory.Packages.props (verify NetArchTest.Rules is present from plan 01-01)
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/tests/Apex.Architecture.Tests/Apex.Architecture.Tests.csproj`
- `grep -q 'NetArchTest.Rules' src/ApexNew/tests/Apex.Architecture.Tests/Apex.Architecture.Tests.csproj`
- csproj has ProjectReferences to all four source projects (grep for each `.csproj` name)
</acceptance_criteria>

### Task 2 — Encode D-05 layer direction rules

<action>
Create `src/ApexNew/tests/Apex.Architecture.Tests/LayerDependencyRules.cs`:
```csharp
using System.Reflection;
using FluentAssertions;
using NetArchTest.Rules;
using Xunit;

namespace Apex.Architecture.Tests;

public class LayerDependencyRules
{
    private static readonly Assembly Domain         = typeof(Apex.Domain.AssemblyMarker).Assembly;
    private static readonly Assembly Application    = typeof(Apex.Application.AssemblyMarker).Assembly;
    private static readonly Assembly Infrastructure = typeof(Apex.Infrastructure.AssemblyMarker).Assembly;
    private static readonly Assembly Api            = typeof(Apex.Api.AssemblyMarker).Assembly;

    [Fact]
    public void Domain_should_not_depend_on_Application_Infrastructure_or_Api()
    {
        var result = Types.InAssembly(Domain)
            .Should()
            .NotHaveDependencyOnAny("Apex.Application", "Apex.Infrastructure", "Apex.Api")
            .GetResult();
        result.IsSuccessful.Should().BeTrue(FailingTypes(result));
    }

    [Fact]
    public void Application_should_only_depend_on_Domain_among_solution_projects()
    {
        var result = Types.InAssembly(Application)
            .Should()
            .NotHaveDependencyOnAny("Apex.Infrastructure", "Apex.Api")
            .GetResult();
        result.IsSuccessful.Should().BeTrue(FailingTypes(result));
    }

    [Fact]
    public void Infrastructure_may_depend_on_Domain_and_Application_but_not_Api()
    {
        var result = Types.InAssembly(Infrastructure)
            .Should()
            .NotHaveDependencyOn("Apex.Api")
            .GetResult();
        result.IsSuccessful.Should().BeTrue(FailingTypes(result));
    }

    [Fact]
    public void Api_controllers_must_not_reference_Infrastructure_types_directly()
    {
        var result = Types.InAssembly(Api)
            .That().ResideInNamespace("Apex.Api.Controllers")
            .Should()
            .NotHaveDependencyOn("Apex.Infrastructure")
            .GetResult();
        result.IsSuccessful.Should().BeTrue(FailingTypes(result));
    }

    [Fact]
    public void Domain_must_not_reference_EntityFrameworkCore()
    {
        var result = Types.InAssembly(Domain)
            .Should()
            .NotHaveDependencyOn("Microsoft.EntityFrameworkCore")
            .GetResult();
        result.IsSuccessful.Should().BeTrue(FailingTypes(result));
    }

    [Fact]
    public void Application_must_not_reference_EntityFrameworkCore()
    {
        var result = Types.InAssembly(Application)
            .Should()
            .NotHaveDependencyOn("Microsoft.EntityFrameworkCore")
            .GetResult();
        result.IsSuccessful.Should().BeTrue(FailingTypes(result));
    }

    private static string FailingTypes(TestResult r) =>
        r.FailingTypes is null ? "" : string.Join(", ", System.Linq.Enumerable.Select(r.FailingTypes, t => t.FullName));
}
```
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-05)
- .planning/research/ARCHITECTURE.md
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/tests/Apex.Architecture.Tests/LayerDependencyRules.cs`
- `grep -q 'NotHaveDependencyOn("Apex.Infrastructure")' src/ApexNew/tests/Apex.Architecture.Tests/LayerDependencyRules.cs`
- `grep -q 'ResideInNamespace("Apex.Api.Controllers")' src/ApexNew/tests/Apex.Architecture.Tests/LayerDependencyRules.cs`
- `grep -q 'NotHaveDependencyOn("Microsoft.EntityFrameworkCore")' src/ApexNew/tests/Apex.Architecture.Tests/LayerDependencyRules.cs`
- `dotnet test src/ApexNew/tests/Apex.Architecture.Tests/Apex.Architecture.Tests.csproj -c Debug` exits 0
</acceptance_criteria>

### Task 3 — Add `AssemblyMarker` types to each source project (incl. Apex.Yarp)

<action>
Add a public sealed class `AssemblyMarker` in each source project (including `Apex.Yarp` from plan 01-03), in the project's root namespace, to give NetArchTest AND `WebApplicationFactory<T>` (plan 01-05) a stable typeof anchor.
- `src/ApexNew/Apex.Domain/AssemblyMarker.cs`: `namespace Apex.Domain; public sealed class AssemblyMarker { }`
- `src/ApexNew/Apex.Application/AssemblyMarker.cs`: `namespace Apex.Application; public sealed class AssemblyMarker { }`
- `src/ApexNew/Apex.Infrastructure/AssemblyMarker.cs`: `namespace Apex.Infrastructure; public sealed class AssemblyMarker { }`
- `src/ApexNew/Apex.Api/AssemblyMarker.cs`: `namespace Apex.Api; public sealed class AssemblyMarker { }`
- `src/ApexNew/Apex.Yarp/AssemblyMarker.cs`: `namespace Apex.Yarp; public sealed class AssemblyMarker { }` (required by plan 01-05 Task 3 `YarpSmokeTests`)
</action>
<read_first>
- src/ApexNew/Apex.Domain/Apex.Domain.csproj
- src/ApexNew/Apex.Yarp/Apex.Yarp.csproj (created in plan 01-03)
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/Apex.Domain/AssemblyMarker.cs`
- `test -f src/ApexNew/Apex.Application/AssemblyMarker.cs`
- `test -f src/ApexNew/Apex.Infrastructure/AssemblyMarker.cs`
- `test -f src/ApexNew/Apex.Api/AssemblyMarker.cs`
- `test -f src/ApexNew/Apex.Yarp/AssemblyMarker.cs`
- `grep -q 'namespace Apex.Yarp' src/ApexNew/Apex.Yarp/AssemblyMarker.cs`
</acceptance_criteria>

### Task 5 — Placeholder-assertion grep gate (CLAUDE.md §Testing)

<action>
Add a source-scan xUnit fact that fails if any test source file under `src/ApexNew/tests/` contains `true.Should().BeTrue()` or `expect(true).toBe(true)`. Create `src/ApexNew/tests/Apex.Architecture.Tests/NoPlaceholderAssertionsRule.cs`:
```csharp
using System.IO;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace Apex.Architecture.Tests;

public class NoPlaceholderAssertionsRule
{
    [Fact]
    public void No_test_source_may_contain_placeholder_assertions()
    {
        var root = FindSolutionRoot();
        var testsDir = Path.Combine(root, "tests");
        var offenders = Directory.EnumerateFiles(testsDir, "*.cs", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .Where(p => !p.EndsWith("NoPlaceholderAssertionsRule.cs"))
            .Where(p => {
                var c = File.ReadAllText(p);
                return c.Contains("true.Should().BeTrue()") || c.Contains("expect(true).toBe(true)");
            }).ToArray();
        offenders.Should().BeEmpty("placeholder assertions banned by CLAUDE.md §Testing");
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
- CLAUDE.md (§Testing — "Replace all placeholder specs")
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/tests/Apex.Architecture.Tests/NoPlaceholderAssertionsRule.cs`
- `grep -q 'true.Should().BeTrue()' src/ApexNew/tests/Apex.Architecture.Tests/NoPlaceholderAssertionsRule.cs`
- `dotnet test src/ApexNew/tests/Apex.Architecture.Tests/Apex.Architecture.Tests.csproj -c Debug` exits 0
</acceptance_criteria>

### Task 4 — Encode banned-package rules (source-scan test)

<action>
Create `src/ApexNew/tests/Apex.Architecture.Tests/BannedPackageRules.cs` that scans every `.csproj` under `src/ApexNew/` (excluding `tests/`) for banned PackageReferences. Uses reflection-free file scanning driven by the test host working dir (`AppContext.BaseDirectory` walked up to `src/ApexNew/`):
```csharp
using System.IO;
using FluentAssertions;
using Xunit;

namespace Apex.Architecture.Tests;

public class BannedPackageRules
{
    private static readonly string[] BannedTokens =
    {
        "NLog", "Unity.", "Unity\"", "Newtonsoft.Json", "EntityFramework\"",
        "Microsoft.AspNet.", "Microsoft.Owin", "RabbitMQ.Client"
    };

    [Fact]
    public void No_csproj_under_srcApexNew_may_reference_banned_packages()
    {
        var solutionRoot = FindSolutionRoot();
        var csprojFiles = Directory
            .EnumerateFiles(solutionRoot, "*.csproj", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}tests{Path.DirectorySeparatorChar}"))
            .ToArray();

        csprojFiles.Should().NotBeEmpty("expected source projects under {0}", solutionRoot);

        foreach (var proj in csprojFiles)
        {
            var content = File.ReadAllText(proj);
            foreach (var token in BannedTokens)
            {
                content.Should().NotContain(token,
                    $"banned package token '{token}' must not appear in {proj}");
            }
        }
    }

    private static string FindSolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Apex.sln")))
            dir = dir.Parent;
        dir.Should().NotBeNull("Apex.sln not found walking up from test bin dir");
        return dir!.FullName;
    }
}
```
</action>
<read_first>
- CLAUDE.md (§Stack Constraints — Never re-introduce list)
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-05)
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/tests/Apex.Architecture.Tests/BannedPackageRules.cs`
- `grep -q 'RabbitMQ.Client' src/ApexNew/tests/Apex.Architecture.Tests/BannedPackageRules.cs`
- `grep -q 'Microsoft.Owin' src/ApexNew/tests/Apex.Architecture.Tests/BannedPackageRules.cs`
- `grep -q 'NLog' src/ApexNew/tests/Apex.Architecture.Tests/BannedPackageRules.cs`
- Test passes: `dotnet test src/ApexNew/tests/Apex.Architecture.Tests/Apex.Architecture.Tests.csproj -c Debug` exits 0
</acceptance_criteria>

</tasks>

<verification>
```
dotnet build src/ApexNew/Apex.sln -c Release --no-restore /warnaserror
dotnet test src/ApexNew/tests/Apex.Architecture.Tests/Apex.Architecture.Tests.csproj -c Release --logger trx
# Sanity: verify the tests actually fire by temporarily injecting a banned reference and expecting failure — manual smoke, not part of CI.
```
</verification>

<must_haves>
- All D-05 rules encoded as xUnit facts and passing on green baseline.
- Any future PR that reintroduces a banned package or violates dependency direction fails `dotnet test` and therefore the PR pipeline (plan 01-06).
</must_haves>
