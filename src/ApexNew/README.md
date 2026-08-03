# Apex Insurance — new stack (`src/ApexNew/`)

The .NET 10 Clean Architecture rebuild that will strangle the legacy `src/` tree over the
course of the modernization milestone. See `.planning/PROJECT.md` and `.planning/ROADMAP.md`
for the multi-phase plan; see `CLAUDE.md` in the repo root for coding standards, banned
packages, and guardrails.

## First-time setup

**Step 1 — enable the repo's git hooks (mandatory):**

```bash
git config core.hooksPath .githooks
```

This is the D-10 non-negotiable compensating control: it prevents any local commit that
adds `appsettings.Development.json`. CI has a matching backstop, but the local hook makes
the block immediate. See [`.githooks/README.md`](../../.githooks/README.md).

**Step 2 — .NET 10 SDK:**

`global.json` pins `10.0.100`. Install from https://dot.net or `winget/brew install
dotnet-sdk`.

**Step 3 — restore + build:**

```bash
dotnet restore src/ApexNew/Apex.sln
dotnet build   src/ApexNew/Apex.sln -c Release
```

## Layout

```
src/ApexNew/
├── Apex.Domain/           # POCOs, domain services, no ProjectReference
├── Apex.Application/      # Use cases, ports; references Domain only
├── Apex.Infrastructure/   # EF Core, Azure Identity, Key Vault, external services
├── Apex.Api/              # ASP.NET Core host — controllers land here from Phase 3+
├── Apex.Yarp/             # Reverse proxy in front of the legacy stack (14 domain routes)
├── Directory.Build.props  # net10.0 + Nullable + TreatWarningsAsErrors globally
├── Directory.Packages.props # Central Package Management (no Version= in csproj)
├── .editorconfig          # .NET defaults + targeted analyzer softening
└── tests/
    ├── Apex.{Layer}.Tests/         # Unit tests, xUnit + Moq + FluentAssertions 7
    ├── Apex.Architecture.Tests/    # NetArchTest rules — layer direction + banned packages + no placeholder asserts
    ├── Apex.Api.IntegrationTests/  # WebApplicationFactory + Testcontainers MSSQL + Respawn
    ├── Apex.E2E/                   # Playwright against deployed staging slot
    ├── seed/                       # Versioned reference-data SQL for Testcontainers + staging DB
    └── coverlet.runsettings        # Cobertura, excludes test projects
```

## Testing

```bash
dotnet test src/ApexNew/Apex.sln -c Release
```

Runs unit + architecture tests without Docker. Integration tests
(`Apex.Api.IntegrationTests`) require Docker (Testcontainers pulls
`mcr.microsoft.com/mssql/server:2022-latest`). Playwright tests
(`Apex.E2E`) require the browsers to be installed:

```bash
pwsh src/ApexNew/tests/Apex.E2E/bin/Release/net10.0/playwright.ps1 install
```

Coverage floor + regression cap (70% line coverage, 2pp regression) is enforced by the CI
workflow (`.github/workflows/ci.yml`, D-16).

## Guardrails (do not violate)

See [`CLAUDE.md`](../../CLAUDE.md) — a short list, but non-negotiable:

- Central Package Management: no `Version=` on `<PackageReference>` anywhere.
- FluentAssertions pinned at 7.x (v8 is commercial-license).
- No `EnsureCreated`, no `Database.Migrate` — schema is authoritative in `/database/`.
- No banned packages (NLog, Unity, Newtonsoft.Json, RabbitMQ.Client, Microsoft.AspNet.\*,
  Microsoft.Owin, EF6). Architecture tests will fail the build if any sneak back in.
- Never commit `appsettings.Development.json` (D-10). Use
  `appsettings.Development.template.json`. The pre-commit hook and CI both block it.
