# Stack Research: Apex Insurance Modernization
_Research date: 2026-07-31_

Scope: prescriptive target stack for migrating the existing Apex Insurance brownfield platform off .NET Framework 4.7.2 / AngularJS hybrid onto modern .NET and Angular. Schema unchanged; Azure SQL retained; strangler-fig coexistence during rollout.

---

## 1. Backend Runtime & Framework

### Recommended
- **.NET 10.0.x (LTS)** — released November 2025, supported through November 2028. Use the current 10.0 patch on the LTS channel.
- **ASP.NET Core 10** for HTTP APIs. Prefer **controller-based** endpoints (mechanical port from Web API 2 `ApiController`) over Minimal APIs for this migration — the existing surface is controller-heavy with attribute routing and filters, so controllers minimize risk and code churn. Minimal APIs can be introduced later for new endpoints.
- **Kestrel** in-process, deployed behind Azure App Service Linux's built-in reverse proxy. No IIS/HttpModules/OWIN.
- Target framework moniker: `net10.0`. Enable `<Nullable>enable</Nullable>` and `<ImplicitUsings>enable</ImplicitUsings>` project-wide.
- Rationale: .NET 10 is LTS; .NET Framework 4.7.2 is out of mainstream innovation and blocks Linux/App Service Linux + modern container base images.
- **Confidence: High**

### Migration notes (Web API 2 → ASP.NET Core 10)
- OWIN middleware pipeline → ASP.NET Core middleware in `Program.cs` (`app.UseAuthentication()`, `app.UseAuthorization()`, custom middlewares for correlation-id, exception handling).
- `System.Web.Http.ApiController` → `Microsoft.AspNetCore.Mvc.ControllerBase`.
- `[HttpGet]`, `[Route]` attribute routing carries over almost verbatim.
- `HttpConfiguration` / `WebApiConfig.Register` → `builder.Services.AddControllers()` + `MapControllers()`.
- Global filters → `AddControllers(o => o.Filters.Add<T>())`.
- `HttpResponseMessage` returns → `IActionResult` / typed results.
- CORS: `Microsoft.AspNet.Cors` → built-in `AddCors()` + `UseCors()`.

### Pitfalls
- `HttpContext.Current` does not exist. Inject `IHttpContextAccessor` explicitly where needed; audit static usage.
- Model binding differences: complex types now bind from body by default; primitives from route/query. Add `[FromBody]` / `[FromQuery]` explicitly.
- `System.Web` types (HttpUtility, HttpCookie, HttpRequestBase) are gone — use `Microsoft.AspNetCore.Http` equivalents or `System.Net.WebUtility`.

---

## 2. Entity Framework Core (from EF6)

### Recommended
- **EF Core 10.0.x** on **`Microsoft.EntityFrameworkCore.SqlServer` 10.0.x**.
- **`Microsoft.Data.SqlClient` 6.x** (transitive; pin explicitly if you need TLS 1.3 / new auth modes).
- Rationale: EF Core 10 has stable Azure SQL provider, JSON columns, complex types, and vastly better LINQ translation than EF6.
- **Confidence: High**

### Migration notes (EF6 → EF Core 10)
- Replace `System.Data.Entity.DbContext` with `Microsoft.EntityFrameworkCore.DbContext`. Namespaces change on every EF type.
- **Do not** attempt EF Core Migrations against the existing schema. Instead: schema is authoritative in `/database/`; use `OnModelCreating` fluent config to match existing tables, or scaffold with `dotnet ef dbcontext scaffold` and hand-tune. Turn Migrations off (`Database.EnsureCreated` forbidden).
- Lazy loading: EF Core requires `Microsoft.EntityFrameworkCore.Proxies` + `UseLazyLoadingProxies()` AND virtual navigation props. Prefer explicit `Include()` — audit every EF6 lazy-load site.
- `DbSet.Find` behaves the same; `Attach`/`Update` semantics differ — Update marks ALL scalar props modified. Use `Entry(e).Property(p).IsModified = true` for partial updates.
- Query behavior changes: no automatic client-side evaluation in EF Core 10 — any unmapped expression now throws at query time. Expect fixups.
- **Tracking**: default is tracked; add `.AsNoTracking()` on read-only queries (huge perf win over EF6).

### Pitfalls
- `DbContext` is not thread-safe and now has a shorter recommended lifetime. Register as **Scoped**; never inject into singletons.
- Interceptors replace EF6's `IDbCommandInterceptor` — API is similar but namespace-different.
- No `EntityFramework.SqlServer` provider concept — the SqlServer package is the provider.

---

## 3. Dependency Injection (Unity → MEDI)

### Recommended
- **`Microsoft.Extensions.DependencyInjection` 10.0.x** — built into ASP.NET Core 10. No third-party container.
- Rationale: MEDI covers 100% of Unity usage in this codebase (constructor injection, named/typed registrations are rare per the current UnityConfig). Adding Autofac/Lamar/Scrutor is unnecessary complexity.
- **Confidence: High**

### Unity → MEDI mapping
| Unity | MEDI equivalent |
|---|---|
| `container.RegisterType<IFoo, Foo>()` | `services.AddTransient<IFoo, Foo>()` |
| `container.RegisterType<IFoo, Foo>(new ContainerControlledLifetimeManager())` | `services.AddSingleton<IFoo, Foo>()` |
| `container.RegisterType<IFoo, Foo>(new HierarchicalLifetimeManager())` | `services.AddScoped<IFoo, Foo>()` |
| `container.RegisterInstance<IConfig>(cfg)` | `services.AddSingleton<IConfig>(cfg)` |
| `container.RegisterType<IFoo, Foo>("cache")` (named) | Prefer keyed services: `services.AddKeyedSingleton<IFoo, Foo>("cache")` (MEDI 8+) |
| `Unity.WebAPI` `UnityDependencyResolver` | Delete; ASP.NET Core resolves controllers from MEDI natively |

### Optional add-ons
- **Scrutor 5.x** — only if you want assembly scanning (`services.Scan(...)`) to replace Unity's convention-based registrations. Not required if registrations are enumerated in a `ServiceCollectionExtensions` class.

### Pitfalls
- `HttpContext` cannot be captured in a singleton constructor — inject `IHttpContextAccessor` and read on demand.
- Validate the graph at startup in Development: `builder.Host.UseDefaultServiceProvider(o => { o.ValidateScopes = true; o.ValidateOnBuild = true; });`.

---

## 4. AutoMapper

### Recommended
- **AutoMapper 15.x** with **`AutoMapper.Extensions.Microsoft.DependencyInjection` 15.x**.
- Rationale: Version 15 is compatible with .NET 10, has an official DI integration package, and drops static `Mapper.Instance` in favor of instance-based `IMapper`. Note: AutoMapper's licensing model shifted in 2025 (commercial support tiers) — the base package remains MIT/free for production use; verify your organization's stance.
- **Confidence: High** (technical), **Medium** (long-term licensing — see "What NOT to use")

### Eliminate the static anti-pattern
- Delete `MapperConfig.GetMapper()` and all static `Mapper.Map<T>` call sites.
- Register in `Program.cs`:
  ```csharp
  builder.Services.AddAutoMapper(cfg => { }, typeof(Program).Assembly, typeof(SomeProfile).Assembly);
  ```
- Inject `IMapper` into services/controllers. Profiles remain unchanged.
- Add unit test: `configuration.AssertConfigurationIsValid()` in a `[Fact]` — catches unmapped properties at test time.

### Alternative to consider
- **Mapperly 4.x** (source-generated, compile-time, zero-reflection). Faster and no runtime licensing risk. Realistic for new mappings; migrating dozens of existing Profiles is a bigger lift. Recommend **AutoMapper for the port, Mapperly for new code**.

---

## 5. JWT Authentication

### Recommended
- **`Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.x** (ships with ASP.NET Core 10).
- **`Microsoft.IdentityModel.Tokens` 8.x** and **`System.IdentityModel.Tokens.Jwt` 8.x** (major version bumped from the current 6.35; API is largely compatible).
- Rationale: First-party, drop-in replacement for the OWIN `Microsoft.Owin.Security.Jwt` middleware.
- **Confidence: High**

### Config approach
```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromMinutes(2), // tighten from default 5
            ValidIssuer = cfg["Apex:Jwt:Issuer"],
            ValidAudience = cfg["Apex:Jwt:Audience"],
            IssuerSigningKey = /* from Key Vault, see §9 */
        };
    });
```

### Migration notes
- Fix the current `JwtSigningKey` vs `Apex.Jwt.Secret` duplication in appSettings — one source of truth, loaded from Key Vault.
- Move from HMAC-SHA256 (symmetric) to **RSA (RS256) or ECDSA (ES256)** signing keys. Symmetric keys leak both sides on any API replica; asymmetric lets validators run with public key only. If HMAC must be kept for compatibility, rotate to a 256-bit key stored ONLY in Key Vault.
- Add `RequireHttpsMetadata = true` in Production.
- Explicit `[Authorize]` on controllers/actions; retire OWIN filter registration.

---

## 6. Password Hashing

### Recommended
- **ASP.NET Core Identity `PasswordHasher<TUser>` (PBKDF2, HMAC-SHA512, 100k+ iterations, format version 3)** via `Microsoft.AspNetCore.Identity` 10.0.x.
- Rationale: Already the closest match to the existing `Microsoft.AspNet.Identity` password hashes (v2/v3 formats are interoperable — you can validate legacy hashes and rehash on successful login). Zero new dependency. FIPS-friendly.
- **Confidence: High**

### Alternatives considered
- **BCrypt.Net-Next 4.x** — mature and fine, but forces a full re-hash migration (users must log in to rehash) with no interop with existing v2/v3 hashes.
- **Argon2 (Konscious.Security.Cryptography 1.x)** — strongest KDF (winner of PHC), but adds a native dependency, is trickier to tune on Azure App Service Linux, and again requires a full re-hash migration.

### Pattern for coexistence
1. On login, try the new `PasswordHasher.VerifyHashedPassword` — it recognizes v2 and v3 formats.
2. If `SuccessRehashNeeded` is returned, immediately compute a new v3 hash and update the user row.
3. After a defined cutover window, disallow v2 acceptance.

---

## 7. MFA / TOTP (Real MFA replacing the current bypass)

### Recommended
- **`Otp.NET` 1.4.x** — small, actively maintained, RFC 6238 (TOTP) and RFC 4226 (HOTP), no external dependencies.
- Pair with **QRCoder 1.6.x** to generate the enrollment QR code (otpauth:// URI).
- Store: `MfaSecret` (encrypted at rest — see §9 Key Vault key/wrap), `MfaEnabled` bool, `MfaRecoveryCodes` (hashed like passwords), `MfaLastUsedCounter` (to prevent replay of the same 30-second window).
- Rationale: `Otp.NET` is the community standard on .NET, MIT-licensed, no telemetry, no service dependency. `Google.Authenticator` (NuGet) is a thin wrapper around it and less flexible. ASP.NET Core Identity's `Rfc6238AuthenticationService` is internal and awkward to use standalone.
- **Confidence: High**

### Additional MFA options to layer later
- **WebAuthn / FIDO2** via `Fido2NetLib` for phishing-resistant MFA. Recommended as a Phase 2 add after TOTP is in.
- SMS/email OTP: avoid SMS as a primary factor (SIM-swap risk); email OTP acceptable as recovery only.

---

## 8. Azure Service Bus (from RabbitMQ)

### Recommended
- **`Azure.Messaging.ServiceBus` 7.19.x** (or the latest 7.x on 2026-07-31).
- **`Azure.Identity` 1.13.x** for `DefaultAzureCredential` — no connection strings in code; use Managed Identity in Azure, developer credentials locally.
- Rationale: The current-generation SDK. Avoid the legacy `Microsoft.Azure.ServiceBus` package (deprecated).
- **Confidence: High**

### Pattern replacing `RabbitMQ.Client`
- Register `ServiceBusClient` as **singleton** (it's thread-safe and pools connections).
- Register `ServiceBusSender` per queue/topic as singleton keyed by name.
- Consumers: `ServiceBusProcessor` hosted in an `IHostedService` / `BackgroundService`, with `MaxConcurrentCalls` tuned per subsystem. This replaces RabbitMQ's `EventingBasicConsumer` in the Reporting subsystem.
- Use **Topics + Subscriptions** for pub/sub (report generation fan-out). Use **Queues** for point-to-point (OCR jobs if you decide to move them off Hangfire).
- Enable **sessions** for ordered per-tenant processing where the Reporting flow depends on ordering.
- Retries: rely on the SDK's built-in policy (`ServiceBusRetryOptions`) rather than hand-rolled loops.
- Dead-letter queues: configure `MaxDeliveryCount` (default 10 is usually fine); wire a DLQ processor for visibility.

### Do NOT
- Do not carry over RabbitMQ direct-exchange semantics 1:1. Rethink topology as SB Queues + Topics; some `IBasicProperties` metadata maps to `ServiceBusMessage.ApplicationProperties`.
- Do not use `Microsoft.Azure.WebJobs.ServiceBus` — that's for Azure Functions.

---

## 9. Azure Key Vault (Secrets for JWT signing key, DB conn, etc.)

### Recommended
- **`Azure.Security.KeyVault.Secrets` 4.7.x** — get/set secrets.
- **`Azure.Security.KeyVault.Keys` 4.7.x** — if you move JWT signing to RSA/ECDSA keys stored as Key Vault keys (recommended; the key never leaves the vault, sign/verify happens via API).
- **`Azure.Identity` 1.13.x** — `DefaultAzureCredential` for auth.
- **`Azure.Extensions.AspNetCore.Configuration.Secrets` 1.4.x** — surfaces Key Vault as an `IConfiguration` source at startup.
- Rationale: First-party, integrates cleanly with `IConfiguration` and `IOptions<T>`.
- **Confidence: High**

### Pattern
```csharp
var kvUri = new Uri(builder.Configuration["Apex:KeyVault:Uri"]!);
builder.Configuration.AddAzureKeyVault(kvUri, new DefaultAzureCredential());
```
- Managed Identity on the App Service; grant "Key Vault Secrets User" (or the Keys role if you use crypto ops).
- Cache in-process; use `AzureKeyVaultConfigurationOptions.ReloadInterval` (e.g. 1 hour) for rotation.

### Pitfalls
- Cold-start latency: fetch all needed secrets at startup, not per-request.
- Don't put PII / tenant data in Key Vault — it's for secrets, not a KV store.

---

## 10. Hangfire on .NET 10 with SQL Server Persistence

### Recommended
- **`Hangfire.AspNetCore` 1.8.x** (latest on the 1.8 line as of mid-2026; note Hangfire 2.x is still in preview at time of research — do not adopt for production yet).
- **`Hangfire.SqlServer` 1.8.x** — persistent job storage on your existing Azure SQL DB (dedicated `HangFire` schema).
- Rationale: The current in-memory / no-persistence setup loses jobs on recycle — SQL storage is table-stakes and the SqlServer package is the most battle-tested.
- **Confidence: High**

### Migration notes
- The Hangfire schema is created by the library on first run (or bootstrapped via `SqlServerStorageOptions { PrepareSchemaIfNecessary = true }`). Coordinate with the existing DB migration story: run schema init once, then set `PrepareSchemaIfNecessary = false` in production.
- Dashboard: `app.UseHangfireDashboard("/hangfire", new DashboardOptions { Authorization = new[] { new ApexAdminAuthFilter() } })`. The default `LocalRequestsOnlyAuthorizationFilter` will block ALL App Service traffic (it terminates external requests as non-local). Implement a proper policy.
- Retention: set `JobExpirationTimeout` (default 24h) and enable `EnableHeavyMigrations = false` on Azure SQL to avoid long DDL on startup.
- Options for the future: **Quartz.NET 3.x** if you outgrow Hangfire's scheduling model, or **Azure Durable Functions** if you're already going event-driven for a subsystem. Not recommended as a first move.

### Pitfalls
- Hangfire's SQL storage does `TABLOCKX`-style hits on the job queue table under load — monitor and consider the `Hangfire.Pro.Redis` option (paid) only if you observe contention.
- Do not run Hangfire server in every replica without configuring queues — otherwise all replicas process the same jobs. Use `AddHangfireServer(o => o.Queues = new[] { "reports" })` etc.

---

## 11. Logging (NLog + Serilog dual → single Serilog stack)

### Recommended
- **`Microsoft.Extensions.Logging` 10.0.x** as the abstraction (ILogger<T> everywhere).
- **`Serilog.AspNetCore` 8.x** as the provider, replacing dual NLog/Serilog.
- Sinks:
  - **`Serilog.Sinks.Console` 6.x** — required for App Service Linux / container log streaming.
  - **`Serilog.Sinks.ApplicationInsights` 4.x** — Azure diagnostics integration.
  - Drop `Serilog.Sinks.File` (rolling files on App Service Linux are anti-pattern; ephemeral filesystem).
- **`Serilog.Enrichers.Environment`**, **`Serilog.Enrichers.Thread`**, **`Serilog.Exceptions`** — standard enrichers.
- Rationale: Keep Serilog (it's the more capable of the two current loggers, structured out of the box). Removing NLog eliminates the dual-write problem, config drift, and one dependency. `Microsoft.Extensions.Logging` gives ecosystem interop (EF Core, HTTP client, framework logs all flow through).
- **Confidence: High**

### Setup
```csharp
builder.Host.UseSerilog((ctx, sp, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .ReadFrom.Services(sp)
    .Enrich.FromLogContext()
    .WriteTo.Console(new CompactJsonFormatter())
    .WriteTo.ApplicationInsights(sp.GetRequiredService<TelemetryConfiguration>(), TelemetryConverter.Traces));
```

### Also add
- **OpenTelemetry** (`OpenTelemetry.Extensions.Hosting` + `OpenTelemetry.Exporter.AzureMonitor`) for distributed tracing / metrics. Not strictly required for the migration but a small marginal cost that pays off in the strangler-fig phase where requests cross old and new stacks.

---

## 12. Frontend Angular

### Recommended
- **Angular 20.x LTS** (released ~May 2025, LTS through mid-2026; check `@angular/core` latest on 2026-07-31 — if Angular 22 has shipped and stabilized, target that instead. Angular's release cadence is ~6 months major, ~18 months LTS).
- **Angular CLI 20.x** with **esbuild** as the default builder (Webpack is legacy).
- **TypeScript 5.5+** (matches Angular 20 requirement).
- **Node.js 22 LTS** for build tooling.
- **RxJS 7.8+**; adopt **Signals** for new state (Angular 16+ feature, stable in 20).
- **Standalone components** as the default (`NgModule`-less). Do not build new `NgModule`s.
- Rationale: The current AngularJS + Angular 8 hybrid must collapse to a single tree. Skipping straight to current LTS avoids doing this twice.
- **Confidence: High** (on approach), **Medium** (on exact latest version at run-time — verify via `npm view @angular/core versions` at start of work).

### Migration path (single tree, no more hybrid)
- Do **not** ngUpgrade AngularJS incrementally to Angular 20 — the AngularJS deprecation and API drift makes this a swamp. Instead:
  1. Reverse-proxy the new Angular 20 SPA at `/app-v2` while the AngularJS SPA remains at `/`.
  2. Rebuild screens feature-by-feature in Angular 20, backed by the new .NET 10 API.
  3. Redirect traffic per feature-flag until AngularJS has no active routes; then delete.

### UI framework
- **Bootstrap 5.3.x** replacing Bootstrap 3.4.1 — no jQuery dependency, CSS custom properties, dark mode. Use **`ng-bootstrap` 17.x** (native Angular components, no `bootstrap.js`), **not** `ngx-bootstrap` (less active).
- Drop **jQuery** entirely.
- Replace **Moment.js** (in maintenance mode) with **date-fns 4.x** or Angular's built-in `DatePipe` + `Intl` API.
- **Chart.js 4.x** with **ng2-charts 6.x** wrapper — API changes from 2.9 are meaningful (rewrite each chart).
- **RxJS 7.8** (Angular 20 requires ≥7.8). Lodash: keep only tree-shakeable imports (`import { debounce } from 'lodash-es'`) or replace with native.

### Testing frameworks (frontend)
- **Recommended: Jest 29.x + `jest-preset-angular` 14.x** OR **Vitest 2.x + `@analogjs/vitest-angular`**. Both are the modern default.
- Karma is EOL (retired by Angular team in v17). Jasmine syntax stays if you use Jest with jest-jasmine2 compat, but plan to convert to Jest's assertion style over time.
- **Keep Playwright** (already at 1.49; upgrade to current 1.5x) — it's the E2E winner, no reason to change.

### Confidence: High

---

## 13. Testing frameworks (.NET side)

### Recommended
- **xUnit 2.9.x** (or xUnit v3 if it has stable-GA'd for .NET 10 by 2026-07-31 — check).
- **`Microsoft.NET.Test.Sdk` 17.11+**, **`xunit.runner.visualstudio` 3.x**.
- **`FluentAssertions` 7.x** for readable assertions (note: FluentAssertions v8 moved to commercial license — pin v7 unless your org has a license).
- **`Moq` 4.20.x** (avoid 4.20.70 — telemetry incident). Alternative: **`NSubstitute` 5.x** if you prefer explicit syntax.
- **`Testcontainers` 3.x** for integration tests against a real SQL Server container.
- **`Microsoft.AspNetCore.Mvc.Testing` 10.x** + `WebApplicationFactory<T>` for in-process API integration tests.
- Rationale: xUnit is the de facto standard for ASP.NET Core; the migration from MSTest 2.2.10 is mostly `[TestMethod]`→`[Fact]` / `[TestClass]`→(none) / `Assert.AreEqual`→`Assert.Equal`. A codemod handles ~80%.
- **Confidence: High**

### Why not MSTest v3 or NUnit 4
- **MSTest v3**: viable and Microsoft-supported, but xUnit's parallel-by-default and per-test isolation are strictly better for this codebase's likely direction. Only stay on MSTest if the team explicitly wants zero learning curve.
- **NUnit 4**: fine framework, but no meaningful advantage here and less common in current ASP.NET Core tutorials/samples.

---

## 14. Reverse Proxy / Strangler-Fig Layer

### Recommended
- **YARP 2.2.x** (Yet Another Reverse Proxy) hosted as its own ASP.NET Core 10 app on Azure App Service Linux, sitting in front of both stacks.
- Rationale: (a) written in .NET so the team already knows the runtime, (b) config-driven with hot reload from JSON/Key Vault, (c) supports header/path/query-based routing needed for feature-flagged cutover, (d) trivially adds JWT validation, correlation IDs, and per-route rate limiting inline.
- **Confidence: High**

### Why not the alternatives
- **nginx**: excellent but adds an ops surface (Lua for anything dynamic, separate config lifecycle). Only choose if the team already runs nginx in production.
- **Azure Front Door**: it's a CDN + WAF + global L7 LB, not a strangler-fig router. Use Front Door in **addition** to YARP at the edge (TLS termination, WAF, geo-routing) — not instead.
- **Azure Application Gateway**: overlaps with Front Door; only if you need private VNet ingress.

### Pattern
```
Client → Azure Front Door (WAF, TLS) → YARP on App Service Linux
                                        ├─► /api/v2/*   → .NET 10 API (new)
                                        ├─► /api/*      → Legacy .NET Framework API (old, gradually vacated)
                                        ├─► /app-v2/*   → Angular 20 SPA (static, blob/CDN)
                                        └─► /*          → AngularJS SPA (static, shrinking)
```

---

## 15. Build / CI

### Recommended
- **GitHub Actions** as the primary CI, unless the org has a hard mandate for Azure Pipelines.
- Rationale: Faster iteration, better ecosystem for the .NET + Angular + Playwright combo, `dotnet` and `setup-node` first-party actions are excellent. Azure Pipelines is equally capable but slower to iterate on YAML changes.
- **Confidence: Medium** (org/team preference dominates)

### Concrete stack
- `actions/setup-dotnet@v4` with SDK 10.0.x.
- `actions/setup-node@v4` with Node 22.
- `azure/login@v2` + OIDC federated identity (no long-lived secrets) → `azure/webapps-deploy@v3`.
- Playwright: `microsoft/playwright-github-action@v1` or run `npx playwright install --with-deps` in workflow.
- Build cache: `actions/cache@v4` on `~/.nuget/packages` and `~/.npm`.
- Multi-project template: reusable workflow (`workflow_call`) for `dotnet-build-test`, `angular-build-test`, `deploy-app-service`.

### Azure App Service Linux deploy specifics
- Publish as self-contained or framework-dependent? **Framework-dependent** (App Service Linux ships .NET 10 runtime — smaller artifact, faster deploy).
- Use **ZIP deploy** (`WEBSITE_RUN_FROM_PACKAGE=1`) for immutable, atomic swaps.
- **Deployment slots**: swap-based blue/green releases; run smoke tests against the staging slot before swap.

---

## What NOT to Use

- **`Microsoft.Azure.ServiceBus`** — deprecated legacy SDK. Use `Azure.Messaging.ServiceBus`.
- **NLog** — drop entirely in favor of Serilog + `Microsoft.Extensions.Logging`. Eliminates the dual-write config drift.
- **Newtonsoft.Json** (as the default) — use `System.Text.Json` in ASP.NET Core 10. Keep Newtonsoft only for narrowly-scoped compatibility (e.g., a specific serializer contract the legacy API exposed).
- **Unity** — no reason to keep it once ASP.NET Core is in play.
- **`Microsoft.AspNet.Cors`**, **`Microsoft.AspNet.Identity`**, **`Microsoft.AspNet.WebApi.*`**, **`Microsoft.Owin.*`** — entire `Microsoft.AspNet.*` and `Microsoft.Owin.*` families are dead ends on .NET 10. Anything in these namespaces goes.
- **`EntityFramework` 6.x** — replace fully with EF Core 10. Do not run EF6 side-by-side except for a short strangler window if absolutely necessary.
- **Bower** — abandoned since 2017. Move all frontend dependencies to npm.
- **Grunt** — retire alongside AngularJS; Angular CLI + esbuild replaces it entirely.
- **Webpack 4** — end-of-life. Angular's default builder is esbuild-based.
- **Karma** — retired by Angular team in v17. Use Jest or Vitest.
- **Moment.js** — in maintenance mode; use `date-fns` or `Intl`.
- **jQuery** — no longer required once Bootstrap 5 + Angular replace Bootstrap 3.
- **AutoMapper static `Mapper` API** — instance-based `IMapper` only, injected via DI.
- **`Moq` 4.20.70** — the SponsorLink telemetry version. Pin `4.20.72+` or move to NSubstitute.
- **FluentAssertions v8+** without a commercial license — pin v7.
- **Symmetric (HMAC) JWT signing keys stored in appSettings** — move to RSA/ECDSA in Key Vault.
- **Hangfire in-memory storage** in production — always use `Hangfire.SqlServer` (or Redis) so jobs survive restart.
- **`LocalRequestsOnlyAuthorizationFilter`** on the Hangfire dashboard — blocks all traffic on App Service. Write a real authorization filter.
- **`Database.EnsureCreated()` / EF Core Migrations against the existing Azure SQL** — schema is authoritative in `/database/`; do not let EF touch DDL.
- **Minimal APIs as the port target** — use controllers for the mechanical port; introduce Minimal APIs only for greenfield endpoints.
- **ngUpgrade to bridge AngularJS 1.7 → Angular 20** — the path is unmaintained and painful. Rebuild feature-by-feature behind YARP instead.

---

## Version Verification Checklist (run at start of build)

Before locking versions in `.csproj` / `package.json`, confirm the current stable release on 2026-07-31:

```bash
# .NET SDK
dotnet --list-sdks   # expect 10.0.x

# NuGet — latest stable
dotnet package search Microsoft.EntityFrameworkCore.SqlServer --exact-match --take 1
dotnet package search Azure.Messaging.ServiceBus --exact-match --take 1
dotnet package search Hangfire.AspNetCore --exact-match --take 1
dotnet package search Serilog.AspNetCore --exact-match --take 1
dotnet package search AutoMapper --exact-match --take 1

# npm — latest stable
npm view @angular/core version
npm view @angular/cli version
npm view typescript version
npm view rxjs version
npm view @playwright/test version
```

Pin exact versions in lock files; use Renovate/Dependabot for controlled bumps thereafter.
