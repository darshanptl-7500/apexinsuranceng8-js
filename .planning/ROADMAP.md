# Roadmap: Apex Insurance Modernization

**Created:** 2026-08-01
**Phases:** 8
**Requirements covered:** 79 / 79

## Overview

This roadmap sequences a strangler-fig modernization of a live production insurance platform behind a YARP reverse proxy. The first two phases stand up the new .NET 10 / CI / Key Vault foundation and remediate the severe security debt on the legacy stack — both prerequisites before any user traffic is cut over. Phases 3–4 unlock coexistence (shared RS256 JWT auth and the low-risk self-contained Reporting subsystem cutover, which validates the Service Bus contract before broader use). Phases 5–7 walk the business domains through YARP wave by wave — Policies as the anchor slice that establishes the template, then Core Domains, then Financial+Claims paired with the Scale/generated-code regeneration. Phase 8 consolidates the Angular frontend, closes coverage, and decommissions the legacy stack.

## Phases

### Phase 1: Foundation, CI/CD & Test Infrastructure

**Goal:** Stand up the .NET 10 Clean Architecture skeleton, Key Vault + Managed Identity, GitHub Actions CI, YARP (all routes pointing to legacy), and the xUnit/Playwright/coverage test infrastructure the rest of the milestone will build on.

**Requirements covered:** FND-01, FND-02, FND-03, FND-04, FND-05, FND-06, FND-07, FND-08, FND-09, TST-01, TST-02, TST-03, TST-04, TST-06, TST-07

**Success criteria:**
1. `dotnet build` and `dotnet test` succeed on macOS and Windows against shared Azure SQL, with NetArchTest guarding dependency direction across `Apex.Domain`/`Application`/`Infrastructure`/`Api`
2. GitHub Actions pipeline (OIDC to Azure, no long-lived secrets) builds, runs unit + `WebApplicationFactory`+Testcontainers integration tests, executes upgraded parallelized Playwright suite, publishes coverage artifact, and fails PRs below 70% line coverage
3. YARP is deployed to Azure App Service Linux with all routes forwarding to the legacy stack — no user-visible change vs today
4. Serilog is the only logging stack in the new solution; Key Vault via `Azure.Identity` Managed Identity supplies configuration secrets

**Dependencies:** None

**UI hint:** no

### Phase 2: Security Baseline on Legacy

**Goal:** Close the 9 critical and 19 high-severity security findings on the legacy stack in place — before any endpoint cutover — so remediation lands with drain safety and coexistence-friendly staged rollover (Hangfire persistent first, JWT to Key Vault, Redis-backed MFA state, real TOTP, CORS allow-list, `[AllowAnonymous]` audit, correctness bugs).

**Requirements covered:** SEC-01, SEC-02, SEC-03, SEC-04, SEC-05, SEC-06, SEC-07, SEC-08, SEC-09, SEC-10, SEC-11, SEC-12, SEC-13, SEC-14, SEC-15, SEC-16

**Success criteria:**
1. APEX-4412 closed — JWT signing key sourced from Key Vault; RS256 available via `IssuerSigningKeys` list alongside HS256 for staged rollover
2. Password verification uses PBKDF2 v3 with rehash-on-login; real TOTP MFA (`Otp.NET`) enforced after enrollment grace window; MFA/reset state persisted in TLS-authenticated Redis
3. CORS allow-list enforced per environment; all 124 `[AllowAnonymous]` endpoints either re-secured with `[Authorize]` or covered by a merged ADR; Hangfire dashboard behind admin auth with `Hangfire.SqlServer` persistent storage draining cleanly
4. All Managed Identity replacements in place (no `guest/guest`, no unauthenticated Redis, no `__PASSWORD__` templates); prod `debug="true"` removed; empty catch blocks and silent init suppression eliminated; `CustomerService.Reactivate` and `ClaimService.AmountDue` correctness bugs fixed

**Dependencies:** Phase 1

**UI hint:** yes (MFA enrollment flow surfaces to end users)

### Phase 3: Auth Cutover

**Goal:** Port `/api/auth/*` to the new .NET 10 stack issuing RS256 JWTs signed via Key Vault, with legacy dual-validating so sessions survive routing either direction — unlocking every subsequent domain cutover.

**Requirements covered:** AUTH-01, AUTH-02, AUTH-03, AUTH-04, AUTH-05

**Success criteria:**
1. New stack issues RS256 tokens; legacy stack validates them via `IssuerSigningKeys` list; a user logged in via one stack is accepted by the other
2. Login UX (email/password + MFA) is byte-identical to legacy — no visible change
3. Refresh-token decision (AUTH-04) documented in an ADR; if adopted, `RefreshToken` schema change coordinated with DBA and rolled out under flag
4. YARP is flipped for `/api/auth/*` after dark-traffic parity diff and rollback rehearsal

**Dependencies:** Phase 1, Phase 2

**UI hint:** no (behavior parity — visual unchanged)

### Phase 4: Reporting Subsystem to Service Bus

**Goal:** Migrate the self-contained `Apex.Reporting.Api` + `Apex.Reporting.Worker` pipeline off RabbitMQ onto a single Azure Service Bus queue with duplicate detection and DLQ — a low-risk, whole-slice cutover that validates the Service Bus contract before broader use.

**Requirements covered:** RPT-01, RPT-02, RPT-03, RPT-04, RPT-05, RPT-06, RPT-07

**Success criteria:**
1. `acip.reports.generate` queue is live with duplicate detection + DLQ; publisher (`Apex.Reporting.Api` on .NET 10 minimal host) and consumer (`Apex.Reporting.Worker` `BackgroundService`) authenticate via Managed Identity
2. Report artifacts, triggering endpoints, and latency budget match legacy in production dark-traffic diff
3. `RabbitMQ.Client` package removed from all `.csproj`; RabbitMQ hosting infrastructure decommissioned
4. Peek-lock and `MaxAutoLockRenewalDuration` tuned so long-running report jobs do not lose lock

**Dependencies:** Phase 1

**UI hint:** no

### Phase 5: Anchor Domain Cutover — Policies

**Goal:** Cut the Policy vertical slice end-to-end (Domain → Application → EF Core → Controller → Angular module) as the reference template that proves mapper wiring, EF Core parity, YARP dark-traffic diffing, and rollback rehearsal for every subsequent wave.

**Requirements covered:** POL-01, POL-02, POL-03, POL-04, POL-05, POL-06

**Success criteria:**
1. `Policy`/`PolicyVersion`/`Premium`/`Coverage`/`Risk`/`Product` entities and `PolicyService` (bind/renew/endorse/cancel/quote) pass the legacy MSTest parity suite ported to xUnit
2. `PoliciesController` returns responses byte-identical to legacy in dark-traffic diff; `PremiumCalculator`/`PricingEngine` outputs match exactly
3. YARP `/api/policies/*` routed to new stack after sign-off; rollback rehearsal exercised in staging
4. `RatingHelper` deprecated call sites redirected to `PremiumCalculator`

**Dependencies:** Phase 3

**UI hint:** yes (Policies Angular feature module lights up)

### Phase 6: Core Domains Cutover Wave

**Goal:** Port and cut over Customers, Brokers, Quotes, Submissions, Documents+OCR, Notifications, and Users/Roles/Permissions using the anchor template — parallelizable per domain behind YARP with per-slice parity diff + rollback rehearsal.

**Requirements covered:** COR-01, COR-02, COR-03, COR-04, COR-05, COR-06, COR-07

**Success criteria:**
1. Each domain's controller, service, entities, and Hangfire jobs port with feature parity vs legacy; per-domain parity diff attached to sign-off
2. YARP routes `/api/customers/*`, `/api/brokers/*`, `/api/quotes/*`, `/api/submissions/*`, `/api/documents/*`, `/api/notifications/*`, `/api/users/*` (and roles/permissions) to new stack
3. OCR pipeline ported with simulator flag defaulting to `false` in prod; notification email dispatch runs on migrated Hangfire jobs
4. Rollback rehearsal exercised at least once per domain in staging

**Dependencies:** Phase 5

**UI hint:** yes (wave-by-wave Angular modules follow backend)

### Phase 7: Financial + Claims + Scale Wave

**Goal:** Cut the Financial, Claims, Workflow, and Underwriting slices — where SEC-13's port-correctness fix must land — and simultaneously regenerate the ~120 specialty-line entities/services via the updated code generator so hand-porting effort is compressed into one generator change.

**Requirements covered:** FIN-01, FIN-02, FIN-03, FIN-04, SCA-01, SCA-02, SCA-03

**Success criteria:**
1. Billing/Invoices/Payments/Refunds, Claims + ClaimPayments, Workflow SLA-escalation jobs, and Underwriting Workbench all pass dark-traffic parity vs legacy; SEC-13 `AmountDue` fix verified in ported code path
2. Underwriting Workbench endpoints have no anonymous access (SEC-07 audit outcome applied)
3. Code generator emits against `Apex.Domain`/`Apex.Application` targets; all ~120 specialty-line entities regenerated and building green
4. YARP routes all financial, claims, workflow, underwriting, and generated specialty-line endpoints to the new stack

**Dependencies:** Phase 6

**UI hint:** yes (Billing/Claims/Underwriting Angular modules)

### Phase 8: Frontend Consolidation & Legacy Retirement

**Goal:** Ship the single latest-stable Angular SPA in step with the completed backend waves, close remaining coverage gaps, and delete every legacy .NET Framework / AngularJS / Angular 8 / Bower / Grunt / RabbitMQ artifact from the repo and infrastructure.

**Requirements covered:** FE-01, FE-02, FE-03, FE-04, FE-05, FE-06, FE-07, FE-08, TST-05, RET-01, RET-02, RET-03, RET-04, RET-05, RET-06, RET-07

**Success criteria:**
1. Single Angular app (latest stable, standalone components + signals, esbuild, TS 5.5+, Node 22 LTS) serves every feature module; `ApiService`/auth/session/guards implemented; Bootstrap 5.3 + ng-bootstrap, Chart.js 4 + ng2-charts, date-fns replace legacy libraries; jQuery/Moment removed
2. Jest (or Vitest) replaces Karma/Jasmine; placeholder specs removed; frontend coverage passes the 70% CI gate
3. All `.NET Framework 4.7.2` projects, `src/Web/app/`, `src/Web/ng8/`, `bower_components/`, `karma.conf.js`, `--openssl-legacy-provider`, Grunt, Bower, EF6, Unity, NLog, `RabbitMQ.Client`, `Microsoft.AspNet.*`, `Microsoft.Owin.*` removed from the repository
4. Windows Azure App Service decommissioned; Linux App Service is sole production host; YARP retained as edge or replaced by App Service default routing per ADR; `docs/`, `README.md`, and `.planning/codebase/` regenerated to reflect the new stack

**Dependencies:** Phase 7

**UI hint:** yes (final SPA cutover)

## Requirement Traceability

| Requirement | Phase | Notes |
|---|---|---|
| FND-01 | Phase 1 | Clean Architecture scaffold |
| FND-02 | Phase 1 | MEDI replaces Unity |
| FND-03 | Phase 1 | EF Core hand-aligned mapping |
| FND-04 | Phase 1 | Serilog single stack |
| FND-05 | Phase 1 | Key Vault + Managed Identity |
| FND-06 | Phase 1 | Cross-platform local dev |
| FND-07 | Phase 1 | GitHub Actions OIDC CI |
| FND-08 | Phase 1 | App Service Linux + slots |
| FND-09 | Phase 1 | YARP baseline (all → legacy) |
| SEC-01 | Phase 2 | JWT key → Key Vault (APEX-4412) |
| SEC-02 | Phase 2 | HS256 → RS256 with rollover |
| SEC-03 | Phase 2 | PBKDF2 v3 + rehash-on-login |
| SEC-04 | Phase 2 | Real TOTP MFA |
| SEC-05 | Phase 2 | Redis-backed MFA/reset state |
| SEC-06 | Phase 2 | CORS allow-list per env |
| SEC-07 | Phase 2 | AllowAnonymous audit |
| SEC-08 | Phase 2 | Hangfire dashboard auth |
| SEC-09 | Phase 2 | Hangfire SqlServer persistent (legacy first) |
| SEC-10 | Phase 2 | Redis auth + TLS |
| SEC-11 | Phase 2 | Prod debug removed |
| SEC-12 | Phase 2 | Reactivate copy-paste fix |
| SEC-13 | Phase 2 | AmountDue calc fix (re-verified in Phase 7 port) |
| SEC-14 | Phase 2 | Empty catch blocks fixed |
| SEC-15 | Phase 2 | Fail-fast startup |
| SEC-16 | Phase 2 | Managed Identity everywhere |
| AUTH-01 | Phase 3 | /api/auth/* ported |
| AUTH-02 | Phase 3 | Legacy validates RS256 |
| AUTH-03 | Phase 3 | Login UX preserved |
| AUTH-04 | Phase 3 | Refresh-token ADR |
| AUTH-05 | Phase 3 | Session continuity verified |
| RPT-01 | Phase 4 | Service Bus SDK swap |
| RPT-02 | Phase 4 | Queue + dup detect + DLQ |
| RPT-03 | Phase 4 | Reporting.Api → .NET 10 minimal host |
| RPT-04 | Phase 4 | Reporting.Worker → BackgroundService |
| RPT-05 | Phase 4 | Managed Identity to SB |
| RPT-06 | Phase 4 | Parity verified |
| RPT-07 | Phase 4 | RabbitMQ removed |
| POL-01 | Phase 5 | Policy entities modeled |
| POL-02 | Phase 5 | PolicyService ported |
| POL-03 | Phase 5 | PoliciesController ported |
| POL-04 | Phase 5 | Premium/Pricing ported unchanged |
| POL-05 | Phase 5 | YARP flip after parity |
| POL-06 | Phase 5 | Rollback rehearsal |
| COR-01 | Phase 6 | Customers cutover |
| COR-02 | Phase 6 | Brokers cutover |
| COR-03 | Phase 6 | Quotes cutover |
| COR-04 | Phase 6 | Submissions cutover |
| COR-05 | Phase 6 | Documents + OCR |
| COR-06 | Phase 6 | Notifications + email |
| COR-07 | Phase 6 | Users/Roles/Permissions |
| FIN-01 | Phase 7 | Billing/Invoices/Payments/Refunds |
| FIN-02 | Phase 7 | Claims + ClaimPayments |
| FIN-03 | Phase 7 | Workflow + SLA escalation |
| FIN-04 | Phase 7 | Underwriting Workbench |
| SCA-01 | Phase 7 | Generator retargeted |
| SCA-02 | Phase 7 | 120 entities regenerated |
| SCA-03 | Phase 7 | Generated controllers routed |
| FE-01 | Phase 8 | Angular scaffold |
| FE-02 | Phase 8 | ApiService + interceptors |
| FE-03 | Phase 8 | Auth/session/guards |
| FE-04 | Phase 8 | Bootstrap 5.3 + ng-bootstrap |
| FE-05 | Phase 8 | Chart.js 4 + ng2-charts |
| FE-06 | Phase 8 | date-fns; jQuery removed |
| FE-07 | Phase 8 | Wave-by-wave modules |
| FE-08 | Phase 8 | YARP URL-prefix routing |
| TST-01 | Phase 1 | xUnit + Moq + FluentAssertions |
| TST-02 | Phase 1 | WebApplicationFactory + Testcontainers |
| TST-03 | Phase 1 | Playwright upgrade + parallel |
| TST-04 | Phase 1 | Deterministic seed fixtures |
| TST-05 | Phase 8 | Jest/Vitest for Angular |
| TST-06 | Phase 1 | ≥70% coverage gate |
| TST-07 | Phase 1 | Coverage artifact per PR |
| RET-01 | Phase 8 | .NET Framework projects removed |
| RET-02 | Phase 8 | AngularJS + Angular 8 removed |
| RET-03 | Phase 8 | Grunt/Bower/Karma removed |
| RET-04 | Phase 8 | EF6/Unity/NLog/RabbitMQ/OWIN packages removed |
| RET-05 | Phase 8 | Windows App Service decommissioned |
| RET-06 | Phase 8 | YARP edge decision |
| RET-07 | Phase 8 | Docs regenerated |

## Coverage Check

- Total v1 requirements: 79
- Mapped: 79
- Unmapped: 0

(Note: the requirements traceability header in REQUIREMENTS.md previously stated 74 total; the actual enumerated v1 items count 79 — the count is corrected here and in REQUIREMENTS.md.)
