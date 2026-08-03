# Apex Insurance Modernization

## What This Is

Apex Insurance is a production commercial-lines insurance platform serving real customers. This project modernizes the platform: the backend moves from .NET Framework 4.7.2 to .NET 10, the frontend consolidates the AngularJS 1.7.9 + Angular 8 hybrid onto the latest stable Angular, and the reporting subsystem's messaging shifts from RabbitMQ to Azure Service Bus. Feature behavior stays identical to the legacy system throughout — this is a platform modernization, not a redesign.

## Core Value

Users experience zero disruption while the platform is rebuilt on modern, secure, supported infrastructure — and the critical security defects in today's stack are eliminated by the time modernization is done.

## Requirements

### Validated

<!-- Existing capabilities inferred from the codebase map — these are the current behaviors that must remain intact after modernization. -->

- ✓ Policy lifecycle (draft → quote → bind → renew → endorse → cancel) — existing
- ✓ Claims management (FNOL, claim payments, adjudication workflows) — existing
- ✓ Customer & broker CRUD and search — existing
- ✓ Quote and submission handling — existing
- ✓ Billing, invoices, payments, refunds — existing
- ✓ Underwriting workbench — existing
- ✓ Workflow tasks and SLA escalation — existing
- ✓ Document upload with OCR processing pipeline — existing
- ✓ Notification and email dispatch — existing
- ✓ Report generation via async messaging pipeline — existing
- ✓ Feature flags with cache-backed evaluation — existing
- ✓ Role-based access control (User, Broker, Underwriter, Admin) — existing
- ✓ Integration health monitoring (Rating Engine, Claims TPA, Payment Gateway, Broker Portal Sync) — existing
- ✓ Specialty-line ("Scale") products: aviation, marine, surety, and ~120 additional generated entities/services — existing, must migrate
- ✓ Audit log capture — existing
- ✓ JWT-based authentication (behavior preserved; implementation replaced securely)

### Active

<!-- Modernization hypotheses — each remains active until the corresponding phase ships and validates the outcome. -->

- [ ] Backend migrated from .NET Framework 4.7.2 to .NET 10 (ASP.NET Core, no `System.Web` / OWIN dependency)
- [ ] EF6 (`ApexDbContext`) replaced with EF Core targeting the existing Azure SQL database (schema unchanged)
- [ ] All controllers, services, repositories, DTOs, and mapping profiles ported and running on .NET 10
- [ ] Unity IoC replaced with the built-in `Microsoft.Extensions.DependencyInjection` container
- [ ] AutoMapper `MapperConfig.GetMapper()` static anti-pattern replaced with injected `IMapper`
- [ ] Dual NLog + Serilog collapsed to a single structured logging stack on `Microsoft.Extensions.Logging`
- [ ] Hangfire migrated with **persistent SQL Server storage configured** (no more in-process fallback)
- [ ] Frontend migrated from AngularJS 1.7.9 + Angular 8 hybrid to a single-tree latest-stable Angular application
- [ ] Bower dependency management removed; all frontend dependencies via npm
- [ ] Grunt build removed; Angular CLI is the sole frontend build system
- [ ] All ~120 Scale/generated entities, services, and controllers migrated
- [ ] Reporting subsystem messaging switched from RabbitMQ to Azure Service Bus (`Apex.Reporting.Api` publisher and `Apex.Reporting.Worker` consumer)
- [ ] Hardcoded JWT signing key removed; secret sourced from Azure Key Vault (closes APEX-4412)
- [ ] User passwords hashed with a modern algorithm (bcrypt / Argon2 / ASP.NET Identity default)
- [ ] Real MFA/TOTP verification against a shared secret (replaces the "any 6-digit code" bypass)
- [ ] CORS wildcard replaced with an explicit allow-list per environment
- [ ] `[AllowAnonymous]` audit on all controllers — sensitive endpoints re-secured
- [ ] Hangfire dashboard placed behind authentication
- [ ] Local development runs on both macOS and Windows (using shared Azure SQL — no local DB required)
- [ ] Reverse proxy (e.g. YARP or nginx) routes traffic between legacy and new stacks feature-by-feature during coexistence
- [ ] Deployment target: Azure App Service (Linux) — the current Windows App Service is retired at cutover
- [ ] Playwright E2E test suite kept and extended to run against the new stack
- [ ] New stack achieves ≥70% automated test coverage before legacy is retired
- [ ] Legacy .NET Framework projects and AngularJS/Angular-8 hybrid code fully removed from production at end state

### Out of Scope

- **Adding new business features** — this is a modernization, not a product expansion
- **Redesigning the UI/UX** — the new Angular app reproduces the current UI; visual/interaction changes are deferred
- **Changing business logic or calculations** — premium calculation, rating tables, workflow rules, status transitions, and eligibility logic all behave identically to today
- **Migrating stored procedures / SQL** — the Azure SQL schema, stored procedures (`usp_*`), views, functions, and triggers stay as-is; only the ORM layer changes
- **Broader event-driven refactor** — Azure Service Bus replaces the existing RabbitMQ report-generation queue only; introducing domain events for policy/claim lifecycle is not in scope
- **Moving off SQL Server** — Postgres migration is not in scope; the shared Azure SQL database is the source of truth for both stacks during coexistence and after cutover
- **Local database setup** — developers connect to the shared Azure SQL instance; no LocalDB / Docker SQL is required
- **Migrating away from Azure App Service** — Container Apps / AKS are out of scope; new stack targets Azure App Service Linux

## Context

- **Existing codebase mapped:** `.planning/codebase/` contains STACK.md, ARCHITECTURE.md, STRUCTURE.md, CONVENTIONS.md, TESTING.md, INTEGRATIONS.md, CONCERNS.md — this is the starting reference for every phase.
- **Production status:** live customers depend on the system; feature parity and zero user-visible disruption are non-negotiable.
- **Frontend hybrid state:** AngularJS 1.7.9 is EOL since December 2021; Angular 8 is EOL since 2020. Bower is deprecated. `--openssl-legacy-provider` is required for Angular 8 builds — a compatibility shim signalling end-of-life.
- **Backend platform state:** .NET Framework 4.7.2 mainstream support ended April 2024. Direct upgrade to .NET Core / .NET 10 requires replacing `System.Web`, Web API 2, OWIN/Katana, EF6, and Unity IoC.
- **Security debt is severe:** the codebase map surfaced 9 critical + 19 high-severity issues, including hardcoded JWT signing key (APEX-4412 open since 2019), plaintext password comparison, MFA bypass accepting any 6-digit code, wildcard CORS, and 124 `[AllowAnonymous]` endpoints on sensitive controllers. These must be fixed as part of modernization.
- **Reporting subsystem:** three separate projects (`Apex.Reporting.Core`, `Apex.Reporting.Api`, `Apex.Reporting.Worker`) form an async pipeline over RabbitMQ topic exchange `acip.reports` → queue `q.reports.generate` → routing key `reports.generate`. Only this pipeline moves to Service Bus; scope is intentionally narrow.
- **Existing test surface:** MSTest 2.2.10 backend tests (handwritten fakes, no mocking framework), Karma/Jasmine for AngularJS (many placeholder specs), Playwright 1.49.1 E2E (serial, live-API-dependent, no CI). Playwright suite is worth keeping and extending; Karma specs likely obsolete after Angular consolidation.
- **CI/CD:** no CI configuration exists in the repo today — GitHub Actions / Azure DevOps pipeline needs to be established as part of the modernization.

## Constraints

- **Tech stack (backend):** .NET 10, ASP.NET Core, EF Core, `Microsoft.Extensions.DependencyInjection`, Azure Service Bus SDK — supported and current
- **Tech stack (frontend):** Latest stable Angular (whatever is current when we ship — track releases), Angular CLI, npm — no Bower, no Grunt, no AngularJS
- **Database:** Azure SQL (existing) — schema unchanged; stored procedures unchanged
- **Deployment:** Azure App Service (Linux) — no IIS, no Windows-only APIs
- **Local dev:** must work on macOS and Windows against the shared Azure SQL instance
- **Coexistence:** reverse proxy routes traffic between legacy and new stacks feature-by-feature during migration
- **Compatibility:** feature parity throughout — no user-visible behavior change during or after modernization
- **Security:** all 9 critical + 19 high-severity issues from `.planning/codebase/CONCERNS.md` must be resolved before legacy retirement
- **Testing:** new stack must reach ≥70% automated test coverage before legacy retirement
- **Scope discipline:** no new features, no UI redesign, no business logic changes, no stored procedure migration

## Key Decisions

| Decision | Rationale | Outcome |
|---|---|---|
| Strangler-fig migration | App is in production with real users; big-bang rewrite is too risky. Incremental feature-by-feature cutover with reverse proxy preserves continuity. | — Pending |
| Reverse proxy for coexistence | Lets us cut individual endpoints from legacy to new without frontend awareness; feature-by-feature validation without dual-stack UI. | — Pending |
| Fix security issues as part of modernization | Legacy issues (hardcoded JWT key, plaintext passwords, MFA bypass, wildcard CORS) are severe enough that a fresh stack without them fixed would be irresponsible. Bundled remediation is cheaper than two efforts. | — Pending |
| Latest stable Angular (not pinned) | Track current releases so we don't ship on an already-aging framework version. | — Pending |
| Keep SQL Server + move to EF Core | Data stays on Azure SQL (existing infra, stored procedures unchanged). Only ORM upgrades. Postgres migration adds too much scope. | — Pending |
| Azure App Service (Linux) target | .NET 10 removes `System.Web`/IIS dependency, opening Linux hosting; consistent with cross-platform local dev. | — Pending |
| Local dev against shared Azure SQL | User has SQL Server already set up in Azure; avoids LocalDB (Windows-only) and Docker SQL complexity for developers. | — Pending |
| Azure Service Bus scope limited to existing RabbitMQ usage | Only the report-generation queue migrates; no broader event-driven refactor. Keeps scope tight. | — Pending |

## Evolution

This document evolves at phase transitions and milestone boundaries.

**After each phase transition** (via `/rapidx:transition`):
1. Requirements invalidated? → Move to Out of Scope with reason
2. Requirements validated? → Move to Validated with phase reference
3. New requirements emerged? → Add to Active
4. Decisions to log? → Add to Key Decisions
5. "What This Is" still accurate? → Update if drifted

**After each milestone** (via `/rapidx:complete-milestone`):
1. Full review of all sections
2. Core Value check — still the right priority?
3. Audit Out of Scope — reasons still valid?
4. Update Context with current state

---
*Last updated: 2026-07-31 after initialization*
