# Technical Concerns
_Last updated: 2026-07-31_

## Security Issues

### Critical

**Hardcoded JWT signing key committed to source**
- `src/Infrastructure/Auth/JwtTokenService.cs:20`: `private const string SigningKey = "ApexLegacyJwtSigningKey_DoNotUseInProduction_2017!!";`
- `src/API/Web.config:13`: Same key in plaintext
- `src/API/Startup.cs:52`: Falls back to hardcoded literal if appSetting is missing
- Ticket APEX-4412 opened 2019 — unresolved. Anyone who has read the repo can forge JWTs for any user or role. Must rotate to Azure Key Vault and invalidate all active tokens.

**Plaintext password comparison in AuthService**
- `src/Business/Services/AuthService.cs:119`: `if (user == null || user.PasswordHash != request.Password)` — field is named `PasswordHash` but compared directly to plain-text submitted password. No bcrypt/Argon2/PBKDF2. Credential breach = instant account takeover.

**MFA bypass: any 6-digit code accepted**
- `src/Business/Services/AuthService.cs:261–266`: Only check is `request.Code.Length == 6`. TOTP never verified against a shared secret. Broker domain users bypass MFA entirely (`line 131`). HACK comment from 2019 still ships.

**CORS wildcard on all origins, methods, and headers**
- `src/API/App_Start/WebApiConfig.cs:20–21`: `new EnableCorsAttribute("*", "*", "*")`. Combined with JWT auth, exposes entire API surface to any cross-origin request.

### High

**124 `[AllowAnonymous]` endpoints including underwriting, billing, and dashboard data**
- `UnderwritingWorkbenchController.cs`, `BillingWorkbenchController.cs`, `DashboardViewsController.cs`: numerous endpoints return policy, customer, financial, and workflow data without authentication.

**Hangfire dashboard exposed without authentication**
- `src/API/Global.asax.cs:19`: `// TODO(2018): move Hangfire dashboard behind auth` — Hangfire UI at `/hangfire` allows unauthenticated users to view, trigger, cancel, or retry background jobs.

**RabbitMQ default credentials shipped as fallback**
- `src/Reporting/Apex.Reporting.Core/ReportingSettings.cs:38,43`: User defaults to `"guest"`, password defaults to `"guest"` when appSettings absent.

**OCR simulator hard-defaults to enabled**
- `src/Infrastructure/Jobs/OcrProcessingJob.cs:396–404`: Returns `true` unless appSetting explicitly says `"false"`. `src/API/Web.config:16` also sets it to `true`. Production deployment without override would mark all OCR jobs complete with fake text.

**`compilation debug="true"` in committed Web.config**
- `src/API/Web.config:22`: Debug mode in production leaks stack traces and disables ASP.NET performance optimizations.

### Medium

**JWT auth bootstrap silently swallowed on startup failure**
- `src/API/Startup.cs:19–27`: Three try/catch blocks suppress exceptions from auth, Hangfire, and OCR setup. API can start in partially-initialized state with no observable error — only `Debug.WriteLine` called.

**E2E README exposes demo admin credentials**
- `src/Web/e2e/README.md:9`: Documents named admin account and confirms MFA bypass: `any 6 digits`.

## Technical Debt

### High

**`CustomerGodController` — 800+ line monolithic controller**
- `src/API/Controllers/CustomerGodController.cs:23–24`: Self-documented as 800+ lines. Multiple HACK comments swallow exceptions and return `ex.Message` directly (lines 70–71, 102–103) — exposes internal exception messages to clients.

**Duplicate and conflicting logging frameworks (NLog + Serilog)**
- `src/Infrastructure/Logging/NLogConfig.cs:30`: Self-declares as tech debt (APEX-882). Both initialized in `Global.asax.cs`. Two separate log files written with no correlation between them.

**Confirmed copy-paste bug: `Reactivate()` calls `Suspend()`**
- `src/Business/Services/CustomerService.cs:214`: `return Suspend(id); // FIXME(2021): copy-paste error`. Any API call to reactivate a customer silently suspends them instead. Active data corruption.

**`ClaimService.AmountDue` not subtracting payments**
- `src/Business/Services/ClaimService.cs:138`: `dto.AmountDue = i.TotalAmount; // FIXME: subtract payments`. Invoice aging and outstanding balance calculations are materially wrong.

**Dead/obsolete code still in active codebase**
- `src/Business/Services/OldCustomerManager.cs`: `[Obsolete]` since 2019; mainframe decommission was scheduled Q2 2020 — 6+ years overdue
- `src/Business/Services/LegacyClaimHelper.cs`: `[Obsolete]`; "DEAD CODE from VB6 claims module port" — TODO(2019-12) to remove
- `src/Business/Services/RatingHelper.cs`: Deprecated 2020-03 but 14 callers still use it; rates may differ from `PremiumCalculator`

### Medium

**`PolicyStatus` enum value without DB migration**
- `src/Common/Enums/PolicyStatus.cs:13`: `// TODO(2019): PendingUnderwriting was added without DB migration script`. Code and database are out of sync.

**`ClaimStatus` "Open" and "Reported" used interchangeably**
- `src/Common/Enums/ClaimStatus.cs:15`: Inconsistent usage since 2018, no authoritative resolution documented.

**Soft delete filter inconsistently applied across repositories**
- `src/Repositories/ApexDbContext.cs:47`: Some queries include `!c.IsDeleted`, others do not — data integrity gaps.

**`SyncLegacy` is a stub — mainframe sync never implemented**
- `src/Business/Services/CustomerService.cs:221–222`: Immediately returns `Ok(true)` without touching the mainframe.

**Duplicate `UnityConfig.cs`**
- Exists in both `src/Infrastructure/DI/UnityConfig.cs` and `src/API/App_Start/UnityConfig.cs`. Diverged over time.

**Static `MapperConfig.GetMapper()` anti-pattern**
- `src/Business/Mapping/ApexAutoMapperProfile.cs`: Static singleton used instead of injected `IMapper`. Lazy-initialized, thread-unsafe on first call.

### Low

**`AppConstants.LegacyPolicyFeedUrl` points at decommissioned datacenter**
- `src/Common/Constants/AppConstants.cs:25`: `http://legacy-apex.internal/api/policyfeed` — HTTP, internal hostname, old datacenter.

**`LegacyStringHelper` lookup table hardcoded "per Mike T."**
- `src/Common/Helpers/LegacyStringHelper.cs:20`: Person-dependent tribal knowledge baked into source.

## Performance Risks

### High

**Unbounded `.ToList()` on full tables — no server-side paging**
- `src/Business/Services/ClaimService.cs:179`: Loads entire invoice table into memory to build aging report
- `ClaimService.cs:100`, `BrokerService.cs:48,67`, `PolicyService.cs:61`: Similar full-table enumeration without server-side pagination

**`CustomerRepository` silently hard-limits search results to 100 rows**
- `src/Repositories/CustomerRepository.cs:38`: `.Take(100)` with no `hasMore` indicator or caller-supplied paging. Users may silently miss results.

### Medium

**`ClaimRepository` uses string-based `Include()` — eager-loads always**
- `src/Repositories/ClaimRepository.cs:27–28`: `.Include("Policy")` and `.Include("Payments")` on every claim fetch regardless of need. Type-unsafe and over-fetching.

**Double `.ToList()` materializes data twice in BrokerService**
- `src/Business/Services/BrokerService.cs:48`: `.ToList().Select(...).ToList()` — first call pulls from DB, second maps; intermediate collection holds all rows.

**OCR simulator uses `Thread.Sleep` blocking the threadpool**
- `src/Infrastructure/Jobs/OcrProcessingJob.cs:70`: `Thread.Sleep(Math.Min(delayMs, 10000))` on a ThreadPool thread — degrades throughput under concurrent document uploads.

**Dashboard queries hard-limited to `.Take(8)` without explanation**
- `src/API/Controllers/DashboardViewsController.cs:242,266,296,436,653`: Magic number 8 on top-broker and recent-activity queries.

## Reliability and Stability

### Critical

**Hangfire has no persistent storage configured**
- `src/Infrastructure/Hangfire/HangfireBootstrap.cs:17`: `// TODO(2019): add Hangfire.SqlServer storage`. Without SQL Server storage, all enqueued background jobs (email, OCR, report gen, SLA escalation) are in-process only. Any IIS app pool recycle silently drops all pending jobs.

**Startup.cs silently swallows JWT auth and Hangfire init failures**
- `src/API/Startup.cs:19–47`: Three independent try/catch blocks suppress all exceptions. API can start unauthenticated with no observable error — only `Debug.WriteLine` emitted.

### High

**Empty catch blocks suppress exceptions**
- `src/API/Controllers/DocumentsWorkbenchController.cs:698,728`: `catch { }` — no logging, no re-throw
- `src/API/Controllers/UnderwritingWorkbenchController.cs:640`: `catch { /* ignore */ }`
- `src/API/Controllers/BrowseViewsController.cs:5059`: `catch { /* skip invalid role ids */ }`
- `src/Reporting/Apex.Reporting.Api/Program.cs:73`: `catch { /* ignore */ }`
- `src/Reporting/Apex.Reporting.Worker/Program.cs:65`: `catch { /* ignore */ }`

**MFA challenge state in static in-memory dictionary**
- `src/Business/Services/AuthService.cs:69–75`: `MfaChallenges` and `ResetTokens` are static fields. State lost on any app pool recycle. Not shared across web farm nodes — password reset tokens issued on one node cannot be validated on another.

**Redis fallback to unauthenticated localhost**
- `src/Infrastructure/Caching/RedisCacheService.cs:15`: `ConnectionMultiplexer.Connect(connectionString ?? "localhost:6379")`. No password or TLS in the fallback.

## Testing Gaps

### High

**No integration tests — only unit tests and E2E**
- `tests/` contains only `Apex.Api.Tests` and `Apex.Business.Tests`. No project tests EF6 queries against a real database.

**Auth security properties not covered by unit tests**
- Plaintext password comparison and MFA bypass are not exercised in any test file.

**No CI configuration found**
- No `azure-pipelines.yml`, `Jenkinsfile`, or `.github/workflows/` — tests run manually only.

### Medium

**E2E tests require live API by default — not CI-safe**
- `src/Web/playwright.config.ts:29`: Without `ACIP_E2E_MOCK_API=1`, a live API at port 8080 with seeded data is required. Mock mode returns empty collections, causing create-flow tests to fail.

**Serial E2E execution with 0 retries**
- `playwright.config.ts:20–22`: `fullyParallel: false`, `retries: 0`, `workers: 1`. Any flakiness causes immediate pipeline failure.

## Upgrade and Migration Risks

### Critical

**AngularJS 1.x is end-of-life since December 2021**
- `src/Web/bower_components/angular/`: No security patches from Google. Active CVEs (XSS via `$sce` bypass) are unmitigated.

**Angular 8 reached end-of-life in 2020**
- `src/Web/ng8/package.json`: `@angular/core: 8.2.14`. The ngUpgrade hybrid means migration requires both the AngularJS portion and Angular module to be upgraded simultaneously — high effort, high risk.

### High

**.NET Framework 4.7.2 — mainstream support ended April 2024**
- All five C# projects target `v4.7.2`. Migration to .NET 8 requires rewriting OWIN/Katana, `System.Web`, WebAPI 2, and EF6 — effectively a full platform rewrite.

**Angular 8 requires `--openssl-legacy-provider`**
- All `ng8/` build scripts use this Node 18 compatibility shim. Signals end-of-life toolchain; limits Node version flexibility.

**Bower dependency management — deprecated since 2017**
- `package.json:10`: `"postinstall": "npx bower install"`. Bower receives no security fixes. Transitive vulnerabilities in lodash, angular-ui-router, chart.js, jquery are not tracked by `npm audit`.

### Medium

**EF6 with manual schema migrations and documented drift**
- `src/Repositories/ApexDbContext.cs:11`: Initializer disabled; migrations run manually. `PendingUnderwriting` enum value added without a migration script — schema and code are out of sync.

**Webpack 4 (ng8) — EOL and unmaintained**
- `ng8/package.json`: `webpack: 4.44.2`. webpack 5 made breaking changes; upgrading while targeting Angular 8 is non-trivial.

## Summary

| Severity | Count |
|---|---|
| Critical | 9 |
| High | 19 |
| Medium | 22 |
| Low | 6 |

**Immediate remediation needed before any production deployment:**
1. Rotate JWT signing key — move to Azure Key Vault (APEX-4412)
2. Replace plaintext password comparison with bcrypt/Argon2 hashing
3. Restrict CORS to known allowed origins
4. Lock down `[AllowAnonymous]` endpoints on sensitive controllers
5. Set `Apex.Ocr.SimulatorEnabled=false` in production config
6. Add SQL Server persistent storage to Hangfire
7. Fix `CustomerService.Reactivate()` copy-paste bug (active data corruption)
