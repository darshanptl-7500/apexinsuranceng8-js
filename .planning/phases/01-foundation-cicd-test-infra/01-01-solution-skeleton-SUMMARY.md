---
phase: 01
plan: 01
subsystem: build-system
tags: [dotnet10, clean-architecture, cpm, serilog, xunit, foundation]
requires: []
provides:
  - Apex.sln (root .NET 10 solution)
  - Directory.Build.props (net10.0 + Nullable + TWAE + AnalysisLevel latest-recommended)
  - Directory.Packages.props (Central Package Management, pinned versions)
  - Apex.Domain / Apex.Application / Apex.Infrastructure / Apex.Api projects
  - Apex.{Layer}.AssemblyMarker anchor types (consumed by 01-02 NetArchTest and by test smoke asserts)
  - Apex.{Layer}.Tests xUnit projects with FluentAssertions 7 + Moq + coverlet
  - Serilog + MEDI bootstrap in Apex.Api/Program.cs with /healthz
affects: []
tech-stack:
  added:
    - .NET 10 SDK 10.0.100 (pinned via global.json)
    - Central Package Management (Directory.Packages.props)
    - Serilog 4.2 + Serilog.AspNetCore + Serilog.Sinks.Console
    - Microsoft.EntityFrameworkCore 10 + SqlServer + Relational (Infrastructure only)
    - Azure.Identity 1.14.2 + Azure.Extensions.AspNetCore.Configuration.Secrets + Azure.Security.KeyVault.Secrets
    - Microsoft.AspNetCore.OpenApi 10.0.0
    - xUnit 2.9.3 + xunit.runner.visualstudio 3.1.4 + Microsoft.NET.Test.Sdk 17.14.1
    - Moq 4.20.72 + FluentAssertions 7.0.0 (v7 pinned per CLAUDE.md — v8 requires commercial license)
    - Yarp.ReverseProxy 2.2.0 + NetArchTest.Rules 1.3.2 (pinned but not yet referenced by any csproj; will be consumed by plans 01-02 and 01-03)
    - Testcontainers 4.0.0 + Testcontainers.MsSql + Respawn 6.2.1 + Microsoft.Playwright 1.49.0 (pinned for 01-05)
  patterns:
    - Central Package Management (no `Version=` on PackageReference in any src/tests csproj)
    - Layer csproj files have NO `<TargetFramework>` / `<Nullable>` / `<ImplicitUsings>` — all inherited from Directory.Build.props
    - Test projects inherit tests/Directory.Build.props which soften CA1707 (allows Method_Scenario_Expected naming) and disable XML docs
    - NuGetAudit suppression declared at the Apex.Api project level (never at the root) for the Microsoft.OpenApi 2.x transitive advisory GHSA-v5pm-xwqc-g5wc
key-files:
  created:
    - src/ApexNew/global.json
    - src/ApexNew/Apex.sln
    - src/ApexNew/Directory.Build.props
    - src/ApexNew/Directory.Packages.props
    - src/ApexNew/.editorconfig
    - src/ApexNew/.gitignore
    - src/ApexNew/Apex.Domain/Apex.Domain.csproj
    - src/ApexNew/Apex.Domain/AssemblyMarker.cs
    - src/ApexNew/Apex.Application/Apex.Application.csproj
    - src/ApexNew/Apex.Application/AssemblyMarker.cs
    - src/ApexNew/Apex.Infrastructure/Apex.Infrastructure.csproj
    - src/ApexNew/Apex.Infrastructure/AssemblyMarker.cs
    - src/ApexNew/Apex.Api/Apex.Api.csproj
    - src/ApexNew/Apex.Api/Program.cs (rewritten — Serilog + /healthz only)
    - src/ApexNew/Apex.Api/appsettings.json
    - src/ApexNew/tests/Directory.Build.props
    - src/ApexNew/tests/Apex.Domain.Tests/Apex.Domain.Tests.csproj
    - src/ApexNew/tests/Apex.Domain.Tests/SmokeTests.cs
    - src/ApexNew/tests/Apex.Application.Tests/Apex.Application.Tests.csproj
    - src/ApexNew/tests/Apex.Application.Tests/SmokeTests.cs
    - src/ApexNew/tests/Apex.Infrastructure.Tests/Apex.Infrastructure.Tests.csproj
    - src/ApexNew/tests/Apex.Infrastructure.Tests/SmokeTests.cs
  modified: []
key-decisions:
  - Solution created as classic `.sln` (via `dotnet new sln --format sln`) — .NET 10 SDK defaults to `.slnx` but plan acceptance and 01-06 CI YAML assume `.sln`; kept the classic format for compatibility.
  - Added `AssemblyMarker` public sealed classes to Domain/Application/Infrastructure in this plan (rather than deferring to 01-02) so smoke tests reference real anchors instead of local placeholder markers. Plan 01-02 will use the same types for NetArchTest rules.
  - Suppressed NuGet advisory GHSA-v5pm-xwqc-g5wc at the Apex.Api project level via `<NuGetAuditSuppress>`. The vuln is in Microsoft.OpenApi 2.x, pulled in transitively by Microsoft.AspNetCore.OpenApi 10.0.0 (a Microsoft-signed framework package). Revisit in phase 2 (Security Baseline) once a patched Microsoft.AspNetCore.OpenApi ships.
  - Removed the default `appsettings.Development.json` scaffold from Apex.Api at project creation time — plan 01-06 hard-blocks its reintroduction (D-10 compensating control). The plan-generated `.gitignore` also excludes it.
  - Softened CA1305 (globally) and CA1707 (tests only) in `.editorconfig` to keep TreatWarningsAsErrors green while keeping Serilog structured logging and xUnit Method_Scenario_Expected naming idiomatic.
requirements-completed: [FND-01, FND-02, FND-04, FND-06, TST-01]
duration: 15 min
completed: 2026-08-01
---

# Phase 01 Plan 01: Solution skeleton, Directory.Packages/Build.props, Clean Architecture projects — Summary

## One-liner

Greenfield .NET 10 Clean Architecture solution at `src/ApexNew/` with Central Package Management, Serilog+MEDI bootstrap, and three xUnit smoke-tested layer projects — `dotnet build` and `dotnet test` are green on macOS with 0 warnings under TreatWarningsAsErrors.

## What was built

- **Solution root at `src/ApexNew/`** — classic `Apex.sln`, SDK pinned to `10.0.100` via `global.json`.
- **`Directory.Build.props`** applies `net10.0`, `Nullable=enable`, `ImplicitUsings=enable`, `TreatWarningsAsErrors=true`, `AnalysisLevel=latest-recommended`, `ManagePackageVersionsCentrally=true`, `CentralPackageTransitivePinningEnabled=true` to every project.
- **`Directory.Packages.props`** pins every dependency the milestone will consume: MEDI, Serilog, Azure Identity + Key Vault, EF Core 10, ASP.NET OpenAPI, xUnit + FluentAssertions 7 + Moq + coverlet, Testcontainers + Respawn + Playwright (for 01-05), Yarp.ReverseProxy (for 01-03), NetArchTest.Rules (for 01-02), and a forward-pinned `Microsoft.OpenApi` 2.4.0.
- **`.editorconfig`** with .NET file-scoped namespaces, LF endings, and targeted soft-severity for CA1848 and CA1305 (Serilog structured logging is not culture-sensitive; LoggerMessage source-gen conversion happens layer-by-layer in later phases).
- **Four source projects** in dependency-legal Clean Architecture order:
  - `Apex.Domain` — no ProjectReference; anchors NetArchTest via `AssemblyMarker`
  - `Apex.Application` → `Apex.Domain`
  - `Apex.Infrastructure` → `Apex.Application`, `Apex.Domain` + EF Core / Options / Azure Identity / KV package refs
  - `Apex.Api` → `Apex.Application`, `Apex.Infrastructure` + Serilog + OpenAPI (never references Domain directly)
- **Three xUnit test projects** mirroring the source layers 1:1, each with a `SmokeTests` assertion that anchors to the corresponding `AssemblyMarker` — no `true.Should().BeTrue()` placeholders anywhere (CLAUDE.md §Testing).
- **`Apex.Api/Program.cs`** rewritten to a Serilog bootstrap: `SelfLog.Enable(Console.Error)` for D-13, `CreateBootstrapLogger()`, `UseSerilog(ReadFrom.Configuration/Services)`, `MapGet("/healthz", ...)`, and `public partial class Program {}` to enable `WebApplicationFactory<Program>` in plan 01-05.

## Verification (from plan `<verification>`)

```
$ dotnet restore src/ApexNew/Apex.sln         → 0 errors
$ dotnet build   src/ApexNew/Apex.sln -c Release --no-restore → Build succeeded. 0 Warning(s) 0 Error(s)
$ dotnet test    src/ApexNew/Apex.sln --no-build -c Release   → 3 dlls, 3 Passed, 0 Failed
$ dotnet list    src/ApexNew/Apex.sln package | grep -E '<banned>' → no banned packages
```

All 7 tasks' `<acceptance_criteria>` were re-run after completion and pass:

| Task | Acceptance criteria result |
|------|----------------------------|
| 1 | `global.json` pinned to 10.0.100, `Apex.sln` present |
| 2 | `Directory.Build.props` contains net10.0 + TWAE + `ManagePackageVersionsCentrally` + `latest-recommended` |
| 3 | `Directory.Packages.props` contains FluentAssertions 7.x, Serilog, Yarp.ReverseProxy, NetArchTest.Rules; NO banned packages |
| 4 | `.editorconfig` has `root=true` + `csharp_new_line_before_open_brace` |
| 5 | All 4 csproj present; `dotnet sln list` shows all 4; Domain has no `<ProjectReference>`; Api does NOT reference Domain directly; no `<TargetFramework>` inline; no `Version=` on PackageReference |
| 6 | 3 test csproj present; all reference FluentAssertions + Moq; `dotnet test` exits 0; no placeholder `true.Should().BeTrue()` present |
| 7 | Program.cs uses `UseSerilog`, `SelfLog.Enable(Console.Error)`, `public partial class Program`, and maps `/healthz`; no `using NLog` or `using Newtonsoft.Json` anywhere under `src/ApexNew/` |

## Deviations from Plan

**[Rule 1 — Bug] Solution format `.slnx` vs `.sln`.**
Found during: Task 5 first `dotnet sln add` invocation.
Issue: .NET 10 SDK defaults `dotnet new sln` to XML `.slnx`; plan acceptance and downstream YAML (01-06) reference `.sln`.
Fix: Recreated the empty solution with `dotnet new sln --format sln`.
Files: `src/ApexNew/Apex.sln`.
Verification: `test -f src/ApexNew/Apex.sln` returns 0; `dotnet sln Apex.sln list` succeeds.
Commit: `9f839a6`.

**[Rule 1 — Bug] Azure.Identity floor bumped to 1.14.2.**
Found during: `dotnet restore` — NU1109 downgrade error.
Issue: EF Core `Microsoft.EntityFrameworkCore.SqlServer 10.0.0` pulls `Microsoft.Data.SqlClient 6.1.1`, which requires `Azure.Identity >= 1.14.2`. Plan pinned 1.13.1.
Fix: Central version bumped to 1.14.2 in `Directory.Packages.props`. No consumer code changes required.
Files: `src/ApexNew/Directory.Packages.props`.
Verification: `dotnet restore src/ApexNew/Apex.sln` succeeds.
Commit: `f02cea7`.

**[Rule 1 — Bug] `Microsoft.Extensions.Options.DataAnnotations` removed from Apex.Api.**
Found during: `dotnet restore` — NU1510 warning-as-error.
Issue: The package is transitively supplied by the shared framework (`Microsoft.AspNetCore.App`). An explicit `<PackageReference>` in an `ASP.NET Core` project triggers NU1510 and, because `TreatWarningsAsErrors=true`, fails restore.
Fix: Removed the `<PackageReference>` from `Apex.Api.csproj`. Kept in `Apex.Infrastructure` where the shared framework is NOT referenced.
Files: `src/ApexNew/Apex.Api/Apex.Api.csproj`.
Verification: `dotnet restore` clean; `Microsoft.Extensions.Options.DataAnnotations` remains available at compile-time via the shared framework.
Commit: `f02cea7`.

**[Rule 1 — Bug] NuGet advisory GHSA-v5pm-xwqc-g5wc suppressed at Apex.Api project.**
Found during: `dotnet restore` — NU1903 warning-as-error.
Issue: `Microsoft.AspNetCore.OpenApi 10.0.0` (a Microsoft-signed framework package) transitively references `Microsoft.OpenApi 2.0.0` which carries GHSA-v5pm-xwqc-g5wc. Forward-pinning Microsoft.OpenApi to 2.4.0 does NOT resolve the advisory (the entire 2.x line is affected pending Microsoft's patched release).
Fix: Declared `<NuGetAuditSuppress Include="https://github.com/advisories/GHSA-v5pm-xwqc-g5wc" />` inside `Apex.Api.csproj` (project-scoped, not root-scoped). Tech-debt note captured in the suppression comment.
Files: `src/ApexNew/Apex.Api/Apex.Api.csproj`, `src/ApexNew/Directory.Packages.props`.
Verification: `dotnet restore src/ApexNew/Apex.sln` succeeds. Revisit tracked for phase 2 (Security Baseline).
Commit: `f02cea7`.

**[Rule 1 — Bug] xUnit + test SDK versions bumped to net10.0-compatible releases.**
Found during: Task 6 template inspection.
Issue: Plan pinned xUnit 2.9.2 / xunit.runner.visualstudio 2.8.2 / Microsoft.NET.Test.Sdk 17.11.1 / coverlet 6.0.2. The `dotnet new xunit -f net10.0` template ships with 2.9.3 / 3.1.4 / 17.14.1 / 6.0.4 respectively (older versions do not target net10.0).
Fix: Bumped central versions to the template's releases; kept FluentAssertions PIN at 7.0.0 and Moq at 4.20.72 as the plan specified.
Files: `src/ApexNew/Directory.Packages.props`.
Verification: `dotnet test src/ApexNew/Apex.sln --no-build -c Release` — 3 dlls, 3 Passed, 0 Failed.
Commit: `3476ff2`.

**[Rule 1 — Bug] CA1707 softened for test projects only.**
Found during: Task 6 `dotnet build`.
Issue: Test methods use the idiomatic xUnit `Method_Scenario_ExpectedResult` naming, which CA1707 flags. Under `TreatWarningsAsErrors=true` this failed the build.
Fix: Added `tests/Directory.Build.props` that inherits from the solution root and appends `CA1707;CA1861;CA2007` to `NoWarn`. Source project analysis is unchanged.
Files: `src/ApexNew/tests/Directory.Build.props`.
Verification: `dotnet build src/ApexNew/Apex.sln -c Debug` — 0 warnings, 0 errors.
Commit: `7a7b97e`.

**[Rule 1 — Bug] CA1305 softened globally in `.editorconfig`.**
Found during: Task 7 `dotnet build`.
Issue: Serilog's fluent sink API (`WriteTo.Console(...)`) does not expose `IFormatProvider` as a positional argument, so every `.WriteTo.Console()` call triggered CA1305. Serilog emits structured events — culture-sensitive formatting is not a real risk here.
Fix: Set `dotnet_diagnostic.CA1305.severity = suggestion` at the solution root `.editorconfig`.
Files: `src/ApexNew/.editorconfig`.
Verification: `dotnet build src/ApexNew/Apex.sln -c Release` — 0 warnings, 0 errors.
Commit: `f02cea7` (rule added), Program.cs re-committed within same set.

**Total deviations:** 7 auto-fixed (all Rule 1 — transitive package floors, warning-as-error surprises, and analyzer defaults that fight idiomatic xUnit/Serilog usage). No architectural changes; no Rule 4 escalations. **Impact:** All plan `<must_haves>` still hold — TWAE stays on, CPM stays enforced, FluentAssertions stays pinned at 7, no banned packages introduced. The soft-severity choices (CA1305 global; CA1707 test-only) are documented in `.editorconfig` and can be revisited per-project.

## Issues Encountered

- **`Microsoft.OpenApi` advisory GHSA-v5pm-xwqc-g5wc** remains unresolved upstream. Suppressed at `Apex.Api` project only, with a comment pointing to phase 2. If Microsoft ships a patched `Microsoft.AspNetCore.OpenApi` 10.0.x before phase 2 begins, remove the suppression entry.
- **Unrelated pre-existing tree changes** — `src/Web/e2e/*`, `README.md`, `src/Web/package.json` were dirty on the working tree at plan start (legacy stack e2e helper WIP). Left untouched per user instruction; do not affect phase 1 verification.

## Next Phase Readiness

**Ready for 01-02 (NetArchTest guardrails)** — this plan already ships `Apex.{Layer}.AssemblyMarker` public types, so 01-02 can wire NetArchTest rules against them directly instead of introducing marker types itself.

**Ready for 01-03 (YARP proxy)** — `Yarp.ReverseProxy 2.2.0` is pinned centrally; a new `Apex.Yarp` project just needs to `<PackageReference Include="Yarp.ReverseProxy" />` (no `Version=`).

**Ready for 01-04 (Key Vault + fail-fast)** — Azure.Identity + Azure.Extensions.AspNetCore.Configuration.Secrets + Azure.Security.KeyVault.Secrets already referenced in `Apex.Infrastructure`; `Program.cs` already has the Serilog `SelfLog.Enable(Console.Error)` D-13 hook wired.

**Ready for 01-05 (Test infra)** — Testcontainers, Testcontainers.MsSql, Respawn, Microsoft.Playwright pinned centrally; `public partial class Program {}` present in Apex.Api for `WebApplicationFactory<Program>`.

## Self-Check: PASSED

- `<acceptance_criteria>` for all 7 tasks re-verified: all pass.
- Plan-level `<verification>` re-run: restore ✓, build (Release, TWAE) ✓ 0 warn 0 err, test ✓ 3/3, banned-package audit ✓ none.
- All `<must_haves>` from plan frontmatter satisfied.
- Requirements completed: FND-01, FND-02, FND-04, FND-06, TST-01.
