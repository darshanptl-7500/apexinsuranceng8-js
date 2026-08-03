# Apex Commercial Insurance Platform (ACIP)

Brownfield commercial insurance platform: **AngularJS 1.7.9** SPA + **ASP.NET Web API 2** (.NET Framework 4.7.2) + **SQL Server / LocalDB**.

Use this guide to install dependencies, create the database, and run the API and UI locally.

---

## Prerequisites

| Component | Notes |
|-----------|--------|
| **Windows** 10/11 | Required for LocalDB + IIS Express |
| **Visual Studio 2019+** or Build Tools | Workload: *ASP.NET and web development* (includes MSBuild + IIS Express) |
| **.NET Framework 4.7.2** | Developer Pack |
| **SQL Server LocalDB** | Default: `(localdb)\MSSQLLocalDB` (ships with VS) |
| **Node.js** 14+ | For SPA (`npm` / Bower / Grunt) |
| **Chrome** | For Karma unit tests |
| **sqlcmd** | Used by database scripts (SQL Server tools) |

Optional: full SQL Server 2016+ instead of LocalDB (change connection strings).

---

## Quick start (LocalDB)

From the **repo root** in PowerShell:

### 1. Restore and build .NET

```powershell
nuget restore ApexInsurance.sln
# or:
msbuild ApexInsurance.sln /t:Restore

.\build\build.ps1 -Configuration Debug
```

Or open `ApexInsurance.sln` in Visual Studio and **Build Solution**.

### 2. Create and seed the database

API `Web.config` defaults to LocalDB database `ApexInsurance`:

```powershell
.\scripts\Apply-Database.ps1 -ServerInstance "(localdb)\MSSQLLocalDB" -Recreate
.\scripts\Seed-Database.ps1 -ServerInstance "(localdb)\MSSQLLocalDB"
```

Skip large volume seed if you want a lighter DB:

```powershell
.\scripts\Seed-Database.ps1 -ServerInstance "(localdb)\MSSQLLocalDB" -SkipHarness -SkipVolumeExpansion
```

### 3. Start the API (port 8080)

```powershell
.\scripts\Start-Api.ps1
```

Health check: [http://localhost:8080/api/health](http://localhost:8080/api/health)

Leave this terminal running.

### 4. Start the SPA (port 9000) — AngularJS + Angular 8 hybrid

```powershell
cd src\Web
npm install
npx bower install
npm run install:ng8
npm run start:hybrid
```

Open: [http://localhost:9000/](http://localhost:9000/) and hard-refresh.

Login should show **Angular 8 · ngUpgrade** — both frameworks are live in one SPA (ngUpgrade).

If the UI is blank after a bad build:

```powershell
npm run use:shim
npm start
```

See [docs/angularjs-angular8-hybrid-migration.md](docs/angularjs-angular8-hybrid-migration.md).

The SPA calls the API at `http://localhost:8080/api`.

### 5. Playwright e2e (all screens & hybrid components)

With the API (and optionally the SPA) already running:

```powershell
cd src\Web
npm run test:e2e:install
npm run test:e2e
```

If Chromium download is blocked, use system Chrome: `$env:ACIP_E2E_CHANNEL="chrome"; npm run test:e2e`

Details: [src/Web/e2e/README.md](src/Web/e2e/README.md).

---

## Demo login

| Field | Value |
|-------|--------|
| **Password** (all seed users) | `$2a$10$PLACEHOLDER_HASH_REPLACE_IN_PRODUCTION` |
| **MFA** | Any **6-digit** code |

| Role | Example username / email |
|------|--------------------------|
| Admin | `mary.johnson1@apexinsurance.local` |
| Underwriter | `john.jones4@apexinsurance.local` |
| Claims adjuster | `michael.smith16@apexinsurance.local` |
| Billing | `mary.davis31@apexinsurance.local` |
| CSR | `mary.johnson41@apexinsurance.local` |
| Broker | `broker.portal@apexinsurance.local` |

Sign-in flow: credentials → MFA → role home dashboard.  
Unified Workbench: `/#!/workbench/:type/:id` or `/#!/workspace`.

---

## Configuration

### Connection string

- **Runtime (IIS Express):** `src/API/Web.config` → `Server=(localdb)\MSSQLLocalDB;Database=ApexInsurance;...`
- **Shared template:** copy if you maintain external config:

```powershell
Copy-Item config\connectionStrings.config.template config\connectionStrings.config
Copy-Item config\appSettings.config.template config\appSettings.config
```

Keep `config\connectionStrings.config` in sync with `Web.config` if you change the instance.

### Ports

| Service | URL |
|---------|-----|
| Web API | `http://localhost:8080/` |
| SPA (`grunt serve`) | `http://localhost:9000/` |
| Health | `http://localhost:8080/api/health` |

---

## Solution layout

```
ApexInsurance.sln
├── src/Common           — shared constants, results, helpers
├── src/Infrastructure   — JWT, logging, cache, Hangfire stubs
├── src/Repositories     — EF6 DbContext + entities
├── src/Business         — services, DTOs, AutoMapper
├── src/API              — Web API 2 + OWIN (startup project for API)
├── src/Web              — AngularJS SPA (Bower + Grunt)
├── database/            — schema + seed SQL
├── scripts/             — Apply-Database, Seed-Database, Start-Api, Run-UnitTests
└── tests/
    ├── Apex.Business.Tests
    └── Apex.Api.Tests
```

---

## Unit tests

```powershell
# .NET (Business + API MSTest) and full Karma suite
.\scripts\Run-UnitTests.ps1

# .NET only
.\scripts\Run-UnitTests.ps1 -SkipAngular

# Angular workbench specs only
.\scripts\Run-UnitTests.ps1 -WorkbenchOnly
```

From `src\Web`:

```powershell
npx karma start karma.conf.js --single-run
npx karma start karma.workbench.conf.js --single-run
```

---

## Alternate run options

### Visual Studio

1. Set **Apex.Api** as startup project → F5 (or use `Start-Api.ps1`).
2. Run SPA with `grunt serve` as above (or host `src\Web` in IIS after `npx grunt build`).

### Full CI-style build

```powershell
.\build\ci-build.ps1 -Configuration Release
```

### Inventory

```powershell
.\scripts\Get-Inventory.ps1
```

---

## Troubleshooting

| Issue | What to try |
|-------|-------------|
| IIS Express not found | Install VS workload *ASP.NET and web development*, or IIS Express standalone |
| LocalDB missing | Install SQL Server Express LocalDB; verify with `sqllocaldb info MSSQLLocalDB` |
| `sqlcmd` not found | Install SQL Server Command Line Utilities |
| SPA cannot reach API | Confirm API is on **56123** and CORS allows the SPA origin |
| Bower SSL errors | Corporate proxy: temporary `NODE_TLS_REJECT_UNAUTHORIZED=0` for local `bower install` only |
| Login fails | Re-run seed; password must match the seed hash string exactly (stub compares `PasswordHash`) |
| NuGet restore fails | Run `nuget restore ApexInsurance.sln` from repo root before build |

---

## Documentation

- [Application usage guide](docs/application-usage-guide.md) — plain-language walkthrough and real use cases
- [Enterprise functional review (ARB)](docs/enterprise-functional-review.md) — production-readiness findings
- [Architecture overview](docs/architecture-overview.md)
- [API catalog](docs/api-catalog.md)
- [Functional features by role](docs/functional-features-by-role.md)
- [Unified Workbench plan](docs/unified-workbench-experience-plan.md)
- [Module map](docs/module-map.md)
- [RabbitMQ use cases](docs/rabbitmq-use-cases.md)
- [Reporting Platform (native RabbitMQ)](docs/reporting-platform.md)

---

## Known limitations (dev)

- Auth password check is a **demo stub** (plaintext compare against seed `PasswordHash`) — not production-ready.
- Hangfire / Redis / report file shares are optional stubs in local setup.
- Generated and hand-crafted API controllers coexist; prefer browse / workbench routes used by the SPA.

**Classification:** Internal Use Only
