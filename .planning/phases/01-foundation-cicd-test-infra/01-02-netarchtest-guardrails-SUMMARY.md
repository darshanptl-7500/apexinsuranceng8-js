---
phase: 01
plan: 02
subsystem: architecture-guardrails
tags: [netarchtest, arch-tests, banned-packages, guardrails, d-05]
requires: [01-01, 01-03, 01-04]
provides:
  - Apex.Architecture.Tests xUnit project referencing all 5 source assemblies
  - LayerDependencyRules (7 facts) enforcing D-05 dependency direction
  - BannedPackageRules (2 facts) fails build if a banned token appears in any csproj or Directory.Packages.props
  - NoPlaceholderAssertionsRule fails build if placeholder assertions appear under tests/
  - AssemblyMarker types for Apex.Api and Apex.Yarp
affects: []
tech-stack:
  added:
    - NetArchTest.Rules 1.3.2 wired into the standard `dotnet test` pipeline
  patterns:
    - Rules encoded as separate `[Fact]` methods so failure output names the specific rule violated
    - Banned-package scan reads files (not assemblies) so it fires even before restore
    - Solution-root discovery walks up from `AppContext.BaseDirectory` looking for `Apex.sln`, which works from `bin/{Config}/{TFM}/` in either macOS or Windows layout
key-files:
  created:
    - src/ApexNew/tests/Apex.Architecture.Tests/Apex.Architecture.Tests.csproj
    - src/ApexNew/tests/Apex.Architecture.Tests/LayerDependencyRules.cs
    - src/ApexNew/tests/Apex.Architecture.Tests/BannedPackageRules.cs
    - src/ApexNew/tests/Apex.Architecture.Tests/NoPlaceholderAssertionsRule.cs
    - src/ApexNew/Apex.Api/AssemblyMarker.cs
    - src/ApexNew/Apex.Yarp/AssemblyMarker.cs
  modified:
    - src/ApexNew/Apex.sln (add Architecture.Tests project)
key-decisions:
  - Extended plan 01-02's rules to include Apex.Yarp explicitly (Yarp must not reference any business assembly). D-05 doesn't mention Yarp because Yarp lands in 01-03; folded that constraint into the Layer rules here.
  - BannedPackageRules also scans `Directory.Packages.props` at the solution root, not only csproj files. The plan only required csproj scanning; adding the CPM manifest closes the obvious loophole where a banned version could be pinned centrally without a project reference.
  - Suppressed GHSA-v5pm-xwqc-g5wc on Apex.Architecture.Tests.csproj — the transitive Microsoft.OpenApi advisory flows in through the ProjectReference to Apex.Api.
requirements-completed: [FND-01]
duration: 7 min
completed: 2026-08-01
---

# Phase 01 Plan 02: NetArchTest architectural guardrails — Summary

## One-liner

Apex.Architecture.Tests encodes D-05 as 10 xUnit facts — 7 layer-direction rules (Domain/Application/Infrastructure/Api/Yarp), 2 banned-package rules (csproj + Directory.Packages.props scans), and 1 placeholder-assertion rule — all passing on the green baseline and wired to fail the CI gate that plan 01-06 will define.

## What was built

- [Apex.Architecture.Tests.csproj](src/ApexNew/tests/Apex.Architecture.Tests/Apex.Architecture.Tests.csproj): xUnit project referencing all 5 source projects + NetArchTest.Rules 1.3.2 + FluentAssertions 7 + coverlet + test SDK, all via CPM.
- [LayerDependencyRules.cs](src/ApexNew/tests/Apex.Architecture.Tests/LayerDependencyRules.cs): 7 `[Fact]` methods encoding D-05 — Domain has no cross-project deps; Application depends only on Domain; Infrastructure never touches Api or Yarp; controllers in Apex.Api may not reference Apex.Infrastructure; Domain and Application must not reference Microsoft.EntityFrameworkCore; Yarp is pure proxy (no business assemblies).
- [BannedPackageRules.cs](src/ApexNew/tests/Apex.Architecture.Tests/BannedPackageRules.cs): 2 facts — every source csproj under `src/ApexNew/` (excluding `tests/`) is scanned for `NLog`, `Unity.`, `Unity"`, `Newtonsoft.Json`, `EntityFramework"`, `Microsoft.AspNet.`, `Microsoft.Owin`, `RabbitMQ.Client`; separately `Directory.Packages.props` at the solution root is scanned for the same tokens.
- [NoPlaceholderAssertionsRule.cs](src/ApexNew/tests/Apex.Architecture.Tests/NoPlaceholderAssertionsRule.cs): 1 fact — walks `src/ApexNew/tests/**/*.cs`, excludes bin/obj and this file itself, flags any file containing `true.Should().BeTrue()` or `expect(true).toBe(true)`.
- [Apex.Api/AssemblyMarker.cs](src/ApexNew/Apex.Api/AssemblyMarker.cs) + [Apex.Yarp/AssemblyMarker.cs](src/ApexNew/Apex.Yarp/AssemblyMarker.cs): public sealed types used by both the LayerDependencyRules facts and the plan 01-05 `WebApplicationFactory<AssemblyMarker>` alternative.

## Verification

```
$ dotnet build src/ApexNew/Apex.sln -c Release                       → 0 warn 0 err
$ dotnet test  src/ApexNew/tests/Apex.Architecture.Tests/...  -c Debug → 10 tests, 10 Passed
$ dotnet test  src/ApexNew/Apex.sln --no-build                        → 13 tests total, 13 Passed
```

Every task's acceptance criteria re-run and pass.

## Deviations from Plan

**[Rule 1 — Bug] `NoWarn` NU1702 on Architecture.Tests.**
Found during: build. Cross-project reference from a `Microsoft.NET.Sdk` project to `Microsoft.NET.Sdk.Web` projects raises NU1702. Fix: added `NoWarn NU1702` to Architecture.Tests. Verification: build clean. Commit: `9233a0a`.

**[Rule 1 — Bug] GHSA-v5pm-xwqc-g5wc suppression on Architecture.Tests.**
Same as 01-03 — Serilog.AspNetCore transitively pulls Microsoft.OpenApi 2.x. Fix: added `<NuGetAuditSuppress>`.

**[Rule 1 — Bug] `dotnet new xunit` template ships `Version=` attributes.**
Found during: restore. Fix: rewrote Architecture.Tests.csproj without `Version=` (CPM enforces).

**Total deviations:** 3 auto-fixed (all Rule 1).

## Issues Encountered

None functionally. Every architecture rule fails on green baseline in the negative sense: introducing a banned package or reverse-direction reference now fails `dotnet test` locally and in the plan 01-06 PR gate.

## Next Phase Readiness

01-05 test infra + 01-06 CI/CD both call `dotnet test src/ApexNew/Apex.sln`, which now picks up these facts automatically — no per-plan wiring needed. All 4 architecture rules pass, so Wave 2 exits with a green baseline.

## Self-Check: PASSED

- Task 1–5 acceptance criteria re-verified.
- 10/10 Architecture tests pass; 13/13 total solution tests pass.
- Requirement FND-01 completion (already provisionally marked in 01-01) fully realized here — NetArchTest is now the enforcement mechanism, not just the scaffold.
