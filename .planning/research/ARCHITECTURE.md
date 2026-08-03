# Target & Transition Architecture — Apex Insurance Modernization
_Last updated: 2026-07-31_
_Milestone: SUBSEQUENT (brownfield, in production). Strategy: strangler-fig with reverse proxy._

This document prescribes the target end-state architecture and the transition architecture the platform will run under during the migration. It is authoritative for phase planning: every phase must be reconcilable with the topology and boundaries described here.

---

## 1. Target Architecture (End State)

### 1.1 High-level topology

```
                ┌───────────────────────────────────────────────────────────┐
                │                       Azure Front Door                    │
                │             (TLS, WAF, global routing — optional)         │
                └───────────────────────────┬───────────────────────────────┘
                                            │
                                 ┌──────────▼──────────┐
                                 │  Angular SPA (App   │
                                 │  Service Linux,     │
                                 │  static hosting)    │
                                 └──────────┬──────────┘
                                            │  XHR / fetch (JWT Bearer)
                                            │
                          ┌─────────────────▼──────────────────┐
                          │  Apex.Api  (ASP.NET Core .NET 10)  │
                          │  Azure App Service (Linux, Kestrel)│
                          └──┬─────────────┬─────────────┬─────┘
                             │             │             │
        ┌────────────────────▼─┐   ┌───────▼──────┐   ┌──▼─────────────────────┐
        │ Azure SQL (ApexDb)   │   │ Redis Cache  │   │ Azure Service Bus      │
        │ existing schema      │   │ (Azure)      │   │ topic: acip.reports    │
        │ EF Core 10           │   │              │   │ sub:   reports-generate│
        └──────────────────────┘   └──────────────┘   └────────────┬───────────┘
                                                                   │
                                          ┌────────────────────────▼──────────┐
                                          │ Apex.Reporting.Api  (App Service) │
                                          │ Apex.Reporting.Worker (Worker Svc │
                                          │   or App Service, .NET 10)        │
                                          └───────────────────────────────────┘

                          ┌─────────────────────────────┐
                          │  Azure Key Vault            │
                          │  (JWT signing key, DB conn, │
                          │   Service Bus, Redis, OCR,  │
                          │   Payment, SMTP secrets)    │
                          └─────────────────────────────┘
```

All web/API tiers run on **Azure App Service Linux** (containerized or code-deploy). No IIS. All secrets are pulled from **Azure Key Vault** via Managed Identity — nothing in `appsettings.*.json` in production.

### 1.2 Target backend — solution layout (Clean Architecture)

Rationale: the legacy is N-tier with lateral leaks (Business layer touches `ApexDbContext` directly, `MapperConfig.GetMapper()` static, duplicate `UnityConfig`). Clean Architecture with strict downward dependency gives us the boundaries we lack today, without changing behavior.

```
ApexInsurance.sln
├── src/
│   ├── Apex.Api/                     # ASP.NET Core Web API host
│   │   ├── Program.cs                # Kestrel, DI, middleware pipeline
│   │   ├── Controllers/
│   │   │   ├── Core/                 # Policies, Customers, Claims, Brokers, Quotes, ...
│   │   │   ├── Workbench/            # BillingWorkbench, UnderwritingWorkbench, ...
│   │   │   ├── Scale/                # ~30 specialty-line controllers
│   │   │   └── Generated/            # ~120 auto-generated CRUD controllers
│   │   ├── Filters/                  # JwtAuth (fallback), Exception handlers
│   │   ├── Middleware/               # Correlation, error, audit
│   │   └── Configuration/            # Options binding, health checks
│   │
│   ├── Apex.Application/             # Use-case orchestration (was "Business")
│   │   ├── Abstractions/             # IPolicyService, ICustomerService, ...
│   │   ├── Services/                 # PolicyService, ClaimService, PricingEngine
│   │   ├── DTOs/                     # PolicyDto, ClaimDto, generated DTOs
│   │   ├── Mapping/                  # AutoMapper profiles (injected IMapper only)
│   │   ├── Results/                  # Result / Result<T> pattern preserved
│   │   ├── Validation/               # FluentValidation validators
│   │   └── Scale/  Generated/        # migrated Scale services
│   │
│   ├── Apex.Domain/                  # Entities, enums, domain exceptions
│   │   ├── Entities/                 # Policy, Claim, Customer, ..., BaseEntity
│   │   ├── Enums/                    # PolicyStatus, ClaimStatus, ...
│   │   ├── Exceptions/               # ApexException, NotFoundException, ValidationException
│   │   └── Constants/                # AppConstants (no secrets)
│   │
│   ├── Apex.Infrastructure/          # EF Core, external adapters, cross-cutting
│   │   ├── Persistence/
│   │   │   ├── ApexDbContext.cs      # EF Core DbContext — same schema as EF6
│   │   │   ├── Configurations/       # IEntityTypeConfiguration<T> per entity
│   │   │   ├── Repositories/         # Generic + specific repositories
│   │   │   └── Interceptors/         # SaveChanges audit interceptor
│   │   ├── Auth/                     # JwtTokenService (Key Vault key), PasswordHasher, TotpService
│   │   ├── Caching/                  # RedisCacheService (default), Memory fallback
│   │   ├── Messaging/                # ServiceBusPublisher / ServiceBusProcessor
│   │   ├── Logging/                  # Serilog sinks (single stack)
│   │   ├── Jobs/                     # Hangfire jobs (SQL storage)
│   │   ├── Integrations/             # RatingEngine, ClaimsTpa, Ocr, PaymentGateway, BrokerPortal clients
│   │   └── DependencyInjection.cs    # AddApexInfrastructure() extension
│   │
│   ├── Apex.Reporting.Core/          # Shared reporting contracts (Service Bus messages, ReportStore, AcipReportBuilder)
│   ├── Apex.Reporting.Api/           # ASP.NET Core minimal API — publishes to Service Bus
│   └── Apex.Reporting.Worker/        # .NET 10 Worker Service — Service Bus processor
│
├── frontend/apex-web/                # Angular latest-stable SPA
└── tests/                            # xUnit + Testcontainers + Playwright
```

**Project references (enforced by `Directory.Build.props` + `Microsoft.CodeAnalysis.PublicApiAnalyzers`):**

```
Apex.Api           → Apex.Application, Apex.Infrastructure (composition root only)
Apex.Application   → Apex.Domain
Apex.Infrastructure→ Apex.Application, Apex.Domain
Apex.Domain        → (no dependencies except BCL)
Apex.Reporting.*   → Apex.Reporting.Core (Api/Worker), independent of main API
```

**Key structural changes vs. legacy:**

| Legacy | Target |
|---|---|
| Business → Repositories → EF6 DbContext | Application → IRepository (Domain) → EF Core (Infrastructure) |
| Business layer directly used `ApexDbContext` | Only Infrastructure references `ApexDbContext` |
| `MapperConfig.GetMapper()` static | Injected `IMapper` (AutoMapper 13+) |
| Unity IoC (duplicated in two places) | `Microsoft.Extensions.DependencyInjection` — one `AddApexApplication()` + `AddApexInfrastructure()` |
| NLog + Serilog dual | Serilog only via `Microsoft.Extensions.Logging` |
| Hangfire in-process/thread-pool fallback | Hangfire with **SQL Server storage** required (fail startup if not configured) |
| JWT hardcoded key | Key Vault-sourced RSA signing key; asymmetric option enabled for future federation |
| Wildcard CORS | Explicit allow-list per environment via `IOptions<CorsOptions>` |

### 1.3 Target frontend — Angular application

Rationale: legacy is AngularJS 1.7.9 (EOL 2021) + Angular 8 (EOL 2020) with an ngUpgrade hybrid. A single-tree app on latest-stable Angular is prescribed. Micro-frontends are **not** recommended — cost outweighs benefit for a single-team platform where the goal is consolidation, not federation.

```
frontend/apex-web/
├── src/app/
│   ├── core/                       # Singleton services (once-only)
│   │   ├── auth/                   # AuthService, TokenInterceptor, RoleGuard
│   │   ├── http/                   # ApiClient, ErrorInterceptor, CorrelationInterceptor
│   │   ├── config/                 # environment binding
│   │   └── layout/                 # AppShell, Nav, TopBar
│   ├── shared/                     # Reusable dumb components, pipes, directives
│   │   ├── ui/                     # Buttons, tables, forms — no business logic
│   │   ├── pipes/
│   │   └── directives/
│   ├── features/                   # Feature modules — lazy-loaded via router
│   │   ├── policies/               # smart components, feature services, models, routes
│   │   ├── claims/
│   │   ├── customers/
│   │   ├── brokers/
│   │   ├── quotes/
│   │   ├── submissions/
│   │   ├── billing/
│   │   ├── underwriting/
│   │   ├── workflow/
│   │   ├── documents/
│   │   ├── reporting/              # embeds Reporting SPA or replaces it
│   │   ├── admin/                  # users, roles, feature flags, integrations
│   │   └── scale/                  # generated specialty-line screens
│   ├── app.config.ts               # standalone bootstrap, providers
│   └── app.routes.ts
├── angular.json                    # Angular CLI only (no Grunt)
├── package.json                    # npm only (no Bower)
└── e2e/                            # Playwright suite (kept & extended)
```

**Conventions:**
- Standalone components + signals (Angular 17+ style).
- Feature routes are lazy loaded; the shell is < 200 KB gzipped.
- HTTP layer uses a single `ApiClient` that reads a runtime `apiBaseUrl` config so we can flip target hosts without a rebuild (needed during transition).
- `AuthService` stores JWT in memory + refresh token in `httpOnly` cookie (fixes today's `localStorage` exposure).

### 1.4 Deployment topology (Azure)

| Concern | Azure resource | Notes |
|---|---|---|
| API host | Azure App Service (Linux) — `apex-api-<env>` | .NET 10 code deploy or container image. Managed Identity assigned. |
| Reporting API | Azure App Service (Linux) — `apex-reporting-api-<env>` | Separate plan, scales independently. |
| Reporting Worker | Azure App Service (Linux, WebJob) OR Azure Container App | .NET 10 Worker Service; horizontally scalable. |
| Frontend | Azure App Service (Linux) static, or Azure Static Web Apps | Serves compiled Angular bundle + `assets/config.json`. |
| Reverse proxy (transition) | Azure App Service Linux — `apex-edge-<env>` running YARP | Only exists during migration; retired at cutover. |
| Database | Azure SQL — `acip-sql-server.database.windows.net/ApexInsurance` | Existing. Schema unchanged. Firewall + Private Endpoint. |
| Cache | Azure Cache for Redis (Standard C1+) | Replaces localhost:6379. Referenced by both stacks during coexistence. |
| Messaging | Azure Service Bus (Standard, upgrade to Premium if throughput warrants) | Replaces RabbitMQ. |
| Secrets | Azure Key Vault | JWT key, DB connection string, SB conn string, Redis, OCR API key, SMTP creds, payment gateway creds. |
| Logs / Traces | Application Insights + Log Analytics | Serilog sink → App Insights; OpenTelemetry ASP.NET Core auto-instrumentation. |
| CI/CD | GitHub Actions or Azure DevOps | Build → test → deploy per environment; slot swap for App Service. |

**Environments:** `dev`, `test`, `staging`, `prod` — same topology, sized differently. Staging is a full pre-cutover mirror used to validate the reverse-proxy routing table before promoting.

### 1.5 Service Bus topology (replaces RabbitMQ)

The legacy `acip.reports` topic exchange + `q.reports.generate` queue + `reports.generate` routing key maps directly to Service Bus:

| RabbitMQ | Azure Service Bus |
|---|---|
| Exchange `acip.reports` (topic, durable) | **Topic** `acip.reports` (partitioning off, duplicate detection on, TTL 24h) |
| Queue `q.reports.generate` (durable) | **Subscription** `reports-generate` on topic `acip.reports` |
| Routing key `reports.generate` | **Subscription rule** `SqlFilter: sys.Label = 'reports.generate'` (or `subject` in AMQP terms) |
| DeliveryMode=2 persistent | Standard Service Bus messages are persistent by default |
| `AutomaticRecoveryEnabled=true` | `ServiceBusProcessor` auto-reconnect via SDK |
| Publisher: `Apex.Reporting.Api` `RabbitTopology.PublishGenerate()` | `IReportEventPublisher.PublishAsync(ReportGenerateMessage)` — Infrastructure adapter using `ServiceBusSender` |
| Consumer: `Apex.Reporting.Worker` | Worker Service using `ServiceBusProcessor` with `MaxConcurrentCalls` tuned to instance count |

**Additions:**
- Dead-letter queue enabled on the subscription (Service Bus provides one automatically); Worker retries with exponential backoff; poison messages go to DLQ.
- `Aspire.Azure.Messaging.ServiceBus` or `Azure.Messaging.ServiceBus` (12.x) SDK, not `Microsoft.Azure.ServiceBus` (legacy).
- Message contract (`ReportGenerateMessage`) stays byte-identical to today — JSON via `System.Text.Json` — so a message can be published on RabbitMQ and processed on Service Bus during changeover if we choose dual-write for one release.

---

## 2. Transition Architecture (During Migration)

### 2.1 Reverse proxy layer — YARP

**Recommendation: YARP** (Yet Another Reverse Proxy) hosted on Azure App Service Linux. Rationale:
- First-party Microsoft library, .NET 10 native, minimal moving parts.
- Config-driven route table hot-reloadable from Key Vault or App Configuration.
- Preserves the JWT `Authorization` header end-to-end (no re-authentication at the edge).
- Sidecar-free — no nginx / envoy operational overhead.

**Topology during coexistence:**

```
                          ┌────────────────────────┐
                          │  Browser (Angular SPA) │
                          └──────────┬─────────────┘
                                     │
                              ┌──────▼───────┐
                              │   YARP edge  │
                              │  (App Service)│
                              └───┬──────┬───┘
                                  │      │
              ┌───────────────────┘      └────────────────────┐
              │                                                │
     ┌────────▼─────────┐                            ┌─────────▼──────────┐
     │ Legacy Apex.Api  │                            │ New Apex.Api       │
     │ .NET Fx 4.7.2    │                            │ .NET 10 / Kestrel  │
     │ IIS (Windows     │                            │ Azure App Service  │
     │ App Service —    │                            │ (Linux)            │
     │ retired at       │                            │                    │
     │ cutover)         │                            │                    │
     └────────┬─────────┘                            └─────────┬──────────┘
              │                                                │
              └──────────────────┐    ┌────────────────────────┘
                                 │    │
                        ┌────────▼────▼─────────┐
                        │  Azure SQL — ApexDb   │
                        │  (shared, unchanged)  │
                        └───────────────────────┘
```

### 2.2 Reverse-proxy routing rules

The routing table is authored per feature migration wave. YARP `appsettings.json` (loaded from Azure App Configuration for hot-reload):

```jsonc
{
  "ReverseProxy": {
    "Routes": {
      // === Routes migrated to new .NET 10 stack (grow over time) ===
      "policies-new":    { "ClusterId": "new-api",    "Match": { "Path": "/api/policies/{**catch-all}" } },
      "customers-new":   { "ClusterId": "new-api",    "Match": { "Path": "/api/customers/{**catch-all}" } },
      "auth-new":        { "ClusterId": "new-api",    "Match": { "Path": "/api/auth/{**catch-all}" } },
      "health-new":      { "ClusterId": "new-api",    "Match": { "Path": "/api/health" } },

      // === Routes still on legacy (default fallback) ===
      "claims-legacy":       { "ClusterId": "legacy-api", "Match": { "Path": "/api/claims/{**catch-all}" } },
      "underwriting-legacy": { "ClusterId": "legacy-api", "Match": { "Path": "/api/underwriting/{**catch-all}" } },
      "scale-legacy":        { "ClusterId": "legacy-api", "Match": { "Path": "/api/scale/{**catch-all}" } },
      // ... all remaining /api/* controllers ...

      "spa": { "ClusterId": "spa", "Match": { "Path": "/{**catch-all}" } }
    },
    "Clusters": {
      "new-api":    { "Destinations": { "d1": { "Address": "https://apex-api-prod.azurewebsites.net/" } } },
      "legacy-api": { "Destinations": { "d1": { "Address": "https://apex-legacy-api-prod.azurewebsites.net/" } } },
      "spa":        { "Destinations": { "d1": { "Address": "https://apex-web-prod.azurewebsites.net/" } } }
    }
  }
}
```

**Migration cadence per endpoint:**
1. Endpoint built on new stack; contract-tested against legacy.
2. YARP rule flipped in staging → smoke tests.
3. Rule flipped in prod behind a feature flag (percentage-based traffic split via YARP `LoadBalancingPolicy` weighted destinations — 10% → 50% → 100%).
4. Old endpoint deleted from legacy at end of milestone.

### 2.3 Shared session — JWT across stacks

Both stacks must accept the same JWT so a user can hit `/api/policies` (new) and `/api/claims` (legacy) in the same session.

**Strategy — issuer/audience/key aligned:**

| Field | Value (both stacks) |
|---|---|
| `iss` | `apex-insurance` |
| `aud` | `apex-api` |
| Algorithm | **RS256** (asymmetric) once new stack is up — see below |
| Public key | Published via Key Vault; both stacks pull at startup and cache |
| Claims | `sub` (UserId), `name`, `role[]`, `apex_platform` (unchanged) |
| Lifetime | 480 minutes (existing) |

**Migration steps for signing key:**
1. New stack issues **RS256** tokens signed with a Key Vault RSA key (fixes APEX-4412).
2. Legacy stack is patched (small, targeted change to `JwtTokenService`) to **validate** RS256 tokens using the same Key Vault public key, in addition to its current HS256 validation. It still issues HS256 in the meantime.
3. Auth endpoint (`/api/auth/login`) is one of the first migrated routes — from that flip forward, all new tokens are RS256.
4. HS256 legacy tokens naturally expire within 8 hours; after that, only RS256 tokens exist.
5. Legacy HS256 validation code removed at cutover.

**Refresh tokens:** stored in the DB (`RefreshToken` table added — same schema for both stacks). New stack owns issuance; legacy stack only accepts and validates access tokens.

### 2.4 Shared database — EF6 & EF Core against one schema

Both stacks target the **same Azure SQL database, same schema, same stored procedures**. Rules:

1. **No schema changes without a compatibility contract.** Any DDL migration must (a) be backwards compatible for the still-running legacy stack, and (b) be applied via `dotnet ef migrations bundle` OR a hand-written script in `database/schema/` — never both against the same object.
2. **Migration ownership transfers at cutover.** During coexistence, DDL is authored by hand (as today) so EF6 doesn't get surprised. Post-cutover, EF Core owns migrations.
3. **EF Core model configuration must mirror EF6 exactly.** `ApexDbContext` in `Apex.Infrastructure/Persistence` uses `IEntityTypeConfiguration<T>` classes; column names, types, indexes, defaults, and foreign keys are pinned to what SQL Server already has. Verified by a startup diagnostic that reads `INFORMATION_SCHEMA` and compares.
4. **Soft delete filter** (`IsDeleted = 0`) is applied as a global query filter in EF Core — consistently, unlike the legacy inconsistent application.
5. **Concurrent writes:** both stacks write to the same tables. `RowVersion` columns are added where missing to enable optimistic concurrency; where absent, we rely on the fact that individual endpoints live on one stack at a time (owned by whichever stack the reverse-proxy routes to).
6. **Stored procedures unchanged.** EF Core calls them via `FromSqlRaw` / `ExecuteSqlAsync` — behavior identical to `Database.SqlQuery` in EF6.

### 2.5 Frontend transition strategy

**Recommendation: single new Angular app deployed alongside the legacy SPA, routed by the reverse proxy on URL path — NOT micro-frontends.**

```
                YARP edge
                    │
        ┌───────────┼───────────────┐
        │           │               │
     /new/*     /reports/*      / (everything else)
        │           │               │
   ┌────▼────┐ ┌────▼────┐    ┌─────▼─────────┐
   │ Angular │ │ Reporting│    │ Legacy SPA    │
   │ (latest)│ │ SPA      │    │ AngularJS+Ng8 │
   └─────────┘ └──────────┘    └───────────────┘
```

- Users log in through **one** login page (owned by the new Angular app once auth is migrated) and receive a JWT.
- Legacy SPA continues to run in parallel; the reverse proxy chooses the SPA per URL path — a user is on legacy or new for any given screen but the token is shared (single-domain, no CORS issue).
- Feature-by-feature migration flips SPA-side routes: e.g. `/policies/*` in Angular becomes canonical; the legacy AngularJS `policies` module is deleted only after the new one is live and validated.
- **JWT sharing across SPAs**: both SPAs read the token from the same first-party `httpOnly` cookie (path `/`) set by the auth API. AngularJS `session.service.js` is patched to read that cookie via a short-lived shim; new Angular reads it natively via a `TokenInterceptor`.
- Bower + Grunt are decommissioned only when the legacy SPA is retired.

**Why not micro-frontends:** the platform is one team, one product, one deploy. Module Federation would add build-time complexity, a runtime shell contract, and a cross-team coordination pattern we don't need. The reverse proxy already gives us URL-based coexistence with zero frontend code coupling.

---

## 3. Data Flow (Transition State)

### 3.1 Request-level view

```
Browser (Angular latest or legacy AngularJS)
   │  JWT (Bearer, RS256 after auth cutover)
   ▼
YARP reverse proxy  ───────►  route table lookup
   │                            │
   │                            ├── /api/policies/*   → new .NET 10 Kestrel
   │                            ├── /api/customers/*  → new .NET 10 Kestrel
   │                            ├── /api/auth/*       → new .NET 10 Kestrel
   │                            ├── /api/claims/*     → legacy IIS Web API 2
   │                            ├── /api/scale/*      → legacy IIS Web API 2
   │                            └── /*                → SPA (new or legacy per path)
   ▼
[new stack]                                 [legacy stack]
Kestrel                                     IIS + System.Web
 ├─ JwtBearer middleware (RS256, KV key)     ├─ JwtAuthenticationAttribute (RS256 add-on + HS256 legacy)
 ├─ Serilog request logging                  ├─ NLog request logging
 ├─ Controller → Application service         ├─ Controller → Business service
 ├─ Application → Repository (EF Core)       ├─ Business → Repository (EF6)
 └─▼                                         └─▼
     Azure SQL — ApexDb (shared schema, shared data)

Async paths (both stacks):
   Application → IReportEventPublisher → Azure Service Bus (acip.reports)
   Apex.Reporting.Worker (Service Bus processor) → AcipReportBuilder → ReportStore → Reporting API
```

### 3.2 Ownership matrix during a mid-migration snapshot (illustrative)

| Endpoint prefix | Stack | Notes |
|---|---|---|
| `/api/auth/*` | New | First to migrate — required for RS256 rollout |
| `/api/health` | New | Also exposed on legacy for warm probes |
| `/api/policies/*` | New | Anchor domain — validates Application layer + EF Core mapping |
| `/api/customers/*` | New | |
| `/api/quotes/*` | New | |
| `/api/claims/*` | Legacy | Migrates after policies stable |
| `/api/billing/*`, `/api/payments/*`, `/api/invoices/*` | Legacy | Rate-and-money surface — migrate together |
| `/api/underwriting/*` | Legacy | Migrates once workflow tasks are moved |
| `/api/workflow/*` | Legacy | Depends on Hangfire migration |
| `/api/scale/*`, `/api/generated/*` | Legacy | Bulk-migrated in a single wave via code-gen |
| `/api/integrations/*` | Legacy → New | New adapters written before flip |
| `/api/reports/*` + Reporting SPA | New (Reporting Api) | First subsystem migrated (self-contained) |

---

## 4. Component Boundaries

### 4.1 New API — Clean Architecture layers

```
Apex.Api (host)
   ├─ depends on Apex.Application
   └─ depends on Apex.Infrastructure (composition root only, in Program.cs)

Apex.Application
   ├─ depends on Apex.Domain
   └─ defines interfaces (IRepository<T>, IEmailSender, IReportEventPublisher, ICacheService, IJwtTokenService)

Apex.Infrastructure
   ├─ depends on Apex.Application (implements its interfaces)
   ├─ depends on Apex.Domain (persists entities)
   └─ owns EF Core, Service Bus, Redis, Hangfire, Key Vault, external HTTP clients

Apex.Domain
   └─ zero dependencies (entities, enums, domain exceptions, value objects)
```

- **Dependency direction is enforced** via `NetArchTest` unit tests in `tests/Apex.Architecture.Tests` — build fails if a lower layer references a higher one.
- `Result<T>` and DTOs live in `Apex.Application` (they are use-case shapes, not domain concepts).

### 4.2 How to structure the ~120 Scale / Generated controllers

Keeping them in the same host but isolated:

- **Physical isolation via folders**: `Apex.Api/Controllers/Scale/` and `Apex.Api/Controllers/Generated/`; `Apex.Application/Scale/` and `Apex.Application/Generated/`.
- **Regenerate, don't hand-port**: extract the generator that produced them today (or write a new T4 / Roslyn source generator) and re-emit them targeting the new interfaces. This turns 120 file edits into one generator change.
- **Separate assembly optional**: if compile times balloon, split into `Apex.Api.Scale.csproj` and `Apex.Application.Scale.csproj` that reference `Apex.Application`/`Apex.Infrastructure`. Default is single assembly; only split if measured pain.
- **Feature folders inside `Scale/`**: `Scale/Aviation/`, `Scale/Marine/`, `Scale/Surety/`, ... — one folder per specialty line, controller + service + DTO co-located, matching how the generator groups them.

### 4.3 Reporting subsystem — `.NET 10 Worker Services`

```
Apex.Reporting.Core        (netstandard2.1 → net10.0 class library)
   ReportGenerateMessage, ReportStore, AcipReportBuilder, ReportEventTopics

Apex.Reporting.Api         (ASP.NET Core minimal API on .NET 10)
   Program.cs configures:
     - ServiceBusSender (publishes to acip.reports)
     - REST endpoints: /api/reports/jobs, /api/reports/catalog, /api/reports/health
     - Static SPA (embedded or served from Angular /reporting/ route)

Apex.Reporting.Worker      (.NET 10 Worker Service)
   Program.cs → Host.CreateDefaultBuilder() + AddHostedService<ReportProcessor>()
   ReportProcessor: ServiceBusProcessor consuming acip.reports/reports-generate
                    calls AcipReportBuilder.Build()
                    POSTs completed job back to Reporting API
```

Deployment: Reporting API as its own App Service; Worker as an Azure Container App OR App Service WebJob (Worker Service pattern). Both scale horizontally independent of the main API.

---

## 5. Suggested Build Order

Dependencies are honored: build A before B whenever B needs A. This is the recommended sequence — actual phase authoring elaborates each item.

1. **Cross-cutting foundation**
   1. `Apex.Domain` (entities + enums copied from `Apex.Common` and `src/Repositories/Entities`).
   2. `Apex.Application` skeleton (`Result<T>`, DTOs, abstractions).
   3. `Apex.Infrastructure` skeleton: EF Core `ApexDbContext` mirroring EF6, Key Vault config, Serilog, DI extensions.
   4. `Apex.Api` host: Program.cs, JWT middleware (RS256, Key Vault), health check, one smoke endpoint.
2. **Security remediation baseline** (blocks any endpoint migration)
   1. JWT signing key → Key Vault (fixes APEX-4412).
   2. Password hashing → ASP.NET Identity default / bcrypt.
   3. Real MFA/TOTP.
   4. CORS allow-list.
   5. Hangfire SQL storage + dashboard behind auth.
3. **Reverse proxy in place**
   - YARP host deployed to staging pointing all `/api/*` to legacy; new stack registered but has zero routes.
4. **Auth cutover** — `/api/auth/*` moves to new stack first (unlocks RS256 for all subsequent tokens).
5. **Reporting subsystem** — Service Bus topic + subscription, publisher on Reporting API, Worker consumer. This is self-contained and validates the Service Bus contract before it's used elsewhere.
6. **Anchor domain — Policies** — first business-critical vertical slice. Validates EF Core mapping, Application layer, mapper wiring, YARP routing behavior end-to-end.
7. **Customers, Brokers, Quotes, Submissions** — same shape as Policies; migrated as a wave.
8. **Documents + OCR + Notifications** — depends on Hangfire (step 2) and integrations client factory.
9. **Billing / Invoices / Payments / Refunds** — migrate together; touch payment gateway adapter.
10. **Claims + Claim Payments** — depends on documents + integrations.
11. **Workflow + Underwriting Workbench** — depends on Claims + Hangfire.
12. **Scale / Generated bulk wave** — regenerate all specialty-line controllers/services against new interfaces.
13. **Frontend consolidation** — Angular latest-stable app grows feature modules matching backend waves. Final wave deletes AngularJS + Angular 8 code.
14. **Legacy retirement** — Windows App Service, IIS, EF6, Unity, NLog, RabbitMQ, Bower, Grunt all removed. YARP is either kept as a permanent edge or replaced by App Service default routing.

---

## 6. Frontend Strategy (detail)

- **One SPA.** Latest-stable Angular, standalone components, signals, `provideRouter` with lazy features.
- **URL routing at the proxy.** During coexistence: routes migrated in Angular are proxied to the new SPA; the rest to the legacy SPA. Same domain, so cookies/JWT are transparently shared.
- **Session sharing.** JWT lives in an `httpOnly; Secure; SameSite=Lax` cookie set by `/api/auth/login` (new stack). Both SPAs' HTTP layers use `withCredentials: true`; legacy `api.service.js` gets a one-line patch to stop reading `localStorage` and instead rely on the cookie.
- **Feature flags.** The existing `FeatureFlag` entity gates both SPA renders and API route flips — flip both at once for a feature migration.
- **E2E.** The Playwright suite in `src/Web/e2e/` continues to hit the same domain; specs are updated per feature only when a screen's DOM changes. New specs live in `frontend/apex-web/e2e/`.
- **i18n.** Migrate `angular-translate` message files to Angular's built-in `@angular/localize` — string keys preserved.

---

## 7. Integration Points

Each integration is wrapped in an interface in `Apex.Application/Abstractions/Integrations/` and implemented in `Apex.Infrastructure/Integrations/`. Behavior parity — no vendor change. The reverse-proxy routes `/api/integrations/*` to the new stack only after all adapters are ported.

| Integration | Interface | Move plan |
|---|---|---|
| **Rating Engine** | `IRatingEngineClient` | Extract endpoint + auth config from `Web.config` app settings into Key Vault + `IOptions<RatingEngineOptions>`. `HttpClient` typed client + Polly retry policy. Contract test against a recorded fixture before flip. |
| **Claims TPA Feed** | `IClaimsTpaFeedClient` | Currently stubbed "Degraded" — port the stub, wire real endpoint later. `IHostedService` for polling if that's how it works today; otherwise `HttpClient` on demand. |
| **OCR vendor** | `IOcrVendorClient` | `HttpClient` with API key from Key Vault. Simulator preserved behind `Apex.Ocr.SimulatorEnabled` for local dev — implemented as `SimulatedOcrVendorClient` registered when the flag is set. |
| **Payment Gateway** | `IPaymentGatewayClient` | Idempotency keys enforced; retries via Polly with circuit breaker. Migrated in the Billing wave. |
| **Broker Portal Sync** | `IBrokerPortalSyncClient` | Currently "Down" stub — port stub first, then real client. If it uses a scheduled job today, becomes an `IHostedService` in the new stack (or a Hangfire recurring job — whichever matches current cadence). |
| **SMTP / Email** | `IEmailSender` | `MailKit` on .NET 10 replaces `System.Net.Mail` where present. Host/port from Key Vault. `EmailDispatchJob` becomes a Hangfire job in Infrastructure. |
| **Webhook outbound** | `IWebhookDispatcher` | New implementation using `HttpClient` + Polly + Hangfire retry. Existing `IWebhooksService` contract preserved; storage moves to the same DB tables. `/api/integrations/webhooks` becomes a new-stack endpoint once the dispatcher is ready. |

**Health checks** — every integration client registers via `AddHealthChecks()`; `/api/health` returns a JSON per-integration status that replaces `IntegrationsController` behavior 1:1.

---

## 8. Non-Goals & Explicit Deferrals

- **No schema evolution.** ORM changes only. Stored procedures untouched.
- **No new business features, no UI redesign, no logic changes.** Behavior parity is the acceptance criterion for every migrated endpoint.
- **No broader event-driven refactor.** Service Bus scope is limited to the report-generation pipeline.
- **No Container Apps / AKS.** Azure App Service Linux is the deployment target.
- **No Postgres migration.**
- **No micro-frontends.**

Any request to expand any of these expands scope beyond this milestone and requires an ADR + roadmap change.
