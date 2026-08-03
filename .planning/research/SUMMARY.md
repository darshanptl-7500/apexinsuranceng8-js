# SUMMARY — Apex Insurance Modernization
_Synthesis of STACK, FEATURES, ARCHITECTURE, PITFALLS — 2026-07-31_

## Overview

Apex Insurance is a brownfield production platform on .NET Framework 4.7.2 (Web API 2 + OWIN + Unity + EF6) with an AngularJS 1.7.9 / Angular 8 hybrid frontend, RabbitMQ report bus, and no CI. This milestone modernizes onto **.NET 10 (LTS) + latest-stable Angular + Azure Service Bus + Azure App Service Linux** using a **strangler-fig** pattern behind a **YARP reverse proxy** — no schema changes, no new business features, feature parity is the acceptance bar. Nine critical and 19 high security findings must be closed on the new stack before legacy retirement, and CI must be established from zero. Azure SQL, all stored procedures, and rating logic remain untouched.

## Stack Recommendations

- **Backend runtime**: .NET 10.0.x LTS, ASP.NET Core 10, Kestrel on App Service Linux, controller-based (not Minimal APIs) for the mechanical port
- **ORM**: EF Core 10 with `Microsoft.EntityFrameworkCore.SqlServer` 10.x, hand-aligned `IEntityTypeConfiguration<T>` mapping (no migrations against existing schema)
- **DI**: `Microsoft.Extensions.DependencyInjection` 10 (retire Unity); optional Scrutor 5 for assembly scanning
- **Mapping**: AutoMapper 15 with DI extensions 15 (injected `IMapper`, no static); Mapperly for greenfield
- **Auth**: `Microsoft.AspNetCore.Authentication.JwtBearer` 10; move HS256 → **RS256** with signing key in Key Vault
- **Password/MFA**: ASP.NET Identity `PasswordHasher<T>` (PBKDF2 v3) with rehash-on-login; **Otp.NET 1.4** + QRCoder 1.6 for real TOTP
- **Messaging**: `Azure.Messaging.ServiceBus` 7.19 (queue, not topic) via `Azure.Identity` 1.13 Managed Identity
- **Secrets**: `Azure.Security.KeyVault.Secrets/Keys` 4.7 + `Azure.Extensions.AspNetCore.Configuration.Secrets` 1.4
- **Background jobs**: Hangfire.AspNetCore 1.8 + Hangfire.SqlServer 1.8 (persistent; dashboard behind admin auth)
- **Logging**: Serilog.AspNetCore 8 via `Microsoft.Extensions.Logging` (drop NLog); OpenTelemetry + App Insights sink
- **Reverse proxy**: **YARP 2.2** on its own App Service Linux; optional Azure Front Door at the edge for WAF/TLS
- **Frontend**: Angular 20.x LTS (verify latest at build start), standalone components + signals, esbuild, TypeScript 5.5+, Node 22 LTS
- **UI**: Bootstrap 5.3 + ng-bootstrap 17; drop jQuery, Bower, Grunt, Moment.js, Karma; date-fns 4, Chart.js 4 + ng2-charts 6
- **Testing**: xUnit 2.9 + Moq 4.20.72+ + FluentAssertions 7 + Testcontainers 3 + `WebApplicationFactory<T>`; Jest 29 (or Vitest 2) for Angular; keep Playwright (upgrade to 1.5x)
- **CI/CD**: GitHub Actions with OIDC federated identity to Azure (no long-lived secrets), ZIP deploy + deployment slots
- **JSON**: `System.Text.Json` (camelCase, `JsonStringEnumConverter`, `NumberHandling.AllowReadingFromString`); Newtonsoft only for narrow compatibility

## Architecture at a Glance

Target end-state is **Clean Architecture** (`Apex.Domain` → `Apex.Application` → `Apex.Infrastructure` → `Apex.Api`) with dependency direction enforced by NetArchTest. During migration, YARP fronts both stacks against the same Azure SQL DB with shared JWT (RS256 via Key Vault). One new Angular SPA is routed by URL prefix alongside the legacy SPA — no ngUpgrade bridging, no micro-frontends. Reporting subsystem is self-contained and cuts to Service Bus first as a low-risk contract validator.

```
                    Azure Front Door (TLS/WAF, optional)
                                 |
                          YARP (App Service Linux)
                        /         |          \
                       /          |           \
        Legacy .NET Fx 4.7.2   New .NET 10    Angular latest (static)
        IIS + Web API 2        Kestrel        + legacy AngularJS SPA
        EF6 / Unity / OWIN     EF Core 10     (routed per URL prefix)
                       \          |           /
                        \         |          /
                          Azure SQL (ApexDb — shared schema)
                          Redis (Azure Cache) — MFA/reset state
                          Azure Service Bus — acip.reports queue
                          Azure Key Vault — all secrets, RSA JWT key
```

## Deliverables

### Table Stakes (10 items — legacy retirement blockers)
- **TS-1..TS-3**: Full feature parity, .NET 10 backend port, EF Core replacing EF6 (schema unchanged)
- **TS-4..TS-6**: Consolidate frontend on Angular latest; cut RabbitMQ → Service Bus (reporting only); migrate ~120 Scale/generated entities via regeneration
- **TS-7..TS-8**: Cross-platform local dev (macOS + Windows) against Azure SQL; deploy to App Service Linux
- **TS-9..TS-10**: GitHub Actions CI/CD from zero; YARP reverse proxy for feature-by-feature cutover

### Security Remediation (12 items — from CONCERNS.md 9 critical + 19 high)
- **SR-1**: JWT signing key → Key Vault RS256 (APEX-4412, open since 2019)
- **SR-2/SR-3**: Real password hashing (PBKDF2 v3, rehash-on-login) + real TOTP MFA (replaces "any 6-digit code")
- **SR-4/SR-5**: Explicit per-env CORS allow-list; audit all 124 `[AllowAnonymous]` endpoints
- **SR-6/SR-7**: Hangfire dashboard behind admin auth + SQL persistent storage
- **SR-8/SR-9**: Fix `CustomerService.Reactivate()` copy-paste and `ClaimService.AmountDue` payment-subtraction bugs
- **SR-10/SR-11/SR-12**: Prod debug off; Redis auth+TLS; eliminate default creds — Managed Identity everywhere

### Quality / Coverage (5 items)
- **Q-1**: ≥70% coverage enforced in CI (backend + frontend)
- **Q-2**: Playwright E2E ported, parallelized, extended, deterministic seed
- **Q-3**: xUnit + Moq/NSubstitute replacing MSTest 2.2 + handwritten fakes
- **Q-4**: Real integration tests via `WebApplicationFactory<T>` + Testcontainers against SQL
- **Q-5**: All test tiers gated in CI; secrets via OIDC; artifact management for Playwright traces

## Top 10 Pitfalls to Actively Avoid

1. **[Critical] Rotating JWT key at cutover breaks every session** — stage rollover via `IssuerSigningKeys` list (current + previous); coordinate with SR-1/SR-2/SR-3
2. **[Critical] EF Core lazy-loading gap causes N+1 or NREs** — do NOT enable `UseLazyLoadingProxies`; add explicit `.Include(...)` per query; log query counts in dev
3. **[Critical] EF Core running migrations against existing Azure SQL** — schema is authoritative in `/database/`; scaffold once, hand-align, never `EnsureCreated` or auto-migrate
4. **[Critical] Password/MFA hard cutover locks out 100% of users** — dual-path verify + rehash-on-login; TOTP enrollment grace window before enforcement
5. **[Critical] `HttpContext.Current` and `System.Web.*` leaks** — grep-and-abstract behind `ICurrentUser`; do not sprinkle `IHttpContextAccessor`
6. **[Critical] Preserving `[AllowAnonymous]` on 124 endpoints on new stack** — default `[Authorize]` at base controller; every anon endpoint requires an ADR
7. **[Critical] Copy-porting SR-8/SR-9 correctness bugs (`Reactivate` calls `Suspend`, `AmountDue = TotalAmount`)** — fix during port, not "later"
8. **[Critical] Hangfire in-flight jobs lost at cutover** — install `Hangfire.SqlServer` on legacy first, drain, then flip
9. **[Critical] Global soft-delete query filter changes report/audit semantics** — enable per-entity only after per-endpoint parity check; use `IgnoreQueryFilters()` where deleted rows were intentional
10. **[High] RabbitMQ topic ported as SB topic wastes complexity + 256KB message limit** — use a single Service Bus **queue** (not topic), enable duplicate detection + DLQ at creation, claims-check pattern if payloads exceed ~200KB

**Runners-up worth flagging in phase plans**: Guid PK non-sequential defaults (fragment clustered indexes — use `NEWSEQUENTIALID()`); Newtonsoft → System.Text.Json date/enum/number shape drift; Bootstrap 3 markup renders broken on BS5; UI-Router hash URLs vs Angular path routing (keep `HashLocationStrategy` during transition); `.ToList()` full-table reads holding async connections; `CustomerGodController` 800-line port; empty catch blocks and swallowed init exceptions in `Startup.cs`.

## Suggested Phase Structure

1. **Foundation & CI** — Stand up GitHub Actions, YARP host (all routes → legacy initially), Serilog-only, Key Vault + Managed Identity, .NET 10 solution skeleton (Clean Architecture with NetArchTest guardrails), scaffold `Apex.Domain`/`Application`/`Infrastructure`/`Api`, hand-align EF Core mapping to existing schema, Service Bus emulator wired for local dev
2. **Security baseline on legacy** — Add `Hangfire.SqlServer` to **legacy first** (drain safety), move JWT secret to Key Vault (still HS256), Redis auth+TLS, migrate MFA/reset state out of static in-memory into Redis, build password dual-hash + TOTP enrollment flow, close CORS to explicit allow-list. Must complete before any endpoint cutover.
3. **Auth cutover** — Port `/api/auth/*` to new stack, issue RS256 tokens signed by Key Vault key; patch legacy stack to also validate RS256 (dual validation via `IssuerSigningKeys`). Unlocks every subsequent cutover.
4. **Reporting subsystem** — Full slice: `Apex.Reporting.Api` publisher + `Apex.Reporting.Worker` consumer on Service Bus queue (duplicate detection, DLQ, peek-lock with `MaxAutoLockRenewalDuration` tuned). Self-contained; validates SB contract before it's used elsewhere.
5. **Anchor domain — Policies** — First business vertical slice end-to-end (Domain entity → Application service → EF Core repo → controller → Angular feature module). Validates mapper wiring, EF Core parity, YARP dark-traffic diffing, rollback rehearsal. Establishes the template for waves 6–8.
6. **Core domains wave** — Customers, Brokers, Quotes, Submissions, Documents+OCR, Notifications. Tests co-ported per slice; Hangfire jobs migrated as needed.
7. **Financial + Claims wave** — Billing, Invoices, Payments, Refunds together (SR-9 fix lands here); then Claims + Claim Payments; then Workflow + Underwriting Workbench.
8. **Scale/Generated bulk wave** — Regenerate ~120 specialty-line controllers/services via updated code generator against new interfaces; one generator change replaces 120 hand-ports.
9. **Frontend consolidation & legacy retirement** — Angular feature modules grow with each backend wave; final wave deletes AngularJS + Angular 8 hybrid, Bower, Grunt, `--openssl-legacy-provider`. Retire Windows App Service, IIS, EF6, Unity, NLog, RabbitMQ. YARP either stays as edge or is replaced by App Service default routing.

Every phase 3–8 includes: **dark-traffic parity diff → business owner sign-off → rollback rehearsal → proxy flip → observe → decommission legacy slice**. No blank-cheque cutovers.

## Confidence & Unknowns

### High confidence (lock in during planning)
- .NET 10 LTS / EF Core 10 / MEDI / Serilog / JwtBearer / Azure.Messaging.ServiceBus / Key Vault SDK / Hangfire 1.8 + SqlServer / YARP as the strangler-fig proxy / Clean Architecture layout
- Retire: NLog, Unity, AutoMapper static, Newtonsoft default, Bower, Grunt, Karma, Moment, jQuery, `Microsoft.AspNet.*`, `Microsoft.Owin.*`, EF6
- Strategy: greenfield Angular app + URL-routed proxy (NOT ngUpgrade); single SB queue (NOT topic) for reporting; RS256 via Key Vault with staged rollover; PBKDF2 v3 with rehash-on-login; dual-validate JWT during coexistence

### Medium confidence (verify at build start)
- Exact Angular major (20 vs 22) — run `npm view @angular/core version` on the day; approach unchanged
- xUnit v3 GA vs v2.9 for .NET 10 — check current stable
- AutoMapper 15 licensing acceptable to org vs pivot to Mapperly-only — org call
- FluentAssertions pinned to v7 (v8+ requires commercial license)
- Worker Service host: Azure Container App vs App Service WebJob — same code, deployment call
- GitHub Actions vs Azure DevOps — org preference dominates

### Unknowns to discover during planning
- Whether SignalR / WebSockets are in the current stack (audit `Global.asax.cs` / `Startup.cs`) — impacts proxy config
- Actual reporting message payload size distribution — determines Standard vs Premium SB SKU and whether claims-check is required
- Ordering guarantees the reporting worker relies on — determines whether SB sessions must be enabled at queue creation (not addable later)
- Reporting business calendar (quarter/month-end windows) — blocks deploy scheduling
- `PendingUnderwriting` enum vs DB reality — resolve during Foundation (add DB value or drop code value; do not defer)
- Full inventory of `HttpContext.Current`, `System.Web.*`, `ConfigurationManager.AppSettings` call sites — grep during Foundation
- Bower dependency inventory and replacement targets (Chart.js API delta especially)
- Whether refresh tokens are needed pre-cutover (adds `RefreshToken` table — schema addition requires DBA coordination)
- Local-dev Azure SQL firewall / IP allow-list strategy for macOS + Windows developers

**Reference research**: `.planning/research/STACK.md`, `FEATURES.md`, `ARCHITECTURE.md`, `PITFALLS.md`. Codebase-specific concerns catalogued in `.planning/codebase/CONCERNS.md` and `.planning/codebase/CONVENTIONS.md`.
