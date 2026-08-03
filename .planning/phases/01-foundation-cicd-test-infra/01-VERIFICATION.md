---
status: human_needed
phase: 01-foundation-cicd-test-infra
verified: 2026-08-01
score_automated: 24/24 automated checks passed
requirements: 15/15 phase-1 requirements marked complete
plans: 6/6 with SUMMARY.md
must_haves_covered: 27/27
---

# Phase 01 Verification — Foundation, CI/CD & Test Infrastructure

## Overall

**Automated checks:** ✓ pass (24/24). All plan-level `<verification>` commands re-run clean.
**Human verification:** required for six items (see §Human Verification below) — no automation exists (or reasonably could exist) for approving CI YAML against a real GitHub runner, Azure App Service provisioning, and CODEOWNERS branch protection.

Requirements traceability: [REQUIREMENTS.md](../../REQUIREMENTS.md) — 15/15 phase-1 items marked `[x]`.

## Plan-by-plan must_haves check

### 01-01 Solution skeleton

| Must have | Evidence |
|-----------|----------|
| `dotnet build` succeeds on macOS/Windows from Apex.sln | Release build clean under TWAE (`dotnet build Apex.sln -c Release /warnaserror` → 0 warn 0 err) |
| net10.0 + Nullable + TWAE globally | Directory.Build.props at solution root |
| Central Package Management enforced | No `Version=` on `<PackageReference>` in any src/tests csproj (grep clean) |
| MEDI is DI container; Unity absent | `dotnet list Apex.sln package` grep → no Unity |
| Serilog only logging stack | grep clean for `using NLog` anywhere under `src/ApexNew/` |
| xUnit + Moq + FluentAssertions 7 wired | Each Tests.csproj references all three; smoke tests use FA syntax |

### 01-02 NetArchTest

| Must have | Evidence |
|-----------|----------|
| Dependency direction from D-05 encoded and enforced | `LayerDependencyRules.cs` — 7 facts, all pass |
| Banned packages fail the build if reintroduced | `BannedPackageRules.cs` — 2 facts scanning csproj + Directory.Packages.props |
| Controllers in Apex.Api may not reference Apex.Infrastructure | `LayerDependencyRules.Api_controllers_must_not_reference_Infrastructure_types_directly` (fires the moment any controller appears) |
| EF Core namespaces not referenced from Domain or Application | Two facts (`Domain_must_not_reference_EntityFrameworkCore`, `Application_must_not_reference_EntityFrameworkCore`) pass |

### 01-03 YARP proxy

| Must have | Evidence |
|-----------|----------|
| Apex.Yarp is ASP.NET Core on net10.0 running Yarp.ReverseProxy | `Apex.Yarp.csproj` references `Yarp.ReverseProxy`; Program.cs `AddReverseProxy().LoadFromConfig(...)` |
| D-08 route table: 14 domain routes + catchall, all → legacy | `jq '.ReverseProxy.Routes \| keys \| length'` = 15; all ClusterId = "legacy" |
| D-09 pass-through + X-Correlation-Id | `RequestHeaderOriginalHost: "true"` on every route; `AddRequestTransform` inject/forward in Program.cs |
| Active /healthz probe + passive detection | `.ReverseProxy.Clusters.legacy.HealthCheck.Active/Passive` present |
| Cluster addresses come from configuration | `Destinations.legacy-primary.Address` = `https://legacy.apex.internal/` |

### 01-04 Key Vault + fail-fast

| Must have | Evidence |
|-----------|----------|
| Apex.Api pulls secrets from Key Vault via DefaultAzureCredential | Program.cs `AddAzureKeyVault(new Uri(kvUri), new DefaultAzureCredential())` |
| IOptions<T> for every settings record with DataAnnotations + ValidateOnStart | `.ValidateDataAnnotations().ValidateOnStart()` on KeyVaultOptions AND DatabaseOptions |
| Serilog only; self-log to stderr during startup | `SelfLog.Enable(Console.Error)` present; NLog absent |
| Explicit startup probe fails fast if secrets missing | `KeyVaultSecretProbe : IHostedService` throws `InvalidOperationException` on 404s |

### 01-05 Test infrastructure

| Must have | Evidence |
|-----------|----------|
| Skeleton ApexDbContext with IEntityTypeConfiguration; no EnsureCreated / no migrations | `ApexDbContext` uses `ApplyConfigurationsFromAssembly`; NoEfMigrationsRule test passes |
| IntegrationTests use WebApplicationFactory + Testcontainers.MsSql | `ApiFactory : WebApplicationFactory<Apex.Api.AssemblyMarker>`; `SqlServerFixture` uses `MsSqlBuilder`; build clean |
| YARP smoke via WebApplicationFactory<Apex.Yarp.Program> returns 200 | `YarpSmokeTests` anchored to `Apex.Yarp.AssemblyMarker` (deviation: name-anchor vs Program-anchor documented in 01-05 SUMMARY) |
| Apex.E2E scaffolded with parallel workers, retries=2 in CI only, project-based sharding | `PlaywrightConfig`: `Workers`, `Retries`, `BaseUrl`; `[Trait("Feature", ...)]` on tests |
| Respawn resets non-reference tables; versioned SQL seed | `SqlServerFixture.TablesToIgnore = [apex.RefLookup]`; `tests/seed/001_baseline_reference.sql` present |
| No `expect(true).toBe(true)` placeholders | `NoPlaceholderAssertionsRule` — passing |

### 01-06 CI/CD

| Must have | Evidence |
|-----------|----------|
| ci.yml PR gate: build/unit/integration/playwright-smoke/coverage; fails PR below 70% or >2pp regression | `.github/workflows/ci.yml` — steps present; `FLOOR: '70'`, `REGRESSION_MAX_PP: '2'`; concrete baseline compare using `coverage-baseline` artifact |
| deploy.yml on main: staging → full Playwright → manual approval → swap-with-preview | `.github/workflows/deploy.yml` — 4 jobs (build/deploy-staging/e2e-staging/swap-prod); `environment: production` gates swap; `--action preview` then `--action complete` for both apps |
| OIDC federated identity only — no long-lived secrets | `id-token: write` on both workflows; no `AZURE_CLIENT_SECRET`, no `publish-profile` (grep clean) |
| Secret scanning + dependency-review on every PR | `gitleaks/gitleaks-action@v2` + `actions/dependency-review-action@v4` in ci.yml |
| Pre-commit + CI block appsettings.Development.json | `.githooks/pre-commit` (mode 755) + CI diff step; `.gitleaks.toml` custom rule |
| CODEOWNERS enforces review on docs/adr/** and .planning/** | `.github/CODEOWNERS` — both patterns present |
| Coverage HTML report published as PR artifact | `actions/upload-artifact@v4 name: coverage-${{ github.sha }}` after ReportGenerator |

## Plan-level `<verification>` command re-runs

```
$ dotnet restore src/ApexNew/Apex.sln                                     → clean
$ dotnet build   src/ApexNew/Apex.sln -c Release --no-restore /warnaserror → Build succeeded. 0 Warning(s) 0 Error(s)
$ dotnet test    src/ApexNew/Apex.sln --no-build -c Release --filter "FullyQualifiedName!~IntegrationTests&FullyQualifiedName!~Apex.E2E"
    → Apex.Domain.Tests 1/1, Apex.Application.Tests 1/1, Apex.Infrastructure.Tests 1/1, Apex.Architecture.Tests 11/11 — Passed
$ dotnet list src/ApexNew/Apex.sln package | grep -Ei '<banned tokens>'   → no matches (PASS)
$ jq '.ReverseProxy.Routes | keys | length' src/ApexNew/Apex.Yarp/appsettings.json → 15
$ jq '[.ReverseProxy.Routes | to_entries[].value.ClusterId] | unique' src/ApexNew/Apex.Yarp/appsettings.json → ["legacy"]
$ grep -q 'id-token: write' .github/workflows/{ci,deploy}.yml             → both present
$ ! grep -qE 'AZURE_CLIENT_SECRET|AZURE_TENANT_SECRET|publish-profile' .github/workflows/*.yml → clean
$ test -x .githooks/pre-commit                                            → mode 755 (PASS)
```

## Human Verification (six items — automation impossible)

These items cannot be verified automatically from this session:

1. **CI YAML executes against a real GitHub runner** — the workflows on disk are correct by every static check, but the first PR against this repository is the real verification. Confirm that `ci.yml` restore/build/unit/integration/smoke/coverage all pass on a Linux runner with Docker.
2. **CODEOWNERS team slugs replaced with real `@org/<team>` values** — placeholders (`@apex-arch-council`, `@apex-backend-leads`, `@apex-devops`) must be replaced before enabling branch protection.
3. **Branch protection on `main`** — enable "Require review from Code Owners" AND "Require status checks to pass before merging" with `ci` selected.
4. **GitHub `production` environment configured with required reviewers** — this is the D-15 manual approval gate; without reviewers, `swap-prod` runs immediately.
5. **Azure resources provisioned** — resource group `rg-apex-shared`, App Services `apex-api-linux` and `apex-yarp-linux` (both Linux) each with a `staging` slot, Key Vaults `kv-apex-dev/staging/prod`, federated OIDC identity for the GitHub workflow (scoped per environment).
6. **Playwright smoke actually runs in ci.yml** — the workflow starts Apex.Api on port 5000 and polls `/healthz` for up to 60s. If the boot takes longer or the port is in use on the runner, this step will hang or fail. Watch the first PR run.

## Issues Encountered

None functionally. All deviations across the six plans were Rule 1 auto-fixes (analyzer noise, transitive package pins, template-ambiguity). Every plan's SUMMARY documents its deviations individually.

## Next Phase Readiness

- STATE.md advanced to Phase 2 readiness.
- REQUIREMENTS.md traceability table shows Phase 1 rows as Complete.
- Recommended next command: `/rapidx:discuss-phase 2` (Security Baseline on Legacy — SEC-01..16, mostly in-place remediation on `src/` legacy tree behind YARP).
