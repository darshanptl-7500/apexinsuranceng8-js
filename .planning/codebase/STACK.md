# Technology Stack
_Last updated: 2026-07-31_

## Languages & Runtime

| Language | Runtime | Notes |
|---|---|---|
| C# | .NET Framework 4.7.2 | All backend projects (API, Business, Repositories, Infrastructure, Common, Reporting) |
| JavaScript | Node.js ≥14 (dev tooling) | AngularJS 1.7.9 frontend (runtime in browser) |
| TypeScript 3.5.3 | Node.js 10–14 (build only) | Angular 8 hybrid tranche (ng8/) |
| SQL | SQL Server / Azure SQL | Stored procedures, views, schema migrations in /database/ |
| PowerShell | PowerShell 5.1 / Core | Build and deployment scripts in /scripts/ and /build/ |

## Frameworks & Libraries

### Backend (.NET Framework 4.7.2)

| Framework / Library | Version | Purpose |
|---|---|---|
| ASP.NET Web API 2 | 5.2.7 | REST API framework (System.Web.Http); hosted on IIS/IIS Express |
| OWIN / Katana | 4.2.2 | OWIN middleware pipeline; JWT bearer middleware |
| Entity Framework 6 | 6.4.4 | ORM for SQL Server; Code-First with DbContext (ApexDbContext) |
| Hangfire.Core | 1.7.37 | Background job scheduling (OCR processing, heartbeat jobs) |
| Unity IoC Container | 5.11.10 | Dependency injection (Unity.WebAPI adapter 5.4.0 for Web API) |
| AutoMapper | 8.1.1 | DTO ↔ Entity mapping profiles |
| Microsoft.AspNet.Identity | 2.2.4 | User identity and password management base |
| Serilog | 2.12.0 + Sinks.File 5.0.0 | Structured application logging to rolling files |
| NLog | 4.7.15 | Secondary logging framework (dual-stack logging config) |
| Newtonsoft.Json | 13.0.3 | JSON serialization across all projects |
| StackExchange.Redis | 2.6.122 | Redis cache client (RedisCacheService); fallback to MemoryCacheService |
| RabbitMQ.Client | 5.2.0 | AMQP messaging client (Reporting subsystem) |
| System.IdentityModel.Tokens.Jwt | 6.35.0 | JWT token creation and validation |
| Microsoft.IdentityModel.Tokens / JsonWebTokens | 6.35.0 | Token validation parameters; symmetric key signing (HMAC-SHA256) |
| Microsoft.Owin.Security.JWT / OAuth | 4.2.2 | OWIN JWT bearer authentication middleware |
| Microsoft.AspNet.Cors | 5.2.7 | CORS support for Web API |

### Frontend (Browser SPA)

| Framework / Library | Version | Purpose |
|---|---|---|
| AngularJS | 1.7.9 | Primary SPA framework (legacy; majority of the UI) |
| Angular 8 | 8.2.14 | Modern Angular tranche using ngUpgrade for hybrid coexistence |
| Angular UI-Router | 1.0.30 | Client-side routing for AngularJS |
| angular-translate | 2.19.0 | i18n / internationalization |
| Bootstrap | 3.4.1 | CSS grid and UI components |
| jQuery | 3.6.4 | DOM utilities; Bootstrap dependency |
| Lodash | 4.17.21 | Utility functions |
| Moment.js | 2.29.4 | Date/time formatting |
| Chart.js | 2.9.4 | Dashboard charting |
| RxJS | 6.5.5 | Reactive streams (Angular 8 tranche) |
| zone.js | 0.9.1 | Angular change detection |

## Dependencies

### Key NuGet Packages

| Package | Version | Purpose |
|---|---|---|
| AutoMapper | 8.1.1 | DTO/Entity object mapping |
| EntityFramework | 6.4.4 | Data access ORM |
| EntityFramework.SqlServer | 6.4.4 | SQL Server provider for EF6 |
| Hangfire.Core | 1.7.37 | Background job framework |
| Microsoft.AspNet.Cors | 5.2.7 | Web API CORS policy |
| Microsoft.AspNet.Identity.Core | 2.2.4 | ASP.NET Identity base |
| Microsoft.AspNet.Identity.Owin | 2.2.4 | OWIN integration for Identity |
| Microsoft.AspNet.WebApi.Core | 5.2.7 | Core Web API runtime |
| Microsoft.AspNet.WebApi.WebHost | 5.2.7 | IIS hosting for Web API |
| Microsoft.IdentityModel.JsonWebTokens | 6.35.0 | JWT handler (IdentityModel) |
| Microsoft.IdentityModel.Tokens | 6.35.0 | Token signing/validation primitives |
| Microsoft.Owin.Security.Jwt | 4.2.2 | JWT bearer authentication |
| Microsoft.Owin.Security.OAuth | 4.2.2 | OAuth2 token endpoints |
| Newtonsoft.Json | 13.0.3 | JSON serialization |
| NLog | 4.7.15 | Logging framework |
| RabbitMQ.Client | 5.2.0 | RabbitMQ AMQP messaging |
| Serilog | 2.12.0 | Structured logging |
| Serilog.Sinks.File | 5.0.0 | File sink for Serilog |
| StackExchange.Redis | 2.6.122 | Redis client |
| System.IdentityModel.Tokens.Jwt | 6.35.0 | JWT token handler |
| Unity | 5.11.10 | IoC container |
| Unity.WebAPI | 5.4.0 | Unity adapter for Web API DI |
| MSTest.TestAdapter / MSTest.TestFramework | 2.2.10 | Unit test framework |

### Key npm / Bower Packages

| Package | Version | Purpose |
|---|---|---|
| @playwright/test | ^1.49.1 | End-to-end browser testing |
| angular (Bower) | 1.7.9 | AngularJS SPA runtime |
| @angular/* | 8.2.14 | Angular 8 ngUpgrade hybrid |
| grunt | ^1.6.1 | AngularJS build task runner |
| grunt-karma | ^4.0.2 | Karma test runner integration |
| karma + karma-jasmine | ^6.4.2 / ^5.1.0 | Unit test runner |
| jasmine-core | ^5.1.1 | JavaScript test framework |
| webpack | 4.44.2 | Angular 8 module bundler |
| sass | ^1.69.5 | CSS preprocessor |
| bower | ^1.8.14 | Frontend package manager |

## Configuration

| File | Location | Purpose |
|---|---|---|
| `Web.config` | `src/API/` | ASP.NET app config; references appSettings and connectionStrings configs |
| `appSettings.config.template` | `config/` | Template for runtime settings (JWT secret, OCR endpoint/key, SMTP, Hangfire, feature flags) |
| `connectionStrings.config.template` | `config/` | Template for database connection string (Azure SQL / LocalDB) |
| `App.config` | `src/Repositories/`, `src/Reporting/*/` | Per-project app config files |
| `NuGet.config` | root | Restricts package source to nuget.org only |
| `karma.conf.js` | `src/Web/` | Karma unit test configuration |
| `playwright.config.ts` | `src/Web/` | Playwright E2E test configuration |
| `Gruntfile.js` | `src/Web/` | Grunt build task definitions (serve, build, test, SASS, uglify, etc.) |
| `webpack.config.js` | `src/Web/ng8/` | Webpack config for Angular 8 bundle |
| `angular.json` | `src/Web/ng8/` | Angular CLI workspace config |
| `tsconfig.json` | `src/Web/ng8/` | TypeScript compiler settings |

### Key App Settings (from template)

| Key | Purpose |
|---|---|
| `Apex.Environment` | Runtime environment name (Development / Production) |
| `Apex.Api.BaseUrl` | API base URL for cross-service calls |
| `Apex.Jwt.Secret` | JWT HMAC signing secret |
| `Apex.Jwt.ExpiryMinutes` | JWT token lifetime (default 480 minutes) |
| `Apex.FileUpload.MaxBytes` | Maximum upload file size (50 MB) |
| `Apex.Ocr.VendorEndpoint` | External OCR vendor HTTP endpoint |
| `Apex.Ocr.ApiKey` | OCR vendor API key |
| `Apex.Ocr.SimulatorEnabled` | Flag to run simulated OCR instead of real vendor |
| `Apex.Smtp.Host / Port` | SMTP server for email notifications |
| `Apex.Reports.OutputShare` | UNC path for generated report output |
| `Apex.Hangfire.DashboardEnabled` | Enable/disable Hangfire web dashboard |
| `Apex.FeatureFlags.CacheMinutes` | Feature flag cache TTL |
| `Apex.Reporting.RabbitMq.*` | RabbitMQ connection settings |
| `JwtSigningKey` | OWIN JWT middleware signing key (duplicate of Apex.Jwt.Secret — FIXME) |

## Build & Tooling

| Tool | Purpose |
|---|---|
| MSBuild (Visual Studio 2019 Build Tools) | Compile all .NET Framework 4.7.2 projects |
| NuGet CLI | Restore NuGet packages prior to build |
| Grunt | Frontend AngularJS build: SASS compilation, JS concatenation, uglification, asset versioning |
| Webpack 4 | Bundle Angular 8 ngUpgrade tranche (`ng8/`) |
| PowerShell scripts | Build orchestration: `build.ps1`, `ci-build.ps1`, `Deploy-Api-AzureZip.ps1`, `Apply-Database.ps1`, `Seed-Database.ps1`, `Start-Api.ps1`, `Start-ReportingPlatform.ps1`, `Run-UnitTests.ps1` |
| MSTest 2.2.10 | .NET unit test framework (`tests/` directory) |
| Karma + Jasmine | AngularJS unit tests |
| Playwright 1.49.1 | End-to-end browser tests (`e2e/` directory; Chromium) |

## Package Management

| Manager | Scope | Notes |
|---|---|---|
| NuGet (nuget.exe CLI) | .NET backend packages | Configured in `NuGet.config`; `packages/` directory |
| npm | Frontend devDependencies (Grunt, Playwright, Webpack toolchain) | `package.json` in `src/Web/` |
| Bower | Frontend runtime dependencies (AngularJS, Bootstrap, jQuery, Lodash, etc.) | `bower.json` in `src/Web/`; auto-installed via npm postinstall hook |
