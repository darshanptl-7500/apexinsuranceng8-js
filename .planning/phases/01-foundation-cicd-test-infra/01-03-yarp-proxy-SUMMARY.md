---
phase: 01
plan: 03
subsystem: yarp-proxy
tags: [yarp, reverse-proxy, correlation, healthz, keyvault]
requires: [01-01]
provides:
  - Apex.Yarp ASP.NET Core Linux host on net10.0
  - 14 domain routes + /* catchall (D-08), all clusters pointing at `legacy`
  - X-Correlation-Id inject/forward request transform (D-09)
  - Active /healthz + passive TransportFailureRate probes on the legacy cluster
  - Key Vault-aware bootstrap (DefaultAzureCredential when KeyVault:Uri is set)
  - appsettings.Development.template.json committed; .Development.json gitignored (D-10)
affects: []
tech-stack:
  added:
    - Yarp.ReverseProxy 2.2.0 wired via LoadFromConfig + AddTransforms
    - Serilog + AppKeyVault plumbing shared with Apex.Api pattern
  patterns:
    - Single `legacy` cluster on day one; future phases change ONLY a Destinations.Address, never a route shape
    - RequestHeaderOriginalHost transform on every route
    - X-Correlation-Id forwarded when present; injected from Activity.Current?.TraceId (fallback GUID) when absent — response echoes it back so upstream logs and legacy logs share a key
key-files:
  created:
    - src/ApexNew/Apex.Yarp/Apex.Yarp.csproj
    - src/ApexNew/Apex.Yarp/Program.cs
    - src/ApexNew/Apex.Yarp/appsettings.json
    - src/ApexNew/Apex.Yarp/appsettings.Development.template.json
  modified:
    - src/ApexNew/Apex.sln (add project)
    - src/ApexNew/.gitignore (broaden **/appsettings.Development.json + template allow-list)
key-decisions:
  - Applied the same `<NuGetAuditSuppress>` for GHSA-v5pm-xwqc-g5wc on Apex.Yarp because the Serilog.AspNetCore package pulls the same transitive Microsoft.OpenApi.
  - `AddRequestTransform` returns `ValueTask` and requires `using Yarp.ReverseProxy.Transforms;` AND `using Yarp.ReverseProxy.Transforms.Builder;` — the plan snippet's `async transform => { ... await Task.CompletedTask; }` shape triggers CA1998 and CA1854; rewrote the closure as sync `TryGetValue` returning `ValueTask.CompletedTask`. Behavior unchanged; TWAE stays green.
  - Solution `.gitignore` widened from `appsettings.Development.json / appsettings.*.Development.json` to `**/appsettings.Development.json` with `!**/appsettings.Development.template.json` explicit allow — the plan's Task 4 needs both patterns.
requirements-completed: [FND-09]
duration: 8 min
completed: 2026-08-01
---

# Phase 01 Plan 03: Apex.Yarp reverse proxy — Summary

## One-liner

Apex.Yarp ASP.NET Core host with a 15-entry D-08 route table (14 domains + catchall) all pointing at a single `legacy` cluster, plus D-09 header pass-through, X-Correlation-Id inject/forward, and active/passive health probes — every future phase's cutover is a one-line Destinations.Address swap.

## What was built

- `Apex.Yarp` project ([Apex.Yarp.csproj](src/ApexNew/Apex.Yarp/Apex.Yarp.csproj)) as an ASP.NET Core Linux host, TargetFramework/Nullable/ImplicitUsings all inherited from `Directory.Build.props`.
- Program.cs ([Apex.Yarp/Program.cs](src/ApexNew/Apex.Yarp/Program.cs)): Serilog `SelfLog.Enable(Console.Error)` bootstrap (D-13), optional Key Vault source when `KeyVault:Uri` is non-empty (D-12), `AddReverseProxy().LoadFromConfig(...)`, `AddTransforms` request transform that injects or forwards `X-Correlation-Id` (D-09), `MapGet("/healthz", ...)`, `MapReverseProxy()`, `public partial class Program {}` for `WebApplicationFactory<T>` use in plan 01-05.
- appsettings.json: 15-route table (auth, policies, customers, brokers, quotes, submissions, documents, notifications, users, reports, billing, claims, workflow, underwriting, catchall), every route → cluster `legacy` with `RequestHeaderOriginalHost: "true"` transform. Cluster has active `/healthz` (15s interval / 5s timeout / ConsecutiveFailures) + passive `TransportFailureRate` (1-minute reactivation), `PowerOfTwoChoices` load balancing, 60s ActivityTimeout, and a `legacy-primary` destination pointing at `https://legacy.apex.internal/`.
- appsettings.Development.template.json: local-dev override where `Destinations.legacy-primary.Address` points at `http://localhost:5000/` and `Serilog.MinimumLevel.Default` is `Debug`.
- Root `.gitignore` updated to `**/appsettings.Development.json` (blocks) plus `!**/appsettings.Development.template.json` (allow).

## Verification

```
$ dotnet build src/ApexNew/Apex.Yarp/Apex.Yarp.csproj -c Debug        → Build succeeded 0 warn 0 err
$ jq '.ReverseProxy.Routes | keys | length' src/ApexNew/Apex.Yarp/appsettings.json       → 15
$ jq '[.ReverseProxy.Routes | to_entries[].value.ClusterId] | unique'  → ["legacy"]
$ jq '.ReverseProxy.Clusters.legacy.HealthCheck.Active.Path'           → "/healthz"
$ jq '[.ReverseProxy.Routes | to_entries[].value.Transforms[0].RequestHeaderOriginalHost] | unique' → ["true"]
```

All 4 tasks' `<acceptance_criteria>` (Task 5 is documented as a cross-reference and covered by 01-05) re-verified and pass.

## Deviations from Plan

**[Rule 1 — Bug] Missing `using Yarp.ReverseProxy.Transforms.Builder;`.**
Found during: build after task 2. Issue: plan snippet omitted the `Builder` namespace where `AddRequestTransform` extension lives; CS1061 fired. Fix: added the using. Verification: build clean. Commit: `619e18a`.

**[Rule 1 — Bug] `context.AddRequestTransform(async ...)` rewrite.**
Found during: build after task 2. Issue: analyzers flagged CA1854 (ContainsKey + indexer) inside the closure. Fix: rewrote as sync `TryGetValue`; returns `ValueTask.CompletedTask` (delegate signature unchanged). Verification: build clean; behavior unchanged. Commit: `619e18a`.

**[Rule 1 — Bug] Added GHSA-v5pm-xwqc-g5wc suppression to Apex.Yarp.csproj.**
Found during: restore. Issue: Serilog.AspNetCore pulls `Microsoft.OpenApi 2.x` transitively → NU1903. Fix: mirrored the Apex.Api suppression at the Yarp project. Verification: restore clean. Commit: `619e18a`.

**Total deviations:** 3 auto-fixed (all Rule 1 — package/analyzer noise).

## Issues Encountered

None functionally. The Microsoft.OpenApi advisory is inherited from the shared framework and continues to require suppression per phase-1 tech-debt note.

## Next Phase Readiness

01-04 already landed on top of this; 01-02 rules already treat Yarp as a pure proxy (must not reference business assemblies) — passing. 01-05 (test infra) needs `Apex.Yarp.AssemblyMarker` — created in plan 01-02 Task 3, present.

## Self-Check: PASSED

- All Task 1–4 acceptance criteria re-run and passed.
- Plan-level `<verification>` re-run: JSON well-formed, route count = 15, destination URL is https, build clean.
- All `<must_haves>` satisfied.
- Requirement FND-09 marked complete.
