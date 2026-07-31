# Phase 1: Foundation, CI/CD & Test Infrastructure - Context

**Gathered:** 2026-08-01
**Status:** Ready for planning

<domain>
## Phase Boundary

Stand up the new .NET 10 Clean Architecture skeleton, Key Vault + Managed Identity, GitHub Actions CI, YARP (all routes → legacy on day one), and the xUnit/Playwright/coverage test infrastructure. Zero user-visible change vs today. No business logic ported yet.

</domain>

<decisions>
## Implementation Decisions

### Solution & Repo Layout
- **D-01:** New .NET 10 solution lives at `src/ApexNew/` as a sibling to the existing `src/` legacy tree. Preserves a clear boundary and simplifies the Phase 8 legacy retirement (RET-01…RET-04).
- **D-02:** Project layout: `src/ApexNew/Apex.Domain`, `Apex.Application`, `Apex.Infrastructure`, `Apex.Api`, plus `src/ApexNew/Apex.Yarp` for the reverse proxy host (see D-09).
- **D-03:** Test projects mirror source projects 1:1 under `src/ApexNew/tests/`: `Apex.Domain.Tests`, `Apex.Application.Tests`, `Apex.Infrastructure.Tests`, `Apex.Api.IntegrationTests`, `Apex.E2E` (Playwright).
- **D-04:** Central Package Management (`Directory.Packages.props`) + `Directory.Build.props` adopted day one. Common `TargetFramework=net10.0`, `LangVersion=latest`, `Nullable=enable`, `TreatWarningsAsErrors=true`, `AnalysisLevel=latest-recommended` set centrally. Locks the guardrail against re-introducing banned packages before Phase 7's ~120-project regeneration.
- **D-05:** NetArchTest rules enforced day one (all fail the build):
  - Layer direction: `Domain` depends on nothing; `Application` → `Domain` only; `Infrastructure` → `Application`+`Domain`; `Api` → `Application` (Infrastructure wired only via DI composition in `Program.cs`).
  - No `Microsoft.EntityFrameworkCore.*` references from `Apex.Domain` or `Apex.Application`.
  - No banned legacy packages anywhere in the new solution: NLog, Unity, Newtonsoft.Json (as default), EF6, `Microsoft.AspNet.*`, `Microsoft.Owin.*`, RabbitMQ.Client.
  - Controllers in `Apex.Api` may not reference `Apex.Infrastructure` types directly — must go through Application services/handlers.

### YARP Topology & Routing
- **D-06:** YARP runs as a dedicated **Azure App Service Linux** instance (`Apex.Yarp`) in front of both legacy (Windows App Service) and new (Linux App Service) backends. Independent scale; leaves the door open for the RET-06 edge-vs-App-Gateway decision.
- **D-07:** YARP config sourced from `appsettings.{Environment}.json` with Key Vault refs where a value is a secret. Reloadable via `IOptionsMonitor` bindings.
- **D-08:** Day-one routing is **per-domain routes, all clusters pointing at legacy** — `/api/auth/*`, `/api/policies/*`, `/api/customers/*`, `/api/brokers/*`, `/api/quotes/*`, `/api/submissions/*`, `/api/documents/*`, `/api/notifications/*`, `/api/users/*`, `/api/reports/*`, `/api/billing/*`, `/api/claims/*`, `/api/workflow/*`, `/api/underwriting/*`, plus a `/*` catch-all → legacy for anything unmapped. Later phases swap the cluster from legacy → new (one-line change), never re-shape the route table.
- **D-09:** YARP passes through unchanged:
  - `Authorization` header, `X-Forwarded-*` headers, and all auth cookies (required for Phase 3 dual-JWT-validation coexistence).
  - Original `Host` header (`RequestHeaderOriginalHost = true`) so legacy-generated URLs, redirects, and cookie-domain scoping continue to work.
  - Active `/healthz` probes + passive failure detection per cluster (dead backends must not black-hole traffic during cutover rehearsals).
  - `X-Correlation-Id` injected if missing; Serilog picks it up on both stacks. Feeds the dark-traffic parity diffs required in Phases 3–7.

### Local Dev + Secrets/Config
- **D-10:** Azure SQL connection strings for local dev come from a **gitignored `appsettings.Development.json`**. A template file `appsettings.Development.template.json` is committed with placeholder values. **Required mitigation** (planner must include): a pre-commit hook (or CI check on PRs) that blocks any commit containing an `appsettings.Development.json` file. *(Note: this was the user's explicit choice over `az login` + dev Key Vault, which is the recommended lower-risk path — the pre-commit gate is the non-negotiable compensating control.)*
- **D-11:** Testcontainers used **only in CI and in integration/E2E tests when explicitly invoked** — not in the developer inner loop. Dev inner loop is unit tests + shared Azure SQL for manual smoke. Preserves the CLAUDE.md "no LocalDB / no Docker SQL for dev" guardrail while satisfying TST-02. Integration tests spin up `mcr.microsoft.com/mssql/server` via Testcontainers when developers explicitly run the integration-test suite (documented onboarding path: install Docker Desktop or Colima).
- **D-12:** **One Key Vault per environment** — `kv-apex-dev`, `kv-apex-staging`, `kv-apex-prod`. Each App Service's Managed Identity gets `Key Vault Secrets User` scoped only to its own KV. Per-env RBAC; clean blast radius.
- **D-13:** Config validation & fail-fast (SEC-15 satisfied here):
  - `IOptions<T>` binding with `DataAnnotations` (`[Required]`, `[Range]`, `[Url]`) on every settings record, plus `.ValidateOnStart()` on each registration so boot fails on missing/malformed config.
  - Explicit startup check that pulls the expected Key Vault secret names once (independent of `IOptions` binding) — fails fast if a secret is missing.
  - Serilog self-log configured to `stderr` during startup so config-binding errors surface even before the main Serilog sinks are wired.

### CI/CD + Test Taxonomy
- **D-14:** GitHub Actions split into **`ci.yml` (PR)** and **`deploy.yml` (main-branch merges)**. `ci.yml` runs restore/build/unit/integration/Playwright-smoke/coverage on every PR. `deploy.yml` builds artifacts, deploys to staging slot, runs the full Playwright suite, awaits manual approval, then swaps to prod.
- **D-15:** Azure App Service Linux deployment uses **staging slot + swap-with-preview on manual approval**. Zero-downtime; rollback = swap back. Applies to both `Apex.Api` and `Apex.Yarp` App Services.
- **D-16:** Coverage tooling: **Coverlet collector** (`--collect:"XPlat Code Coverage"`) → merged Cobertura → **ReportGenerator** produces HTML + summary. **Solution-wide 70% line-coverage gate** on PRs (TST-06). HTML report published as PR artifact (TST-07). **Additional coverage-regression gate:** fail PR if solution-wide coverage drops by more than 2 percentage points vs `main`, even if still ≥70%.
- **D-17:** Playwright E2E runs against the **deployed staging slot after each `deploy.yml` run**, not against an ephemeral `WebApplicationFactory` host. Catches real infra/KV/SQL/YARP issues. Slot swap to prod is blocked on E2E green.
- **D-18:** Deterministic seed strategy (TST-04): **Respawn between tests + versioned SQL seed scripts** in `src/ApexNew/tests/seed/`. Respawn resets non-reference tables between tests; a baseline SQL script populates reference/lookup data on Testcontainer start and on staging DB refresh. Aligned with the CLAUDE.md "schema is authoritative in `/database/`" guardrail — no `EnsureCreated`, no EF migrations.
- **D-19:** Integration tests run **in the `ci.yml` PR pipeline on the same Ubuntu runner**, using Testcontainers-hosted SQL Server. Parallel-safe via per-suite containers.
- **D-20:** Playwright parallelization: **workers = CPU count, project-based sharding by feature module, `retries=2` on CI only** (retries disabled locally to expose flakiness at write-time). Per-worker `storageState` + Respawn between tests keeps isolation.
- **D-21:** Additional GitHub Actions gates on PRs:
  - CODEOWNERS-driven **required review on ADR-touching PRs** (any change to `docs/adr/` or `.planning/`).
  - **Secret scanning** (GitHub Advanced Security or gitleaks) + `dependency-review-action`. Directly compensates for the D-10 gitignored-secrets risk.
  - Coverage regression gate (see D-16).

### Claude's Discretion
- Exact YARP timeout values, retry policies, and per-cluster `HttpClient` sizing (tune with realistic legacy latency once the skeleton is running).
- Analyzer set beyond `AnalysisLevel=latest-recommended` (e.g., whether to add StyleCop, Roslynator, SonarAnalyzer.CSharp).
- `.editorconfig` details (indent, brace style, using-order) — pick sensible .NET defaults.
- Serilog sink configuration (Console + Application Insights vs Console + File in dev; final sink set for prod is a planner concern).
- Exact GitHub Actions runner OS/versions, caching strategy for NuGet + Playwright browsers.
- Directory.Build.props analyzer diagnostics tuning to reach a green build without noise-suppression.

</decisions>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Project charter & scope
- `.planning/PROJECT.md` — Modernization vision, non-negotiables, core value ("zero user disruption").
- `.planning/REQUIREMENTS.md` — 79 v1 requirements; Phase 1 covers FND-01…FND-09, TST-01…TST-04, TST-06, TST-07.
- `.planning/ROADMAP.md` §Phase 1 — Goal, success criteria, dependencies.
- `CLAUDE.md` §Guardrails from Research — the 10 non-negotiables that shape Phase 1 (EF Core lazy loading, no auto-migrate, staged JWT rotation, banned packages, Service Bus queue semantics, no ngUpgrade, no new business features).
- `CLAUDE.md` §Stack Constraints — locked stack + banned re-introductions.

### Modernization research
- `.planning/research/STACK.md` — Locked stack choices (.NET 10, Serilog, MEDI, EF Core 10, xUnit + Moq + FluentAssertions 7, YARP, Azure.Identity, PBKDF2 v3).
- `.planning/research/ARCHITECTURE.md` — Clean Architecture layering the NetArchTest rules encode (D-05).
- `.planning/research/PITFALLS.md` — Landmines the guardrails prevent; every Phase 1 decision must be checked against this.
- `.planning/research/FEATURES.md` — Feature inventory that drives the D-08 per-domain YARP route table.
- `.planning/research/SUMMARY.md` — Cross-cut research summary.

### Legacy codebase snapshot
- `.planning/codebase/*.md` (7 docs) — Current-state map of the legacy stack; needed to size YARP route table (D-08) and to inventory the endpoints Phase 2 must audit for `[AllowAnonymous]`.

### Schema-of-record
- `/database/` — Authoritative Azure SQL schema. Any EF Core mapping in Phase 1 (skeleton `DbContext` for the health-check smoke test) MUST hand-align via `IEntityTypeConfiguration<T>` — no `EnsureCreated`, no migrations against it. See CLAUDE.md Guardrail 2.

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- Nothing yet in the new solution — Phase 1 is greenfield scaffolding.
- Legacy `src/` provides the endpoint inventory that drives D-08 (YARP route table) and the auth surface that D-09 must forward.

### Established Patterns
- Repo convention is `src/` at the root — new solution lands at `src/ApexNew/` to preserve grep/tooling and simplify Phase 8 deletion.
- Planning docs commit to `main` (`config.commit_docs = true`) — CONTEXT.md and PLAN.md follow the same convention.

### Integration Points
- **YARP → legacy**: `Apex.Yarp` App Service points at the existing Windows App Service hosting legacy. Every future phase swaps a cluster address from legacy → new — the route table itself does not change (D-08).
- **Apex.Api → Azure SQL**: Skeleton `DbContext` (hand-aligned) so the CI integration-test path can prove `WebApplicationFactory` + Testcontainers works end-to-end (TST-02). No real entities yet.
- **GitHub Actions → Azure**: OIDC federated identity, no long-lived secrets (FND-07). Federated credential per environment (staging, prod) scoped to specific branch + workflow.
- **Apex.Api / Apex.Yarp → Key Vault**: Managed Identity → `kv-apex-{env}` (D-12). `DefaultAzureCredential` in code so the same path works in Azure (Managed Identity) and locally (Azure CLI credential) even though local dev secrets themselves come from `appsettings.Development.json` (D-10).

</code_context>

<specifics>
## Specific Ideas

- "One-line cluster swap per phase" is the design principle behind D-08. Any planner temptation to defer the full route table to future phases must be resisted — the whole point of Phase 1's YARP is that Phases 3–7 don't touch route shape.
- The `appsettings.Development.json` choice (D-10) explicitly deviates from the recommended `az login` + dev Key Vault path. The pre-commit / CI secret-scan gate (D-10 + D-21) is the compensating control and is non-negotiable.

</specifics>

<deferred>
## Deferred Ideas

- **App Gateway / Front Door as edge instead of YARP** — decision belongs in Phase 8 (RET-06). Phase 1 stands up YARP; the swap is a later ADR.
- **StyleCop / SonarAnalyzer / Roslynator adoption** — Claude's discretion in Phase 1 planner; can be tightened later without breaking anything.
- **Blue/green with two full App Service instances** — considered and rejected in favor of slot swap (D-15). Revisit only if slot-swap limitations bite.
- **Solution-wide `az login` + dev Key Vault local-secrets flow** — the safer path; can be adopted later without disruption if the pre-commit gate proves too fragile.
- **Per-project coverage gates** — solution-wide gate chosen for Phase 1 (D-16); revisit per-project once each layer has meaningful code (post-Phase 5).

</deferred>

---

*Phase: 01-foundation-cicd-test-infra*
*Context gathered: 2026-08-01*
