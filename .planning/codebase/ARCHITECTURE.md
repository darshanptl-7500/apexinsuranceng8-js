# Architecture
_Last updated: 2026-07-31_

## Overall Pattern

**Classic N-tier Layered Architecture** — not clean or onion. Layers reference each other downward; some lateral dependencies exist. The system uses ASP.NET Web API 2 (System.Web.Http), Entity Framework 6, Unity IoC, and AngularJS 1.x frontend. A separate **Reporting Platform** uses a lightweight async message-queue pattern (RabbitMQ), decoupled from the main API.

## Backend Layers

### Layer 1 — API (`src/API/`, project `Apex.Api`)
- ASP.NET Web API 2 controllers, all inheriting `BaseApiController`
- Route prefix per resource (`[RoutePrefix("api/policies")]`), attribute routing enabled
- JWT authentication enforced via `[JwtAuthentication]` attribute on controller classes
- Translates `Result<T>` / `Result` from Business layer to HTTP responses via `FromResult()` helper
- Global exception filter (`GlobalExceptionFilter`) intercepts `NotFoundException` → 404, `ValidationException` → 400, else 500
- DI wiring via Unity (`UnityConfig.RegisterComponents()`) called from `App_Start`
- JSON serialization: camelCase, null-ignore, ISO 8601 dates via Newtonsoft.Json
- CORS: wildcard (`"*"`) enabled globally

### Layer 2 — Business (`src/Business/`, project `Apex.Business`)
- Service interfaces and implementations (`IPolicyService` / `PolicyService`, etc.)
- Domain logic: status transitions (bind, renew, endorse, cancel), premium calculations, validation
- Uses `Result<T>` / `Result` return pattern (no exceptions for expected failures)
- AutoMapper profiles map entities → DTOs (static `MapperConfig.GetMapper()` anti-pattern, lazy-initialized singleton)
- Contains `PremiumCalculator` and `PricingEngine` for rating
- Direct dependency on both `IPolicyRepository` and `ApexDbContext` (bypasses repository abstraction for some operations)
- Contains legacy helpers: `LegacyClaimHelper`, `OldCustomerManager`, `LegacyStringHelper`

### Layer 3 — Repositories (`src/Repositories/`, project `Apex.Repositories`)
- Generic `IRepository<T>` / `Repository<T>` base (GetById, GetAll, Find, Add, Update, Remove, SaveChanges)
- Concrete repos: `CustomerRepository`, `PolicyRepository`, `ClaimRepository`
- Entity Framework 6 DbContext (`ApexDbContext`) with `DbSet<T>` for all aggregates
- Soft delete pattern: `IsDeleted` flag on `BaseEntity` — applied inconsistently
- String-based `Include()` for eager loading (EF6 style, not strongly-typed)
- `SaveChanges()` called from service layer, not automatically

### Layer 4 — Common (`src/Common/`, project `Apex.Common`)
- `Result` / `Result<T>`: operation result envelope (success flag, message, errors list)
- Enums: `PolicyStatus`, `ClaimStatus`, `PaymentStatus`, `InvoiceStatus`, `UserRole`, `WorkflowStatus`, `NotificationType`
- Exceptions: `ApexException`, `NotFoundException`, `ValidationException`
- Constants: `AppConstants` (JWT issuer/audience/expiry, system user ID)
- Extensions: `DateTimeExtensions`, `StringExtensions`, `IEnumerableExtensions`, `DateHelper`
- DTOs: `BaseDto`, `PagedResultDto`

### Layer 5 — Infrastructure (`src/Infrastructure/`, project `Apex.Infrastructure`)
- Auth: `IJwtTokenService` / `JwtTokenService` — symmetric HMAC-SHA256 JWT with hardcoded signing key (tech debt APEX-4412)
- Auth: `IdentityConfig.cs` (OWIN identity, partially redundant with JWT attribute)
- DI: `UnityConfig.cs` (duplicate of the one in `API/App_Start/`)
- Caching: `ICacheService` → `MemoryCacheService` (default) / `RedisCacheService` (available, not default)
- Logging: dual-logging `NLogConfig` + `SerilogConfig` (tech debt APEX-882)
- Background jobs: Hangfire (`HangfireBootstrap`) with `EmailDispatchJob`, `OcrProcessingJob`, `ReportGenerationJob`, `SlaEscalationJob`

## Reporting Platform (Separate Subsystem)

Three separate projects forming an async reporting pipeline:

| Project | Type | Role |
|---|---|---|
| `Apex.Reporting.Core` | Library | Shared types: `RabbitTopology`, `ReportStore`, `AcipReportBuilder`, `ReportGenerateMessage` |
| `Apex.Reporting.Api` | Console/HttpListener | Serves static SPA from `www/`; exposes REST endpoints (`/api/jobs`, `/api/catalog`, `/api/health`); publishes report generation requests to RabbitMQ |
| `Apex.Reporting.Worker` | Console | Consumes `q.reports.generate` from RabbitMQ, calls `AcipReportBuilder.Build()`, POSTs result to Reporting API |

## Frontend Architecture

**Primary SPA: AngularJS 1.x** (`src/Web/app/`)
- Module-based organization under `src/Web/app/modules/` — each domain has its own folder: `policies/`, `claims/`, `customers/`, `billing/`, `underwriting/`, `workflow/`, etc.
- Each module folder contains `controllers/`, `services/`, `views/` subfolders plus a `*.module.js` file
- Shared infrastructure: `app/services/api.service.js` (central HTTP wrapper), `app/services/auth.service.js`, `app/services/session.service.js`
- Legacy controllers in `app/controllers/` (flat, non-modular)
- UI-Router for state-based navigation; roles map to home states
- Global loading events broadcast via `$rootScope` (`ACIP_EVENTS.LOADING_START/END`)
- i18n via `angular-translate`

**Hybrid/Migration Layer: Angular 8** (`src/Web/ng8/`)
- ngUpgrade hybrid coexistence in progress
- `src/Web/app/hybrid/` folder for downgrade/upgrade bridge components
- `aj-fallback-bootstrap.js` for the Angular → AngularJS fallback

## Data Flow: HTTP Request to Database

```
Browser (AngularJS)
  → ApiService ($http + JWT Bearer header)
  → ASP.NET Web API 2 route match
  → JwtAuthenticationAttribute (validates Bearer token)
  → Controller action (e.g., PoliciesController.GetById)
  → Service method (e.g., PolicyService.GetById)
  → Repository method (e.g., PolicyRepository.GetById → EF DbSet.Find)
  → ApexDbContext (Entity Framework 6, SQL Server via "ApexDb" connection string)
  → Result<T> returned up the chain
  → BaseApiController.FromResult() → IHttpActionResult (200 OK / 400 Bad Request)
  → GlobalExceptionFilter (catches unhandled exceptions → 404/400/500)
  → JSON response (camelCase, Newtonsoft.Json)
```

## Key Abstractions and Interfaces

| Interface | Location | Purpose |
|---|---|---|
| `IRepository<T>` | `src/Repositories/IRepository.cs` | Generic data access contract |
| `IPolicyRepository` | `src/Repositories/` | Policy-specific data access |
| `ICustomerRepository` | `src/Repositories/` | Customer-specific data access |
| `IClaimRepository` | `src/Repositories/` | Claim-specific data access |
| `IPolicyService` | `src/Business/Services/` | Policy business logic |
| `ICustomerService` | `src/Business/Services/` | Customer business logic |
| `IClaimService` | `src/Business/Services/` | Claim business logic |
| `IAuthService` | `src/Business/Services/` | Authentication logic |
| `IJwtTokenService` | `src/Infrastructure/Auth/` | Token generation and validation |
| `ICacheService` | `src/Infrastructure/Caching/` | Cache abstraction (memory or Redis) |
| `Result` / `Result<T>` | `src/Common/Results/` | Operation result envelope |

## Entry Points

| Entry Point | Type | Location |
|---|---|---|
| Main API | IIS-hosted ASP.NET Web API 2 | `src/API/` — routes via `WebApiConfig.cs`, DI via `UnityConfig.cs` |
| Reporting API | Console / HttpListener | `src/Reporting/Apex.Reporting.Api/Program.cs` |
| Reporting Worker | Console (RabbitMQ consumer) | `src/Reporting/Apex.Reporting.Worker/Program.cs` |
| Frontend | Static SPA (AngularJS + Angular 8) | `src/Web/` — served as static files from IIS or local dev server |

## Cross-Cutting Concerns

| Concern | Mechanism |
|---|---|
| Authentication | JWT Bearer via `JwtAuthenticationAttribute` + OWIN middleware (`IdentityConfig`) |
| Authorization | Role-based JWT claims; `AuthService.hasRole` / `hasPermission` in frontend |
| Logging | Dual: NLog (file output) + Serilog (structured). `GlobalExceptionFilter` logs via NLog |
| Caching | `ICacheService` → `MemoryCacheService` (default) / `RedisCacheService` |
| Error handling | `GlobalExceptionFilter` maps domain exceptions → HTTP codes; `Result<T>` for expected failures |
| Soft delete | `IsDeleted` flag on `BaseEntity`; filtered in repository query methods (inconsistently) |
| Background jobs | Hangfire 1.7.37 — email dispatch, OCR processing, report generation, SLA escalation |
| Audit | `AuditLog` entity in DB; `ApexDbContext.SaveChanges()` audit hook is a stub |
| Feature flags | `FeatureFlag` entity in DB; `FeatureFlagsController` in API; 15-minute cache TTL |
