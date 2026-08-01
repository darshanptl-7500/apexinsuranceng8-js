# Requirements: Apex Insurance Modernization

**Defined:** 2026-08-01
**Core Value:** Users experience zero disruption while the platform is rebuilt on modern, secure, supported infrastructure — and the critical security defects in today's stack are eliminated by the time modernization is done.

## v1 Requirements

Requirements for the modernization milestone. Each maps to exactly one roadmap phase. All active business features described in `.planning/PROJECT.md#Validated` must continue to function unchanged; the requirements below are the *changes* needed to modernize the platform.

### Foundation

- [x] **FND-01**: .NET 10 solution scaffolded with Clean Architecture layout (`Apex.Domain`, `Apex.Application`, `Apex.Infrastructure`, `Apex.Api`) and dependency-direction enforced by NetArchTest
- [x] **FND-02**: `Microsoft.Extensions.DependencyInjection` container replaces Unity in the new solution (Unity is not referenced anywhere in the new codebase)
- [x] **FND-03**: EF Core 10 configured against the existing Azure SQL `ApexDb` schema using hand-aligned `IEntityTypeConfiguration<T>` mappings (no `EnsureCreated`, no auto-migrations)
- [x] **FND-04**: Serilog structured logging via `Microsoft.Extensions.Logging` is the single logging stack (NLog is removed)
- [x] **FND-05**: Azure Key Vault integration via `Azure.Identity` Managed Identity provides configuration secrets to the new stack
- [x] **FND-06**: Local development runs on macOS and Windows against shared Azure SQL (no LocalDB, no Docker SQL required)
- [x] **FND-07**: GitHub Actions CI pipeline builds, tests, and produces deployable artifacts for the new stack (federated OIDC to Azure, no long-lived secrets)
- [x] **FND-08**: Azure App Service Linux target environment provisioned with deployment slots
- [x] **FND-09**: YARP reverse proxy deployed with all routes initially pointing to the legacy stack (no user-visible change)

### Security Remediation (must complete before any endpoint cutover)

- [ ] **SEC-01**: JWT signing key removed from source and configuration; sourced from Azure Key Vault (closes APEX-4412)
- [ ] **SEC-02**: JWT algorithm moved from HS256 (symmetric) to RS256 (asymmetric); both legacy and new stack validate via `IssuerSigningKeys` list to support staged rollover
- [ ] **SEC-03**: User passwords hashed with ASP.NET Core Identity `PasswordHasher<T>` (PBKDF2 v3); dual-verify + rehash-on-login supports migration without forced reset
- [ ] **SEC-04**: Real TOTP MFA implemented (`Otp.NET` + shared secret per user); enrollment grace window before the "any 6-digit code" bypass is removed
- [ ] **SEC-05**: MFA challenge state and password reset tokens moved from static in-memory `ConcurrentDictionary` to Redis (survives restarts, works across web-farm nodes)
- [ ] **SEC-06**: CORS wildcard replaced with an explicit allow-list configured per environment (dev/staging/prod)
- [ ] **SEC-07**: All 124 `[AllowAnonymous]` endpoints audited; default policy is `[Authorize]`; every remaining anonymous endpoint has an ADR justifying it
- [ ] **SEC-08**: Hangfire dashboard placed behind admin-role authentication in both legacy and new stacks
- [ ] **SEC-09**: `Hangfire.SqlServer` persistent storage configured (legacy first for drain safety, then new stack); in-process fallback removed
- [ ] **SEC-10**: Redis connection uses password authentication and TLS (no `localhost:6379` unauthenticated fallback in prod config)
- [ ] **SEC-11**: `compilation debug="true"` removed from production Web.config; Release build profile enforced in CI
- [ ] **SEC-12**: `CustomerService.Reactivate()` copy-paste bug fixed on port (line 214: no longer calls `Suspend()`)
- [ ] **SEC-13**: `ClaimService.AmountDue` calculation fixed on port (line 138: subtracts payments from invoice total)
- [ ] **SEC-14**: Empty catch blocks in `DocumentsWorkbenchController`, `UnderwritingWorkbenchController`, `BrowseViewsController`, and both Reporting projects replaced with logged handling or intentional propagation
- [ ] **SEC-15**: Silent init-failure suppression in `Startup.cs` (JWT/Hangfire/OCR try-catches) replaced with fail-fast startup errors visible in application logs
- [ ] **SEC-16**: Managed Identity replaces all default credential patterns (no RabbitMQ `guest`/`guest`, no Redis `localhost`, no SQL `__PASSWORD__` template)

### Auth Migration

- [ ] **AUTH-01**: `/api/auth/*` endpoints ported to new .NET 10 stack, issuing RS256 JWTs signed via Key Vault
- [ ] **AUTH-02**: Legacy stack patched to validate RS256 tokens issued by the new stack (dual validation during coexistence)
- [ ] **AUTH-03**: Login flow preserves current user experience (email/password + MFA) with no visible change
- [ ] **AUTH-04**: Refresh-token flow evaluated; if introduced, schema change to `RefreshToken` table coordinated with DBA before rollout
- [ ] **AUTH-05**: Session continuity verified — a user logged in via legacy remains authenticated when routed to new endpoints and vice versa

### Reporting Subsystem Migration

- [ ] **RPT-01**: `Azure.Messaging.ServiceBus` replaces `RabbitMQ.Client` in `Apex.Reporting.Core`, `Apex.Reporting.Api`, `Apex.Reporting.Worker`
- [ ] **RPT-02**: Service Bus **queue** (not topic) `acip.reports.generate` created with duplicate detection enabled and DLQ configured
- [ ] **RPT-03**: `Apex.Reporting.Api` migrated to .NET 10 minimal HTTP host (retires `HttpListener` console pattern)
- [ ] **RPT-04**: `Apex.Reporting.Worker` migrated to .NET 10 Worker Service (BackgroundService) with peek-lock and tuned `MaxAutoLockRenewalDuration`
- [ ] **RPT-05**: Managed Identity authenticates to Service Bus (no shared access signatures, no default credentials)
- [ ] **RPT-06**: Existing report generation behavior verified — same output artifacts, same triggering endpoints, same latency budget
- [ ] **RPT-07**: RabbitMQ dependency removed from all `.csproj` files and from any hosting infrastructure

### Anchor Domain Cutover — Policies

- [ ] **POL-01**: `Policy`, `PolicyVersion`, `Premium`, `Coverage`, `Risk`, `Product` entities modeled in `Apex.Domain` with EF Core configurations
- [ ] **POL-02**: `PolicyService` (bind, renew, endorse, cancel, quote lifecycle) ported to `Apex.Application` with feature parity against legacy MSTest suite
- [ ] **POL-03**: `PoliciesController` ported to ASP.NET Core with `Result<T>` → `IActionResult` mapping preserved
- [ ] **POL-04**: `PremiumCalculator` and `PricingEngine` ported unchanged (business logic identical); `RatingHelper` deprecated call sites redirected to `PremiumCalculator`
- [ ] **POL-05**: YARP config updated to route `/api/policies/*` to new stack after dark-traffic parity validation
- [ ] **POL-06**: Rollback rehearsal completed — flipping the YARP route back to legacy has been exercised in staging

### Core Domains Cutover Wave

- [ ] **COR-01**: Customers domain ported (entities, service, controller) and cut over via YARP
- [ ] **COR-02**: Brokers domain ported and cut over
- [ ] **COR-03**: Quotes domain ported and cut over
- [ ] **COR-04**: Submissions domain ported and cut over
- [ ] **COR-05**: Documents + OCR pipeline ported (OCR simulator flag defaults to `false` in production config)
- [ ] **COR-06**: Notifications + email dispatch ported (Hangfire jobs migrated)
- [ ] **COR-07**: Users, Roles, Permissions domain ported

### Financial + Claims Cutover Wave

- [ ] **FIN-01**: Billing, Invoices, Payments, Refunds ported together (SEC-13 lands here)
- [ ] **FIN-02**: Claims + ClaimPayments ported with feature parity
- [ ] **FIN-03**: Workflow tasks + SLA escalation Hangfire job ported
- [ ] **FIN-04**: Underwriting Workbench endpoints ported (SEC-07 audit applied — no anonymous access to workbench data)

### Scale / Generated Code Migration

- [ ] **SCA-01**: The code generator producing the ~120 specialty-line entities, services, and controllers targets the new .NET 10 interfaces and layout
- [ ] **SCA-02**: All ~120 generated entities regenerated and building against `Apex.Domain` / `Apex.Application`
- [ ] **SCA-03**: Generated controllers routed through YARP alongside their hand-ported peers

### Frontend Consolidation

- [ ] **FE-01**: New Angular application scaffolded on latest stable Angular with standalone components, signals, esbuild, TypeScript 5.5+, Node 22 LTS
- [ ] **FE-02**: Central `ApiService` equivalent built with Angular `HttpClient` + interceptors (JWT injection, error normalization, loading events)
- [ ] **FE-03**: Auth service, session service, and route-guard equivalents built in the new app
- [ ] **FE-04**: Bootstrap 5.3 + `ng-bootstrap` replace Bootstrap 3 + jQuery
- [ ] **FE-05**: Chart.js 4 + `ng2-charts` replace the legacy Chart.js 2.9 dashboard integration
- [ ] **FE-06**: Moment.js replaced with `date-fns`; jQuery removed
- [ ] **FE-07**: Feature modules migrated wave-by-wave in step with backend cutovers (Policies → Customers → Brokers → Quotes → Submissions → Documents → Notifications → Billing → Claims → Workflow → Underwriting → Scale)
- [ ] **FE-08**: URL-prefix routing at YARP directs users to new or legacy SPA per module until all modules are ported

### Testing & Coverage

- [x] **TST-01**: xUnit 2.9 + Moq + FluentAssertions 7 replaces MSTest 2.2 + handwritten fakes in the new backend test suite
- [x] **TST-02**: `WebApplicationFactory<T>` + Testcontainers integration tests exercise real HTTP + real SQL for each ported controller
- [x] **TST-03**: Playwright E2E suite upgraded to latest, parallelized (`workers > 1`), retries enabled in CI
- [x] **TST-04**: Playwright fixtures use deterministic seed data (no `test.skip()` fallbacks in CI)
- [ ] **TST-05**: Jest (or Vitest) unit tests replace Karma/Jasmine for the new Angular app; placeholder specs removed
- [x] **TST-06**: CI enforces ≥70% line coverage on new backend and new frontend before merge
- [x] **TST-07**: Coverage report published as a CI artifact and visible per PR

### Legacy Retirement

- [ ] **RET-01**: All `.NET Framework 4.7.2` projects removed from the repository once every route is cut over
- [ ] **RET-02**: AngularJS 1.7.9 + Angular 8 hybrid code (`src/Web/app/`, `src/Web/ng8/`, `bower_components/`) removed
- [ ] **RET-03**: `Grunt`, `Bower`, `--openssl-legacy-provider`, and `karma.conf.js` removed from repository
- [ ] **RET-04**: EF6, Unity, NLog, RabbitMQ.Client, `Microsoft.AspNet.*`, and `Microsoft.Owin.*` packages removed from the solution
- [ ] **RET-05**: Windows Azure App Service instance decommissioned; Linux App Service is the sole production host
- [ ] **RET-06**: YARP either retained as edge or replaced by App Service default routing once legacy is gone
- [ ] **RET-07**: `docs/` and `README.md` updated to reflect the new stack; `.planning/codebase/` regenerated as a validation step

## v2 Requirements

Deferred to future work — acknowledged but out of the modernization roadmap.

### Post-Modernization Enhancements

- **PM-01**: Broader event-driven architecture (Service Bus events for policy bind, claim opened, etc.)
- **PM-02**: Minimal APIs / vertical slice refactor for greenfield endpoints
- **PM-03**: OpenTelemetry distributed tracing across all services
- **PM-04**: Container-based deployment (Azure Container Apps or AKS)
- **PM-05**: PostgreSQL evaluation
- **PM-06**: UI/UX redesign
- **PM-07**: Mobile app

## Out of Scope

Explicitly excluded from this modernization to prevent scope creep.

| Feature | Reason |
|---|---|
| New business features | Modernization only — no capability expansion |
| UI/UX redesign | Same UI, new framework |
| Business logic changes (rating, premium calc, workflow rules, status transitions) | Feature parity is the acceptance bar |
| Stored procedure migration | Azure SQL DDL/procedures/views stay as-is |
| Database engine change (Postgres, etc.) | Azure SQL is the source of truth |
| Broader event-driven refactor | Only existing RabbitMQ usage moves to Service Bus |
| Containerized deployment (AKS / Container Apps) | Azure App Service Linux is the target |
| ngUpgrade Angular 8 → latest bridging | Greenfield Angular app + URL-prefix routing chosen instead |
| Micro-frontends | Single Angular SPA replaces both legacy SPAs |
| Adding refresh tokens (unless AUTH-04 concludes they are required) | Kept only if session continuity demands it |
| Moving off Windows App Service before parity | Coexistence stays until every route is cut |

## Traceability

Empty on initial definition. Populated during roadmap creation — each requirement maps to exactly one phase.

| Requirement | Phase | Status |
|---|---|---|
| FND-01..09 | Phase 1 (Foundation, CI/CD & Test Infrastructure) | Complete (2026-08-01) |
| SEC-01..16 | Phase 2 (Security Baseline on Legacy) | Pending |
| AUTH-01..05 | Phase 3 (Auth Cutover) | Pending |
| RPT-01..07 | Phase 4 (Reporting Subsystem to Service Bus) | Pending |
| POL-01..06 | Phase 5 (Anchor Policies Cutover) | Pending |
| COR-01..07 | Phase 6 (Core Domains Cutover Wave) | Pending |
| FIN-01..04 | Phase 7 (Financial + Claims + Scale Wave) | Pending |
| SCA-01..03 | Phase 7 (Financial + Claims + Scale Wave) | Pending |
| FE-01..08 | Phase 8 (Frontend Consolidation & Legacy Retirement) | Pending |
| TST-01..04, TST-06..07 | Phase 1 (Foundation, CI/CD & Test Infrastructure) | Complete (2026-08-01) |
| TST-05 | Phase 8 (Frontend Consolidation & Legacy Retirement) | Pending |
| RET-01..07 | Phase 8 (Frontend Consolidation & Legacy Retirement) | Pending |

See `.planning/ROADMAP.md` for the per-requirement traceability table.

**Coverage:**
- v1 requirements: **79 total** (corrected from previous 74 header — enumerated list totals 79)
- Mapped to phases: **79**
- Unmapped: **0**

---
*Requirements defined: 2026-08-01*
*Last updated: 2026-08-01 after initial definition*
