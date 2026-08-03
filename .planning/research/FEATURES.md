# FEATURES — Modernization Deliverables

> **Scope note:** This is a SUBSEQUENT milestone against an existing brownfield production insurance platform. All *business features* (policy, claims, billing, underwriting, etc.) are already Validated in `PROJECT.md`. The deliverables below describe the **modernization work**: what must migrate, what must be secured, what infrastructure must change. No new business capability is introduced.

---

## Table Stakes — modernization fails without these

Must-have infrastructure, platform, and parity deliverables. Missing any one of these means we cannot retire the legacy stack.

### TS-1. Feature parity of all business capabilities on the new stack
Every Validated business feature (policy lifecycle, claims, customer/broker CRUD, quotes, billing, underwriting workbench, workflow/SLA, document/OCR, notifications, reporting, feature flags, RBAC, integration health, audit log, JWT auth) must behave identically on .NET 10 + latest Angular. UI, business rules, calculations, and status transitions unchanged.
- **Complexity:** High
- **Dependencies:** All other Table Stakes items (this is the aggregate success criterion)
- **Risk area:** Behavioral drift during port — silent regressions in premium calc, workflow transitions, or rating; missing edge cases not covered by tests

### TS-2. Backend migrated to .NET 10 / ASP.NET Core
Full port of `Apex.Web.Api` (Web API 2 + OWIN) and `Apex.Reporting.*` off .NET Framework 4.7.2 onto .NET 10 ASP.NET Core. `System.Web`, OWIN/Katana, Unity IoC, and Web API 2 patterns all eliminated. Replace Unity with `Microsoft.Extensions.DependencyInjection`. Collapse NLog + Serilog onto `Microsoft.Extensions.Logging`. Replace static `MapperConfig.GetMapper()` with injected `IMapper`.
- **Complexity:** High
- **Dependencies:** None (foundational)
- **Risk area:** OWIN middleware and `HttpContext.Current` usages hidden across controllers/filters; DI lifetime mismatches when moving from Unity; AutoMapper profile drift

### TS-3. EF Core replacing EF6
`ApexDbContext` migrated from EF6 to EF Core against the existing Azure SQL database. Schema unchanged. Stored procedures (`usp_*`), views, functions, triggers untouched — only the ORM layer changes.
- **Complexity:** High
- **Dependencies:** TS-2
- **Risk area:** EF Core query translation differences (lazy loading, `Include` semantics, client eval fallbacks), `DbContext` lifetime changes, raw SQL / stored proc call sites, tracking behavior differences causing subtle bugs

### TS-4. Frontend consolidated on latest stable Angular
AngularJS 1.7.9 + Angular 8 hybrid collapsed onto a single-tree latest stable Angular application. Bower removed. Grunt removed. Angular CLI is the sole build system. `--openssl-legacy-provider` shim retired.
- **Complexity:** High
- **Dependencies:** None (parallel to backend)
- **Risk area:** AngularJS `$scope`/`ng-*` patterns rewrite; hybrid bootstrap teardown; controller/directive → component conversion; template-syntax drift; Karma spec obsolescence

### TS-5. Azure Service Bus replacing RabbitMQ
`Apex.Reporting.Api` (publisher) and `Apex.Reporting.Worker` (consumer) cut over from RabbitMQ topic exchange `acip.reports` / queue `q.reports.generate` / routing key `reports.generate` to Azure Service Bus. Scope is intentionally narrow — only this pipeline. No broader event-driven refactor.
- **Complexity:** Medium
- **Dependencies:** TS-2 (worker runs on .NET 10)
- **Risk area:** Delivery-semantics differences (peek-lock vs. ack), dead-letter behavior, ordering assumptions, retry/backoff shape; credentials via managed identity vs. connection string

### TS-6. All ~120 Scale/generated entities and services migrated
Every specialty-line ("Scale") product surface — aviation, marine, surety, plus ~120 generated entities/services/controllers — ported to .NET 10 + EF Core. No entity may be left on the legacy stack at cutover.
- **Complexity:** High
- **Dependencies:** TS-2, TS-3
- **Risk area:** Bulk-generated code has repetitive patterns that magnify any per-entity mistake; hidden inheritance / shared-base coupling; generator-produced quirks not visible in one entity but present in another

### TS-7. Cross-platform local development (macOS + Windows) against shared Azure SQL
Developers on macOS and Windows both run the full stack locally against the shared Azure SQL instance — no LocalDB, no Docker SQL. Requires eliminating Windows-only APIs (IIS-hosted, `System.Web`, registry) and providing consistent connection-string / secrets configuration.
- **Complexity:** Medium
- **Dependencies:** TS-2
- **Risk area:** Firewall/IP allow-listing on Azure SQL for developer machines; secret distribution for local dev; SQL client library differences on macOS

### TS-8. Deployment to Azure App Service (Linux)
New stack targets Azure App Service Linux. Windows App Service retired at cutover. No IIS, no Windows-only bindings. AKS / Container Apps explicitly out of scope.
- **Complexity:** Medium
- **Dependencies:** TS-2, TS-7
- **Risk area:** Path-casing differences on Linux; file system assumptions; Hangfire scheduler behavior; Kudu / deployment slot conventions; missing Linux-compatible native dependencies

### TS-9. CI/CD pipeline established
No CI configuration exists in the repo today. GitHub Actions (or Azure DevOps) pipeline created: build, test, artifact, deploy to Azure App Service. Backend tests, frontend tests, and Playwright E2E all wired in.
- **Complexity:** Medium
- **Dependencies:** TS-2, TS-4, TS-8; Q-4, Q-5
- **Risk area:** Secret management in pipeline; long-running Playwright suite blocking merge; environment-specific config drift; missing test isolation causing flakes

### TS-10. Reverse proxy for feature-by-feature strangler-fig cutover
Reverse proxy (YARP or nginx) routes traffic between legacy and new stacks per-endpoint during coexistence. Frontend remains unaware. Enables incremental validation without dual-stack UI.
- **Complexity:** Medium
- **Dependencies:** TS-2, TS-8
- **Risk area:** Auth cookie / JWT propagation across proxy; CORS behavior via proxy; sticky-session requirements; observability gap between stacks; route-map maintenance overhead

---

## Security Remediation — table stakes for "done"

Sourced from `.planning/codebase/CONCERNS.md` (9 critical + 19 high). Legacy retirement is blocked until every item here is resolved on the new stack.

### SR-1. JWT signing key in Azure Key Vault (closes APEX-4412)
Hardcoded JWT signing key removed from source and config. Signing secret sourced from Azure Key Vault. Open issue since 2019.
- **Complexity:** Low
- **Dependencies:** TS-2, TS-8 (managed identity available in App Service)
- **Risk area:** Key rotation invalidating in-flight tokens; local-dev key-vault access; misconfigured access policies locking out the app

### SR-2. Modern password hashing
Replace plaintext password comparison with bcrypt / Argon2 / PBKDF2 (ASP.NET Identity default acceptable). Migration path for existing user records (rehash-on-login).
- **Complexity:** Medium
- **Dependencies:** TS-2
- **Risk area:** Existing users cannot log in if migration path is wrong; timing-attack safety; salt/pepper storage; balance of work-factor vs. login latency

### SR-3. Real TOTP MFA
Replace the "any 6-digit code accepted" bypass with real TOTP verification against a shared secret per user. Enrollment flow, backup codes, clock-skew tolerance.
- **Complexity:** Medium
- **Dependencies:** TS-2, SR-2
- **Risk area:** Users losing MFA device; enrollment UX for existing users; time-skew failures; backup-code storage

### SR-4. CORS explicit allow-list
Wildcard CORS replaced with an explicit per-environment allow-list. Origins reviewed for dev / staging / prod.
- **Complexity:** Low
- **Dependencies:** TS-2
- **Risk area:** Missing an origin breaks legitimate clients; browser preflight subtleties; localhost dev origins

### SR-5. `[AllowAnonymous]` audit
Audit all 124 `[AllowAnonymous]` endpoints. Re-secure any sensitive ones. Document intentional public endpoints.
- **Complexity:** Medium
- **Dependencies:** TS-2
- **Risk area:** Missing an endpoint leaves a hole open; over-securing a legitimately public endpoint breaks integrations; asymmetric behavior between legacy and new stack during coexistence

### SR-6. Hangfire dashboard behind auth
Hangfire dashboard placed behind authentication with role/admin gate. Currently exposed anonymously.
- **Complexity:** Low
- **Dependencies:** TS-2
- **Risk area:** Auth filter wiring; broken dashboard for on-call engineers if misconfigured

### SR-7. Hangfire SQL Server persistent storage
Hangfire configured with SQL Server storage. No in-process/in-memory fallback (which silently loses jobs).
- **Complexity:** Low
- **Dependencies:** TS-2, TS-3
- **Risk area:** Hangfire schema install permissions on Azure SQL; job-store contention; migration of any in-flight jobs at cutover

### SR-8. Fix `CustomerService.Reactivate()` copy-paste bug
Correctness defect surfaced in CONCERNS.md. Fix as part of port.
- **Complexity:** Low
- **Dependencies:** TS-2
- **Risk area:** Behavior change could ripple into workflow / audit assumptions if the bug was being relied on

### SR-9. Fix `ClaimService.AmountDue` subtract-payments bug
Correctness defect surfaced in CONCERNS.md — payments not subtracted from amount due. Fix as part of port.
- **Complexity:** Low
- **Dependencies:** TS-2
- **Risk area:** Financial calculation change requires reconciliation of historical claim balances; downstream reports may shift

### SR-10. Remove `compilation debug="true"` from production
Ensure production web/app config has debug compilation disabled. Not applicable on .NET 10 in the same form — verify equivalent (`ASPNETCORE_ENVIRONMENT=Production`, developer exception page off).
- **Complexity:** Low
- **Dependencies:** TS-2, TS-8
- **Risk area:** Env-var / config drift between environments; leftover debug artifacts

### SR-11. Redis connection secured (password + TLS)
Redis (used for feature flag / cache) requires auth and TLS. Currently unsecured per CONCERNS.md.
- **Complexity:** Low
- **Dependencies:** TS-2
- **Risk area:** Certificate trust on Linux App Service; connection-timeout tuning; local-dev Redis TLS setup

### SR-12. Eliminate credential defaults; use managed identity
No default credentials (RabbitMQ `guest/guest`, embedded connection strings). Azure Service Bus and Azure SQL accessed via managed identity where possible; remaining secrets in Key Vault.
- **Complexity:** Medium
- **Dependencies:** TS-5, TS-8, SR-1
- **Risk area:** Managed-identity permissions gaps; local-dev fallback path (dev secrets vs. prod identity); role-assignment propagation delays

---

## Quality / Test Coverage — table stakes for retiring legacy

Legacy retirement is blocked until the new stack has adequate automated coverage and CI-enforced gates.

### Q-1. ≥70% automated test coverage on the new stack
Coverage threshold enforced in CI across backend and frontend. Coverage report published on every build.
- **Complexity:** High
- **Dependencies:** Q-2, Q-3, Q-4, Q-5, TS-9
- **Risk area:** Coverage padding with meaningless tests; slow suites gating merges; coverage-tool config differences on Linux runners

### Q-2. Playwright E2E suite ported and extended
Existing Playwright 1.49.1 suite (currently serial, live-API-dependent, no CI) refactored to run against the new stack, parallelized where safe, extended to cover ported flows.
- **Complexity:** Medium
- **Dependencies:** TS-4, TS-8
- **Risk area:** Live-API-dependency causing flakes; test-data lifecycle in a shared Azure SQL environment; timing/wait flakiness; parallel-test isolation

### Q-3. Backend unit tests using xUnit (or MSTest v3)
Existing MSTest 2.2.10 tests with handwritten fakes replaced/rewritten on xUnit (preferred) or MSTest v3, with a real mocking framework (Moq or NSubstitute). Test doubles standardized.
- **Complexity:** Medium
- **Dependencies:** TS-2
- **Risk area:** Handwritten-fake behavior loss during rewrite; async-test conventions; per-test DI container setup

### Q-4. Integration tests against a real database
Integration tests hitting a real Azure SQL database (currently missing). Uses a dedicated test schema/database. Runs in CI.
- **Complexity:** Medium
- **Dependencies:** TS-3, TS-9
- **Risk area:** Test-database lifecycle (create/seed/tear-down); test isolation and parallelism against a real DB; CI runtime cost; stored-procedure surface coverage

### Q-5. CI integration for all test runs
Backend unit + integration tests, frontend tests, and Playwright E2E all executed in the CI pipeline established by TS-9. Failing tests block merge.
- **Complexity:** Medium
- **Dependencies:** TS-9, Q-2, Q-3, Q-4
- **Risk area:** Long total pipeline runtime; flaky tests degrading trust; secret / connection-string management for tests in CI; artifact size (Playwright traces/videos)

---

## Anti-Features — explicitly NOT to build

These are called out to prevent scope creep. Any temptation to add these should be rejected and, if warranted, deferred to a subsequent milestone.

- **New business capabilities.** No new policy types, no new claim workflows, no new billing flows. Feature parity only.
- **UI/UX redesign.** The new Angular app reproduces the current UI. Visual/interaction redesign is a separate future initiative.
- **Business logic changes** — rating tables, premium calculation, workflow rules, status transitions, eligibility logic all behave identically to today. Bug fixes explicitly listed in Security Remediation (SR-8, SR-9) are the only exceptions.
- **Stored procedure migration.** `usp_*`, views, functions, and triggers on Azure SQL stay as-is. Only the ORM changes.
- **Postgres or other DB engine changes.** Azure SQL remains the source of truth.
- **Broader event-driven architecture.** Azure Service Bus replaces the existing RabbitMQ report-generation queue **only**. No policy/claim lifecycle domain events, no new pub/sub topics.
- **Container-based deployment (AKS / Azure Container Apps).** Target is Azure App Service (Linux). Containerization is a possible future step but not this milestone.

---

## Summary Matrix

| Category | Count | Rough Complexity Mix |
|---|---|---|
| Table Stakes | 10 | 6 High, 4 Medium |
| Security Remediation | 12 | 6 Low, 5 Medium, 1 (see SR-2/3/5/12 — Medium-heavy) |
| Quality / Coverage | 5 | 1 High, 4 Medium |
| Anti-Features | 7 | n/a |

All Table Stakes, Security Remediation, and Quality items are **required** for legacy retirement. There is no "nice-to-have" tier in this milestone — the constraint set from `PROJECT.md` and `CONCERNS.md` promotes every item to must-have.
