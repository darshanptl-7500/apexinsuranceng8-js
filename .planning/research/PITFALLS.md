# PITFALLS.md — Apex Insurance Modernization

_Last updated: 2026-07-31_

Codebase-specific pitfalls to watch during the strangler-fig migration from .NET Framework 4.7.2 / AngularJS 1.7.9 + Angular 8 / RabbitMQ to .NET 10 / latest Angular / Azure Service Bus. Each pitfall references concrete file paths from `.planning/codebase/CONCERNS.md` and `.planning/codebase/CONVENTIONS.md`.

Legend — **Severity**: Critical (blocks migration or corrupts prod data) / High (large rework if missed) / Medium (recoverable but painful).

---

## 1. .NET Framework 4.7.2 → .NET 10

### 1.1 `System.Web` / `HttpContext.Current` leaks
- **Description**: ASP.NET Core has no `HttpContext.Current`. Anything that reaches for `HttpContext.Current.User`, `Request`, `Session`, `Cache`, or `Server.MapPath` breaks. Apex has multiple `BaseApiController : ApiController` subclasses (Web API 2) and a `GlobalExceptionFilter` (`src/API/Filters/GlobalExceptionFilter.cs`) — the entire filter/controller base needs replacement.
- **Warning signs**: Compile errors on `System.Web.*`, `HttpContext.Current`, `HttpConfiguration`, `IHttpActionResult`, `ApiController`. Runtime NREs in services after port when they used `HttpContext.Current.User.Identity`.
- **Prevention**: Grep the whole solution for `System.Web`, `HttpContext.Current`, `HttpContext.Items`, `HostingEnvironment`, `Server.MapPath`, `HttpRuntime.Cache`. Introduce a `ICurrentUser` abstraction and inject `IHttpContextAccessor` behind it — do NOT sprinkle `IHttpContextAccessor` through services. Replace `Server.MapPath` with `IWebHostEnvironment.ContentRootPath`.
- **Phase**: Foundation / API-migration
- **Severity**: Critical

### 1.2 Fully synchronous pipeline — async conversion risk
- **Description**: Per `CONVENTIONS.md` there is `async`/`await` *nowhere*. Every service uses `SaveChanges()` and `.ToList()`. Two failure modes: (a) leaving it sync on ASP.NET Core wastes threadpool and blows up under load, (b) converting everything at once produces a mechanical `Task<Result<T>>` sweep that changes hundreds of call sites and breaks the `Result` pattern signatures on `BaseApiController.FromResult()`.
- **Warning signs**: PRs that touch >200 files just for async. Threadpool starvation in load tests. `.Result` / `.Wait()` sprinkled to bridge sync callers → deadlock risk under `SynchronizationContext`.
- **Prevention**: Convert bottom-up per vertical slice (repo → service → controller) *behind* a feature-flagged endpoint. Never call `.Result` on a task. Adopt `Async` suffix per Microsoft convention. Regenerate `Result<T>` helpers as `Task<Result<T>>`-aware overloads rather than dual APIs.
- **Phase**: API-migration
- **Severity**: High

### 1.3 `ConfigurationManager.AppSettings` → `IConfiguration` binding
- **Description**: `Web.config` holds critical toggles: `Apex.Ocr.SimulatorEnabled`, JWT signing key (APEX-4412), `compilation debug="true"`, RabbitMQ creds. Direct `ConfigurationManager.AppSettings["Apex.Ocr.SimulatorEnabled"]` calls are scattered. `IConfiguration` is case-sensitive on Linux/JSON while `appSettings` was case-insensitive.
- **Warning signs**: Post-port, a key that "worked" silently returns null → `bool.Parse(null)` → `false` when the legacy behavior was `true`. Reference: `OcrProcessingJob.cs:396–404` defaults to `true` if unset — very easy to accidentally re-enable OCR simulator in prod.
- **Prevention**: Introduce strongly typed `IOptions<T>` classes per subsystem (`OcrOptions`, `JwtOptions`, `ReportingOptions`). Explicit `Required` validation via `services.AddOptions<T>().ValidateDataAnnotations().ValidateOnStart()`. Fail fast if a required key is missing.
- **Phase**: Foundation
- **Severity**: High

### 1.4 Unity → `Microsoft.Extensions.DependencyInjection` lifetime drift
- **Description**: `UnityConfig.RegisterType<I, C>()` with no lifetime manager is **transient**. MS.DI `AddScoped` is the sensible default for repos/services in ASP.NET Core — but Apex today gets a *new* `ApexDbContext` per resolve (via `RegisterFactory<ApexDbContext>(_ => new ApexDbContext())`). A one-to-one port that uses `AddTransient` for DbContext will create *multiple contexts per request*, breaking change tracking and `SaveChanges()` semantics that services rely on.
- **Warning signs**: `SaveChanges()` returns 0 rows unexpectedly; entities loaded in one service are "unknown" to another service in the same request; duplicate INSERT attempts.
- **Prevention**: `AddDbContext<ApexDbContext>()` (scoped by default). Audit each `RegisterType` and pick Singleton / Scoped / Transient deliberately. Note: `PolicyService` today `new PremiumCalculator()`s directly (CONVENTIONS.md) — migrate to DI, do not preserve the bypass.
- **Phase**: Foundation
- **Severity**: High

### 1.5 EF6 lazy loading → EF Core no lazy loading (N+1 explosion)
- **Description**: `BaseEntity` navigation properties are `virtual` and EF6 lazy-loads them transparently. EF Core does NOT lazy-load by default. After port, every `policy.Customer.Name` in a service either (a) returns null or (b) requires enabling `UseLazyLoadingProxies` — which then produces N+1 queries because the callers assumed cheap access.
- **Warning signs**: `NullReferenceException` on navigation properties in ported code; database SQL profiler shows explosion in query count on list endpoints; page latency 10-100× worse than legacy.
- **Prevention**: Audit every service method for navigation access; add explicit `.Include(x => x.Customer)` at the query. Do NOT enable `UseLazyLoadingProxies` as a "compatibility mode" — it hides the real problem and keeps `virtual` navs forever. Add EF Core logging in dev with `LogTo(Console.WriteLine, LogLevel.Information)` and review query counts per endpoint before merging.
- **Phase**: API-migration (per-repository slice)
- **Severity**: Critical

### 1.6 String-based `.Include("Policy")` in `ClaimRepository`
- **Description**: `src/Repositories/ClaimRepository.cs:27–28` uses `.Include("Policy")` and `.Include("Payments")` (CONCERNS.md). EF Core supports string includes but this hides typos at compile time and won't survive renames. Also — always-included nav = over-fetch.
- **Warning signs**: Runtime `InvalidOperationException: The expression 'Policy' is invalid` after entity rename; unused columns fetched in every claim query.
- **Prevention**: Convert to strongly-typed lambdas `.Include(c => c.Policy).ThenInclude(p => p.Customer)`. Split into query-specific methods rather than one over-including repository call.
- **Phase**: API-migration
- **Severity**: Medium

### 1.7 EF6 conventions vs EF Core conventions — silent column mapping drift
- **Description**: `ApexDbContext` has no Fluent API `EntityTypeConfiguration<>` classes (CONVENTIONS.md — "relies on EF conventions"). EF6 and EF Core have different defaults for: string length (EF6 nvarchar(max) implicit, EF Core same but requires HasMaxLength for sensible SQL), pluralization (EF6 pluralizes → `Customers`; EF Core doesn't → `Customer`), decimal precision (EF Core requires explicit `HasPrecision`), TPT vs TPH inheritance defaults.
- **Warning signs**: EF Core migrations diff shows unexpected DROP TABLE / RENAME COLUMN on first migration against the existing Azure SQL schema. Table not found errors at runtime.
- **Prevention**: **Never** run EF Core migrations against prod. Reverse-engineer the current schema with `dotnet ef dbcontext scaffold` first, then hand-align the ported `ApexDbContext` mapping to match. Diff the produced model against a `Script-Migration` output from EF6 and treat any delta as a bug.
- **Phase**: Foundation
- **Severity**: Critical

### 1.8 EF6 schema drift already exists (`PendingUnderwriting`)
- **Description**: `PolicyStatus.PendingUnderwriting` was added without a DB migration (CONCERNS.md, `src/Common/Enums/PolicyStatus.cs:13`). Any EF Core "code truth" reconciliation will attempt to add this. The DB is the source of truth for the modernization ("schema unchanged" per PROJECT.md).
- **Warning signs**: EF Core migration script proposes adding a value to a lookup table that doesn't exist; runtime queries reference a value the DB has never seen.
- **Prevention**: Freeze the enum → DB relationship. Decide up-front: either add the migration properly during Foundation and coordinate with DBA, or drop the code value. Do not defer.
- **Phase**: Foundation
- **Severity**: High

### 1.9 Guid primary key generation semantics change
- **Description**: `BaseEntity.Id` is `Guid` (CONVENTIONS.md — "All PKs are Guid"). EF6 with `DatabaseGeneratedOption.Identity` on Guid columns often defers to SQL `NEWSEQUENTIALID()`. EF Core default for Guid PK is client-side `Guid.NewGuid()` (non-sequential) — devastating for clustered index fragmentation on a live prod DB.
- **Warning signs**: SQL fragmentation metrics deteriorate post-cutover; insert latency creeps up over weeks.
- **Prevention**: Explicitly `.ValueGeneratedOnAdd().HasDefaultValueSql("NEWSEQUENTIALID()")` on every Guid PK in the Fluent config. Add a startup assertion that verifies at least one representative table's default constraint.
- **Phase**: Foundation
- **Severity**: High

### 1.10 Static `AutoMapper.Mapper.Map<T>()` → injected `IMapper`
- **Description**: Every service uses `Mapper.Map<PolicyDto>(entity)` via `MapperConfig.GetMapper()` (CONVENTIONS.md). Modern AutoMapper (>=10) removes the static API entirely. Every call site changes.
- **Warning signs**: Compile errors on `Mapper.Map` after upgrading AutoMapper package. Or worse — someone shims a static holder to preserve the pattern, permanently.
- **Prevention**: Introduce `IMapper` via constructor injection while porting each service. Do NOT preserve `MapperConfig.GetMapper()`. Tests today don't init the mapper (TESTING.md gap) — fix that by registering a test `MapperConfiguration` in the base test class.
- **Phase**: API-migration
- **Severity**: Medium

### 1.11 OWIN JWT middleware → ASP.NET Core `JwtBearer` parameter mismatch
- **Description**: `Startup.cs` today (`.NET Framework`) uses `[JwtAuthentication]` custom attribute plus OWIN. Token validation params in ASP.NET Core `JwtBearerOptions.TokenValidationParameters` are subtly different: default clock skew is 5 minutes; issuer/audience validation on by default; `NameClaimType` and `RoleClaimType` mappings differ. If Apex's legacy tokens claim `"role"` but the new stack looks at `ClaimTypes.Role`, `[Authorize(Roles="Admin")]` silently fails.
- **Warning signs**: Legitimate users get 401 or 403 on new stack while legacy works. `User.IsInRole("Admin")` returns false despite the JWT containing a role claim.
- **Prevention**: Explicitly set `NameClaimType`, `RoleClaimType`, `ValidIssuer`, `ValidAudience`, `ClockSkew`. Test round-trip using tokens produced by the legacy `JwtTokenService.cs` before decommissioning the legacy issuer. This intersects with 6.1 (key rotation).
- **Phase**: Foundation → Cutover
- **Severity**: Critical

### 1.12 Newtonsoft.Json → System.Text.Json semantic gap
- **Description**: `WebApiConfig.cs` uses `CamelCasePropertyNamesContractResolver` (CONVENTIONS.md — JSON is camelCase). System.Text.Json defaults differ: (a) doesn't deserialize non-public setters, (b) different `DateTime` format (`"2026-07-31T00:00:00"` vs `"2026-07-31T00:00:00.0000000+00:00"`), (c) doesn't accept quoted numbers by default, (d) case-sensitive property matching unless configured, (e) doesn't serialize `Dictionary<TKey, TValue>` with non-string keys.
- **Warning signs**: Frontend receives dates in a new format and formatters break silently; POST bodies with quoted numeric IDs get 400; enum values arrive as integers not strings; missing fields on `PolicyDto` payload.
- **Prevention**: In `Program.cs`: `AddJsonOptions(o => { o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase; o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()); o.JsonSerializerOptions.NumberHandling = AllowReadingFromString; })`. Or keep Newtonsoft via `AddNewtonsoftJson` for the strangler window — plan the switch as its own phase.
- **Phase**: API-migration
- **Severity**: High

### 1.13 `BaseApiController.FromResult()` → `IActionResult` port
- **Description**: `FromResult(Result<T>)` maps `Result.Success` → `Ok(result.Data)`, `Result.Failure` → `Content(HttpStatusCode.BadRequest, new { error = message })`, `null` → `InternalServerError()` (CONVENTIONS.md). Web API 2 `IHttpActionResult` is gone; ASP.NET Core uses `IActionResult` / `ActionResult<T>`. Every controller method changes signature.
- **Warning signs**: Frontend gets `{"error":"..."}` shape from legacy but new stack returns `ProblemDetails` (RFC 7807) — UI error toasts break.
- **Prevention**: Preserve the exact response envelope on the new stack. Wrap in an extension `this ControllerBase.FromResult<T>(Result<T>)` that produces the identical JSON. Add a contract test that hits both stacks and byte-compares the JSON response shape.
- **Phase**: API-migration
- **Severity**: High

### 1.14 Empty-catch and swallowed exceptions carried forward
- **Description**: CONCERNS.md lists multiple `catch { }` sites (`DocumentsWorkbenchController.cs:698,728`; `UnderwritingWorkbenchController.cs:640`; `BrowseViewsController.cs:5059`; both Reporting `Program.cs` files) and `Startup.cs:19–47` swallows JWT/Hangfire/OCR init. A literal port keeps them.
- **Warning signs**: Post-migration, a job silently fails and nothing appears in logs; users see empty screens because a handler returned `null`.
- **Prevention**: Treat every empty catch as an issue during the port. Log at minimum; re-throw where appropriate. Migrate `NLog + Serilog` dual-logging (CONCERNS.md APEX-882) to single `Microsoft.Extensions.Logging` + Serilog sink first so the logs land somewhere.
- **Phase**: API-migration
- **Severity**: High

### 1.15 `CustomerGodController` (800+ lines) migrated as-is
- **Description**: `src/API/Controllers/CustomerGodController.cs` is monolithic and returns raw exception messages (`return ex.Message` — CONCERNS.md). Copy-porting it perpetuates the mess and leaks internals through the new stack too.
- **Warning signs**: One PR that changes 800 lines in a single controller; ex.Message strings surfacing in frontend toasts.
- **Prevention**: Slice by route before migrating. Move each route to a smaller feature controller behind the reverse proxy, one at a time. Never port a `return ex.Message` — replace with `GlobalExceptionFilter` equivalent (a `ProblemDetails` middleware or preserved custom envelope).
- **Phase**: API-migration
- **Severity**: Medium

### 1.16 Hangfire fire-and-forget jobs lost on cutover
- **Description**: Hangfire has no persistent storage (`HangfireBootstrap.cs:17` — TODO 2019). Any pending in-process jobs at the moment of legacy shutdown vanish. Cutover with the fix applied only to the new stack means jobs enqueued in the legacy window before the switch are lost.
- **Warning signs**: Emails/OCR/report-gen not delivered for events during the cutover window.
- **Prevention**: Add `Hangfire.SqlServer` storage on **legacy** first, drain the queue, then cut over. Verify empty queue before flipping the reverse proxy.
- **Phase**: Foundation → Cutover
- **Severity**: Critical

---

## 2. AngularJS 1.7.9 + Angular 8 → latest Angular

### 2.1 Big-bang rewrite vs ngUpgrade — Angular 8 → 20+ has no bridge
- **Description**: ngUpgrade downgrade/upgrade is designed for AngularJS ↔ Angular hybrids. It does not solve the Angular 8 → 20 gap (that's a version-upgrade problem, not a hybrid problem). The `ng8/` app plus the AngularJS 1.7.9 app together form the two halves — you effectively need to migrate both **at the same time** or build a fresh app and shell URLs across the reverse proxy.
- **Warning signs**: A plan that says "just run `ng update` from 8 to 20". Attempting to upgrade Angular 8 → 9 → 10 → ... → 20 sequentially inside the existing `ng8/` tree.
- **Prevention**: Build a greenfield latest-Angular app (standalone components, esbuild, signals-ready). Route by URL via the reverse proxy: `/legacy/*` stays on AngularJS (until retired) and `/*` goes to the new Angular. Do NOT sink weeks trying to upgrade the ng8 folder in place.
- **Phase**: Foundation
- **Severity**: Critical

### 2.2 Standalone components vs NgModules
- **Description**: The ecosystem shifted to standalone components (Angular 15+ preferred, 17+ default). Teams still writing `NgModule` scaffolding waste effort and adopt an already-legacy pattern.
- **Warning signs**: New app scaffolded with `--standalone=false`. `AppModule` with 200 declarations.
- **Prevention**: Enforce `standalone: true` in the initial scaffold. Skip `NgModule` unless a specific library forces it.
- **Phase**: Frontend-rewrite
- **Severity**: Medium

### 2.3 Bootstrap 3 (AngularJS) → Bootstrap 5 or Angular Material
- **Description**: The current UI uses Bootstrap 3 conventions (implied by AngularJS era + `Chart` global in `.jshintrc`). Bootstrap 4→5 dropped jQuery, renamed `data-*` → `data-bs-*`, and reworked the grid. Angular Material is a full component-model shift.
- **Warning signs**: Copy-pasted markup renders broken; modals stop opening; `data-toggle` silently ignored.
- **Prevention**: Decide once, up front (Bootstrap 5 for lower risk, Material for a cleaner reset). Don't mix. Ship a component gallery skill/story first to lock the visual baseline given the PROJECT.md constraint "no UI redesign".
- **Phase**: Frontend-rewrite
- **Severity**: High

### 2.4 UI-Router → Angular Router — deep-link URL breakage
- **Description**: AngularJS uses UI-Router (`$state`, `$stateParams` — CONVENTIONS.md); URLs may be hash-based (`#/...` — see `gotoHash(page, path)` in `e2e/helpers/navigation.ts`). Angular Router is path-based. Bookmarks, external emails linking to `/#/customers/{id}` and browser history all break at cutover.
- **Warning signs**: Support tickets: "my bookmarks stopped working". Playwright `gotoHash` calls fail because there's no hash mode.
- **Prevention**: Configure `HashLocationStrategy` on the new Angular app for a transition period (matches legacy `#/...` URLs); flip to `PathLocationStrategy` in a later phase with 301 redirects at the reverse proxy for known bookmarkable URLs.
- **Phase**: Frontend-rewrite → Cutover
- **Severity**: High

### 2.5 Karma/Jasmine → Jest/Vitest
- **Description**: Karma is deprecated (Angular team ships web-test-runner or Jest as recommended). Existing Karma specs (`test/spec/**/*.spec.js`) rely on `$httpBackend` and `angular-mocks` — completely incompatible with Jest/Vitest.
- **Warning signs**: Trying to keep Karma running on latest Angular; ChromeHeadless flakiness after Node 22 upgrade.
- **Prevention**: Adopt Jest (or Vitest) at the start of the frontend rewrite. Do not port the existing directive placeholder specs (TESTING.md — they assert `expect(true).toBe(true)`). Rebuild coverage from scratch aligned to the new component tree.
- **Phase**: Frontend-rewrite
- **Severity**: Medium

### 2.6 Change detection: `$digest` cycle → Zone.js → Signals
- **Description**: AngularJS relies on `$scope.$apply()` / dirty checking. Angular 8 uses Zone.js. Modern Angular (17+) is moving toward signals with zoneless change detection. Mental-model shift; developers wire `setTimeout` "hack fixes" that no longer work.
- **Warning signs**: UI doesn't update after data returns; developers add `ChangeDetectorRef.detectChanges()` liberally; race conditions on modal close.
- **Prevention**: Train the team on OnPush + Observables + signals **before** writing the first feature. Adopt signals for new state; avoid `ChangeDetectorRef` calls except in interop code.
- **Phase**: Frontend-rewrite
- **Severity**: Medium

### 2.7 `$httpBackend` mocks → `HttpClientTestingModule` / MSW
- **Description**: `test-helpers.js` auto-stubs `$http` via a `$provide.decorator` global `beforeEach` (TESTING.md). The equivalent in Angular is `HttpClientTestingModule` or MSW at the fetch layer.
- **Warning signs**: Ported tests silently pass because `$httpBackend` global stub is gone but no assertion replaced it; component tests never hit a URL.
- **Prevention**: Use MSW for both unit and Playwright tests to share fixtures. In component tests, use `HttpTestingController` and assert `expectOne(url)` explicitly.
- **Phase**: Frontend-rewrite
- **Severity**: Medium

### 2.8 Bower → npm — hidden transitive vulns and duplicates
- **Description**: `package.json:10` — `"postinstall": "npx bower install"` (CONCERNS.md). Bower installs Chart.js, jquery, angular-ui-router, lodash outside `npm audit` visibility. Simply switching to npm may pull in *newer* versions with breaking behavior (moment.js is now legacy; lodash is discouraged).
- **Warning signs**: Post-migration bundle size explodes because everything got duplicated; `$` global is missing because jQuery was Bower-only.
- **Prevention**: Inventory Bower deps first. Replace deliberately: `moment` → native `Intl` or Luxon; `lodash` → native ES; `Chart.js` → latest with new API. Do not blindly npm-install AngularJS-era versions.
- **Phase**: Frontend-rewrite
- **Severity**: Medium

### 2.9 `ACIP_GLOBAL` / `ACIP_DOM` / `ACIP_API` globals
- **Description**: `.jshintrc` declares `ACIP_GLOBAL`, `ACIP_DOM`, `ACIP_API`, `Chart` as globals (CONVENTIONS.md). Modern Angular has no globals; anything relying on these must be re-wired through DI / environment.ts.
- **Warning signs**: TypeScript compile errors `Cannot find name 'ACIP_GLOBAL'`; developers add `declare global` to silence errors — anti-pattern.
- **Prevention**: Introduce an `AppConfig` service seeded from `environment.ts` / runtime `/api/config`. Ban `declare global` in the linter.
- **Phase**: Frontend-rewrite
- **Severity**: Medium

---

## 3. Reverse-proxy strangler-fig

### 3.1 JWT continuity across legacy + new stack
- **Description**: Legacy `JwtTokenService.cs` uses HS256 with a hardcoded key (CONCERNS.md APEX-4412). New stack must validate the *same* token during coexistence — but the very act of moving the secret to Key Vault and rotating it invalidates every issued token instantly. Users are forcibly logged out at cutover.
- **Warning signs**: Every user session breaks at deploy time; MFA storm because everyone re-authenticates simultaneously; broker portal downtime.
- **Prevention**: (a) Introduce Key Vault first on the *legacy* stack reading the same secret. (b) Support two `IssuerSigningKeys` (current + previous) on the new stack for a rollover window. (c) Only rotate the actual key value in a scheduled maintenance window. See also 6.1.
- **Phase**: Foundation → Cutover
- **Severity**: Critical

### 3.2 CORS interactions with the reverse proxy
- **Description**: Legacy sets `EnableCorsAttribute("*", "*", "*")` (CONCERNS.md). Post-proxy, both stacks share an origin — CORS shouldn't be needed at all for same-origin browser calls. But the reverse proxy can strip/forward `Origin` inconsistently, and the new stack applying a strict allow-list may reject requests the proxy forwards from a stale origin header.
- **Warning signs**: Random 403s from the new stack when accessed through the proxy; preflight (OPTIONS) failures on POST endpoints.
- **Prevention**: Terminate CORS at the reverse proxy (YARP or nginx) with an explicit env-scoped allow-list; new stack trusts the proxy and has CORS disabled for the internal hop. Verify with a curl matrix per environment.
- **Phase**: Foundation
- **Severity**: High

### 3.3 Response header / cookie forwarding
- **Description**: Legacy uses cookies + `localStorage` (Playwright fixture seeds both — TESTING.md `authenticatedPage`). Reverse proxies with default configs drop or rewrite `Set-Cookie` domain/path.
- **Warning signs**: User authenticates, next request comes back 401; cookie present in dev tools but not sent on subsequent request due to wrong domain scope.
- **Prevention**: YARP: enable `CookieDomain` transforms if origins differ. Nginx: `proxy_cookie_domain` and `proxy_pass_header Set-Cookie`. Verify `SameSite`, `Secure`, `HttpOnly` are correct end-to-end. Test with Playwright before flipping traffic.
- **Phase**: Foundation
- **Severity**: High

### 3.4 SignalR / WebSocket support
- **Description**: PROJECT.md doesn't list SignalR explicitly, but Apex has dashboards with "recent-activity" queries (CONCERNS.md `DashboardViewsController.cs`) — verify whether push is used. If yes, proxies need `Connection: Upgrade` handling.
- **Warning signs**: WebSocket connections fail with 400/502 through the proxy; frontend polls instead of streams.
- **Prevention**: Audit `Global.asax.cs` and `Startup.cs` for SignalR wiring. If used, configure `Upgrade` headers explicitly in YARP/nginx and validate under load.
- **Phase**: Foundation
- **Severity**: Medium

### 3.5 Path collisions between legacy and new
- **Description**: Legacy exposes `/api/*` and `/hangfire`. New stack will do the same. If both run behind the proxy, precedence rules must be explicit — a mis-ordered route sends `/api/policies` to the wrong stack silently.
- **Warning signs**: Users see stale data on one endpoint but fresh on another; A/B parity checks fail on random requests.
- **Prevention**: Route by exact path prefix, not wildcards. Default rule at the bottom of the route table returns 502, not "fall through to legacy". Log the routing decision per request during migration. Never expose both `/hangfire` endpoints — kill the legacy one immediately when the new one is up.
- **Phase**: Foundation → API-migration
- **Severity**: High

---

## 4. RabbitMQ → Azure Service Bus

### 4.1 Topic exchange semantics differ
- **Description**: Apex uses RabbitMQ topic exchange `acip.reports` → queue `q.reports.generate` → routing key `reports.generate` (PROJECT.md context). RabbitMQ routing keys use `.` and wildcards `*`/`#`. Service Bus topics use *subscriptions* with *filters* (SQL / correlation) — completely different model. A one-to-one port ignoring filters delivers every message to every subscriber.
- **Warning signs**: Worker receives messages it shouldn't; duplicated processing across subscribers.
- **Prevention**: For the narrow scope (single publisher + single consumer per PROJECT.md), collapse to a Service Bus **queue**, not a topic. Only introduce topics + subscriptions if there is a real fan-out need — do not "match RabbitMQ topology" for its own sake.
- **Phase**: Reporting-migration
- **Severity**: High

### 4.2 Message size limit
- **Description**: RabbitMQ practical default is 128 MB; Service Bus Standard is **256 KB**, Premium is 100 MB (with claims-check pattern for larger). Reporting messages that carry a full report payload will hit the limit.
- **Warning signs**: `MessageSizeExceededException` at send; messages start failing after a feature ships that adds fields to the report request.
- **Prevention**: Inspect the current payload shape in `Apex.Reporting.Api/Program.cs`. If payloads exceed ~200 KB, use claims-check (store blob → Azure Storage, put URI in the message). Premium SKU only if needed. Add a size assertion in the publisher.
- **Phase**: Reporting-migration
- **Severity**: High

### 4.3 Duplicate detection / DLQ not configured
- **Description**: Service Bus DLQ is on by default; RabbitMQ dead-lettering was likely not configured in Apex. Duplicate detection is *off* by default and can only be enabled at queue creation time (not editable later).
- **Warning signs**: Duplicate report emails during retries; DLQ growing silently with no monitoring.
- **Prevention**: Enable duplicate detection at queue creation with a 10-minute window; set `MessageId` to a deterministic value (e.g., report request GUID); set up a DLQ alert (Azure Monitor) from day one.
- **Phase**: Reporting-migration
- **Severity**: High

### 4.4 Peek-lock vs delete-on-receive
- **Description**: Default in the .NET SDK is peek-lock (at-least-once). The current RabbitMQ worker likely uses manual ack. Semantics look similar but retry/lock-renew is different — long-running report generation can lose the lock and the message is redelivered while the first attempt is still running.
- **Warning signs**: Two identical reports generated; `MessageLockLostException` in logs.
- **Prevention**: Use `ServiceBusProcessor` with `MaxAutoLockRenewalDuration` tuned longer than the worst-case report time; make handlers idempotent (dedupe key at persistence layer). Never use `ReceiveAndDelete` for report jobs.
- **Phase**: Reporting-migration
- **Severity**: High

### 4.5 Long-polling vs push
- **Description**: RabbitMQ push via consumer callback. Service Bus SDK's `ServiceBusProcessor` is push-like but underneath uses long polling; developers unfamiliar treat it as sync polling and add their own `while(true)` loop → hammer the service or hit throttling.
- **Warning signs**: `ServiceBusException: The request was terminated because the entity is being throttled`; CPU-bound consumer.
- **Prevention**: Use `ServiceBusProcessor` (managed processor) exclusively, not `ServiceBusReceiver.ReceiveMessagesAsync` in a hot loop.
- **Phase**: Reporting-migration
- **Severity**: Medium

### 4.6 Session support (ordering guarantees)
- **Description**: If report ordering per customer matters (e.g., cancellation before renewal report), Service Bus sessions are the mechanism — but they require `RequiresSession = true` at queue creation and a session-aware processor.
- **Warning signs**: Out-of-order report generation post-migration where legacy happened to preserve order via a single-consumer worker.
- **Prevention**: Confirm current ordering guarantees in `Apex.Reporting.Worker/Program.cs`. If any callers rely on ordering, enable sessions from the start.
- **Phase**: Reporting-migration
- **Severity**: Medium

### 4.7 Local dev — Service Bus emulator
- **Description**: Microsoft released a Service Bus emulator in September 2024 (Linux Docker). Older docs / dev habits point to "there is no emulator, connect to a dev namespace". Devs on macOS especially will hit surprises with Azure AD auth.
- **Warning signs**: PRs testing against a shared dev Service Bus namespace; test isolation broken across developers; CI builds racing on the same queue.
- **Prevention**: Adopt the emulator for local + CI. Document setup in the same place as the existing Playwright/API dev notes. Isolate per-CI-job queue name (`apex-ci-{run-id}`) as a fallback.
- **Phase**: Reporting-migration
- **Severity**: Medium

### 4.8 RabbitMQ default `guest/guest` credential leak carried forward
- **Description**: `ReportingSettings.cs:38,43` defaults user/pass to `"guest"` (CONCERNS.md). If the Service Bus port copies the "fallback default" pattern with a real connection string, that string ends up committed too.
- **Warning signs**: Any `?? "Endpoint=sb://..."` fallback in code.
- **Prevention**: No fallback. Fail fast if `Apex:Reporting:ServiceBus:ConnectionString` is missing. Use Managed Identity in Azure, not connection strings.
- **Phase**: Reporting-migration
- **Severity**: High

---

## 5. Database / EF migration (schema unchanged)

### 5.1 Soft-delete filter as global query filter changes semantics
- **Description**: `ApexDbContext.cs:47` — some queries filter `!c.IsDeleted`, others don't (CONCERNS.md — "inconsistently applied"). If EF Core adds a global query filter `HasQueryFilter(e => !e.IsDeleted)` on `BaseEntity`, every query on the new stack starts filtering — including the ones that historically returned soft-deleted rows on purpose (maybe audit UIs, reports).
- **Warning signs**: A report shows fewer rows on the new stack than the legacy stack for the same date range; audit screens go blank; user-facing "restore deleted customer" workflow returns "not found".
- **Prevention**: Before enabling global filter, grep every service for `IsDeleted` handling. Enable per-entity, not blanket on `BaseEntity`. Use `IgnoreQueryFilters()` explicitly at every call site that needs deleted rows. Run a shadow-traffic parity check per endpoint.
- **Phase**: API-migration
- **Severity**: Critical

### 5.2 `.ToList()` full-table reads scale worse under async
- **Description**: `ClaimService.cs:179`, `PolicyService.cs:61`, `BrokerService.cs:48,67` all `.ToList()` full tables (CONCERNS.md). Under sync EF6 they were slow but predictable. Under async EF Core they hold connections longer and can starve the connection pool.
- **Warning signs**: Random `InvalidOperationException: Timeout waiting for a connection from the pool`.
- **Prevention**: Introduce server-side paging as part of the port for these methods. Don't fix in a follow-up — the async pool sensitivity makes it a shipping bug.
- **Phase**: API-migration
- **Severity**: High

### 5.3 Stored procedures — EF Core `FromSqlRaw` pattern
- **Description**: PROJECT.md keeps stored procedures (`usp_*`) as-is. EF6 `Database.SqlQuery<T>(...)` differs from EF Core `FromSqlRaw` / `FromSqlInterpolated`. EF Core requires the returned type to be either an entity or a `DbSet<T>` with `HasNoKey()` for keyless results — different from EF6's projection freedom.
- **Warning signs**: `The required column 'X' was not present in the results of a 'FromSql' operation`; injection risk if devs use string concat instead of interpolation.
- **Prevention**: Define keyless entity types via `modelBuilder.Entity<T>().HasNoKey().ToView(null)` for each sproc result shape. Only use `FromSqlInterpolated` (parameterized). Ban string concat via analyzer/lint.
- **Phase**: API-migration
- **Severity**: High

### 5.4 `CustomerRepository.Take(100)` silent limit
- **Description**: `CustomerRepository.cs:38` — `.Take(100)` with no `hasMore` (CONCERNS.md). Any port that preserves this "for compatibility" preserves the bug. Any port that removes it silently causes full-table reads on customer search.
- **Warning signs**: User complains "I can't find customer" (still capped at 100); or new stack OOM on customer list endpoint.
- **Prevention**: Introduce cursor pagination as part of the port and update the frontend to send/consume `pageToken` in the same phase. Do not leave the magic 100.
- **Phase**: API-migration
- **Severity**: Medium

### 5.5 `Reactivate() calls Suspend()` (active data corruption) migrated as-is
- **Description**: `CustomerService.cs:214` — literal copy-paste bug (CONCERNS.md). A port that preserves it perpetuates active data corruption.
- **Warning signs**: PR review sees `return Suspend(id)` inside `Reactivate`.
- **Prevention**: Every FIXME in touched files is a required fix during the port. Add a checklist: for each service, sweep FIXMEs and either fix or ticket them explicitly. Don't just move them.
- **Phase**: API-migration
- **Severity**: Critical

### 5.6 `ClaimService.AmountDue` not subtracting payments migrated as-is
- **Description**: `ClaimService.cs:138` — `dto.AmountDue = i.TotalAmount;` (CONCERNS.md). Aging is wrong. Same as 5.5.
- **Prevention**: Same as 5.5.
- **Phase**: API-migration
- **Severity**: High

---

## 6. Security remediation

### 6.1 Rotating the JWT signing key breaks every issued token
- **Description**: Hardcoded key in source and Web.config (`JwtTokenService.cs:20`, `Web.config:13`, `Startup.cs:52` fallback — CONCERNS.md). Rotating the value invalidates every active token immediately.
- **Warning signs**: Immediate mass 401s at rotation time.
- **Prevention**: Staged rollover: (a) add Key Vault + secondary key as `TokenValidationParameters.IssuerSigningKeys` (list), keep signing with old key. (b) After a grace period (max token TTL), start signing with new key. (c) Remove old key from validation list. Coordinate with 3.1.
- **Phase**: Foundation
- **Severity**: Critical

### 6.2 Password rehashing at next login
- **Description**: `AuthService.cs:119` compares `PasswordHash != request.Password` (plaintext — CONCERNS.md). Direct switch to bcrypt/Argon2 means no existing user can log in (their DB value is plaintext, not a hash).
- **Warning signs**: 100% login failure at deploy.
- **Prevention**: Dual-path login: on successful match against plaintext, hash the password with bcrypt/Argon2 and store it, mark the row `PasswordFormat = 'v2'`. On next login, verify against the hash. After a defined migration window, forcibly reset accounts that never logged in. Never write plaintext.
- **Phase**: Foundation
- **Severity**: Critical

### 6.3 MFA enforcement with existing users unenrolled
- **Description**: `AuthService.cs:261–266` accepts any 6-digit code (CONCERNS.md). Turning on real TOTP verification without an enrollment flow locks every user out.
- **Warning signs**: 100% MFA challenge failure at deploy for users who never enrolled.
- **Prevention**: Add enrollment flow first (QR code + confirmation). Force enrollment at next login with a grace period. Only enforce verification once every active user has a `TotpSecret`. Track migration state per user.
- **Phase**: Foundation
- **Severity**: Critical

### 6.4 `[AllowAnonymous]` on 124 sensitive endpoints
- **Description**: Underwriting, Billing, Dashboard controllers marked `[AllowAnonymous]` (CONCERNS.md). A port that keeps the attributes ships the vulnerability on the new stack too.
- **Warning signs**: `[AllowAnonymous]` count on the new stack matches legacy.
- **Prevention**: New stack default is `[Authorize]` at the base controller. Every `[AllowAnonymous]` on the new stack requires an explicit ADR entry justifying it.
- **Phase**: API-migration
- **Severity**: Critical

### 6.5 Hangfire dashboard behind auth
- **Description**: `Global.asax.cs:19` — TODO from 2018 to move behind auth (CONCERNS.md). The new stack must ship with dashboard auth on day one.
- **Prevention**: `app.UseHangfireDashboard("/hangfire", new DashboardOptions { Authorization = new [] { new AdminOnlyAuthorizationFilter() } });`.
- **Phase**: Foundation
- **Severity**: High

### 6.6 E2E README with demo admin credentials
- **Description**: `src/Web/e2e/README.md:9` exposes admin account + "MFA is any 6 digits" (CONCERNS.md).
- **Warning signs**: File still committed to a public / accessible repo after modernization.
- **Prevention**: Sanitize before public repo exposure; move credentials to CI secrets; keep only structural instructions in README.
- **Phase**: Foundation
- **Severity**: Medium

---

## 7. Testing / CI

### 7.1 No CI = no regression baseline
- **Description**: No `.github/workflows/`, no `azure-pipelines.yml` (CONCERNS.md, TESTING.md). Migration without CI = every change is a manual verification.
- **Warning signs**: PRs merged without running full test suite; drift between "works on my machine" and reality.
- **Prevention**: Stand up GitHub Actions (or Azure DevOps) as the first Foundation phase. MSTest + Playwright + linters on every PR. Block merges without green build.
- **Phase**: Foundation
- **Severity**: Critical

### 7.2 Playwright depends on live seeded data
- **Description**: Default requires live API on `:8080` with seeded data (TESTING.md, `playwright.config.ts:29`). Mock mode returns empty collections and create-flows `test.skip`. Neither is CI-friendly.
- **Warning signs**: CI job passes because every test skipped.
- **Prevention**: Add a deterministic seeder that runs before Playwright in CI (dockerized SQL fixture or REST-based seed script). Ban `test.skip()` in CI environment via `forbidOnly`-style config for skips. Measure ratio of executed vs skipped tests as a gate.
- **Phase**: Foundation → API-migration
- **Severity**: High

### 7.3 Placeholder Karma specs `expect(true).toBe(true)`
- **Description**: Directive specs are stubs (TESTING.md gap, CONCERNS.md). Porting them to Jest is wasted work.
- **Prevention**: Do not port. Delete before starting frontend rewrite. Rebuild real specs during the rewrite phase.
- **Phase**: Frontend-rewrite
- **Severity**: Low

### 7.4 Migrating tests before code = tests fail on old code; migrating code before tests = no safety net
- **Description**: Vertical-slice migration means tests must move with the code they cover, not before or after.
- **Warning signs**: A phase that says "port all tests first" or "port all code first".
- **Prevention**: Slice by domain (Customer → Policy → Claims → ...). For each slice: port the tests to the new stack in the same PR as the ported code. Keep the legacy MSTest suite running on the legacy tree until that slice is dark.
- **Phase**: API-migration
- **Severity**: High

### 7.5 `null` DbContext in FakeRepository tests
- **Description**: Business tests pass `null` for `ApexDbContext` (TESTING.md, CONCERNS.md). Any ported service that starts using `_context` directly will crash the tests.
- **Prevention**: Introduce a real in-memory / SQLite-backed test DbContext for EF Core. Ban `null` DbContext in the new test base class.
- **Phase**: API-migration
- **Severity**: Medium

### 7.6 AutoMapper not initialized in tests
- **Description**: `MapperConfig.GetMapper()` not configured in test projects (TESTING.md gap). After moving to injected `IMapper`, tests need a real `IMapper` instance.
- **Prevention**: Test base class registers `MapperConfiguration` with all profiles; `mapper = config.CreateMapper()`. Call `AssertConfigurationIsValid()` in a smoke test.
- **Phase**: API-migration
- **Severity**: Medium

---

## 8. Cutover

### 8.1 No rollback plan per feature cut
- **Description**: Strangler-fig means every feature cut is a mini-deploy. Without a rehearsed rollback (proxy config flip), a bad cut takes production down.
- **Warning signs**: Rollback plan mentions "restore from backup" as step 1.
- **Prevention**: Rollback = revert the reverse-proxy route table entry to point back at legacy. Practice it in staging for each feature cut. Keep legacy running warm until the feature is proven for N days.
- **Phase**: Cutover
- **Severity**: Critical

### 8.2 No parity measurement (dark traffic / shadow)
- **Description**: Feature parity is a PROJECT.md non-negotiable. Without measured parity, cutovers ship regressions.
- **Warning signs**: "It looks the same" as the acceptance criterion.
- **Prevention**: For each endpoint being cut, run dark traffic: reverse proxy sends the request to both stacks, returns the legacy response, and logs response-body diffs. Automate diffing (ignore volatile fields like timestamps). Cut only when diff rate is under an agreed threshold.
- **Phase**: Cutover
- **Severity**: High

### 8.3 Cutting over during quarterly reporting cycle
- **Description**: Reporting subsystem migration + insurance quarterly close (typical Q1/Q2/Q3/Q4 end-of-month reporting spikes) = worst-case timing.
- **Warning signs**: Deploy calendar overlaps with a known reporting window.
- **Prevention**: Get the actual reporting calendar from the business. Block deploys within ±3 days of quarter-end / month-end for the reporting subsystem specifically.
- **Phase**: Cutover
- **Severity**: High

### 8.4 No stakeholder sign-off per feature
- **Description**: PROJECT.md lists ≥70% test coverage as a gate — but stakeholder acceptance is what makes a feature "cutover-ready". Skipping this makes rollbacks political rather than technical.
- **Warning signs**: Cutovers scheduled without a named business owner sign-off.
- **Prevention**: Per feature: (a) technical parity report (from 8.2), (b) named business owner sign-off in writing, (c) explicit rollback rehearsal record. All three before proxy flip.
- **Phase**: Cutover
- **Severity**: High

### 8.5 Hangfire in-flight jobs and MFA/reset tokens in static memory lost
- **Description**: `AuthService.cs:69–75` — `MfaChallenges` and `ResetTokens` are static in-memory dictionaries (CONCERNS.md). Legacy shutdown at cutover erases in-flight password resets and MFA challenges instantly.
- **Warning signs**: Users mid-reset get "invalid token" at cutover moment.
- **Prevention**: Move MFA/reset state to Redis (which is already partially wired — `RedisCacheService.cs`, though currently with insecure fallback per CONCERNS.md) before cutover. Fix the localhost fallback first (see 6.x). Drain reset window before flipping.
- **Phase**: Cutover
- **Severity**: Critical

---

## Cross-cutting: things that will bite regardless of which stack you're touching

- **Dead code still in prod**: `OldCustomerManager.cs`, `LegacyClaimHelper.cs`, `RatingHelper.cs` (CONCERNS.md). Porting them wastes weeks. Delete during Foundation, not "later".
- **Duplicate `UnityConfig.cs`** in both `src/Infrastructure/DI/` and `src/API/App_Start/` (CONCERNS.md). Only one will be ported — pick the canonical version explicitly, don't merge blindly.
- **`AppConstants.LegacyPolicyFeedUrl`** points at a decommissioned datacenter over HTTP (CONCERNS.md). If any code path still calls it, it'll fail silently on the new stack (no more implicit tolerance of unreachable internal hostnames).
- **`OcrProcessingJob.SimulatorEnabled` defaulting to true** (CONCERNS.md) — must be flipped in every config before any deploy of the new stack.
- **Serilog + NLog dual logging** — collapse to one before starting the port; otherwise every ported service has to decide, and inconsistency compounds.

---

## Recommended phase ordering to avoid the sharpest edges

1. **Foundation**: CI, reverse proxy, Key Vault + JWT staged rollover, Serilog only, Hangfire persistent storage on *legacy* first, greenfield Angular app scaffold (standalone), Service Bus emulator wired for local dev, EF Core scaffold + fluent mapping to match existing schema.
2. **Security remediation prerequisites**: password dual-hash path, MFA enrollment flow, Redis-backed reset/MFA state — all *on legacy* before any cutover.
3. **API-migration** in vertical slices (Customer → Policy → Quote → Bind → Claim → Underwriting → Billing → Reports → Scale entities), each with tests co-ported, dark-traffic parity, and rollback rehearsal.
4. **Frontend-rewrite** in parallel, route by URL prefix through the proxy.
5. **Reporting messaging** cutover as its own phase — Service Bus queue (not topic), sessions only if ordering matters, DLQ + duplicate detection on from creation.
6. **Cutover per feature** — dark traffic → parity report → business sign-off → rollback rehearsal → flip → observe → decommission legacy slice.
7. **Legacy retirement** only after ≥70% coverage on new stack and all 9 critical + 19 high items in `CONCERNS.md` closed.
