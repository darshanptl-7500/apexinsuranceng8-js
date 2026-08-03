---
plan: 04
phase: 01
title: Key Vault + Managed Identity, Serilog config, IOptions ValidateOnStart fail-fast
wave: 2
depends_on: [01]
files_modified:
  - src/ApexNew/Apex.Api/Program.cs
  - src/ApexNew/Apex.Api/appsettings.json
  - src/ApexNew/Apex.Api/appsettings.Development.template.json
  - src/ApexNew/Apex.Api/Configuration/**
  - src/ApexNew/Apex.Infrastructure/DependencyInjection/**
autonomous: true
requirements: [FND-04, FND-05]
must_haves:
  - "Apex.Api pulls configuration secrets from kv-apex-{env} via DefaultAzureCredential (Managed Identity in Azure, az login locally)"
  - "IOptions<T> for every settings record with DataAnnotations + .ValidateOnStart() so misconfigured host fails at boot"
  - "Serilog is the only logging stack; self-log to stderr during startup (D-13)"
  - "Explicit startup probe confirms required Key Vault secret names exist and fails fast if any are missing"
---

<objective>
Wire the Azure Key Vault + Managed Identity path for the new stack (D-12) and encode the D-13 fail-fast configuration contract: `IOptions<T>` binding with DataAnnotations validation and `.ValidateOnStart()` on every settings record; Serilog self-log to `stderr` during startup so config-binding errors surface before the main sinks are wired; and an explicit startup probe that pulls the expected Key Vault secret names once. This plan touches `Apex.Api` and `Apex.Infrastructure` only — YARP has its own KV wiring in plan 01-03.
</objective>

<tasks>

### Task 1 — Add Key Vault + config packages to `Apex.Api` and `Apex.Infrastructure`

<action>
Add `Azure.Identity`, `Azure.Extensions.AspNetCore.Configuration.Secrets`, `Azure.Security.KeyVault.Secrets`, `Microsoft.Extensions.Options`, `Microsoft.Extensions.Options.DataAnnotations`, `Microsoft.Extensions.Options.ConfigurationExtensions` as PackageReferences (no Version=) to `Apex.Api.csproj` and `Apex.Infrastructure.csproj` (whichever project owns each concern).
</action>
<read_first>
- src/ApexNew/Directory.Packages.props (confirm versions present)
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-12)
</read_first>
<acceptance_criteria>
- `grep -q 'Azure.Extensions.AspNetCore.Configuration.Secrets' src/ApexNew/Apex.Api/Apex.Api.csproj`
- `grep -q 'Azure.Security.KeyVault.Secrets' src/ApexNew/Apex.Infrastructure/Apex.Infrastructure.csproj`
- `grep -q 'Microsoft.Extensions.Options.DataAnnotations' src/ApexNew/Apex.Api/Apex.Api.csproj`
</acceptance_criteria>

### Task 2 — Author settings records with DataAnnotations validation

<action>
Create `src/ApexNew/Apex.Api/Configuration/KeyVaultOptions.cs`:
```csharp
using System.ComponentModel.DataAnnotations;

namespace Apex.Api.Configuration;

public sealed class KeyVaultOptions
{
    public const string SectionName = "KeyVault";

    /// <summary>
    /// Key Vault URI. Nullable/empty in dev + test (no Key Vault backing);
    /// required in staging/prod but enforced at the config-source add step
    /// (see Program.cs `if (!string.IsNullOrWhiteSpace(kvUri))`), NOT via
    /// DataAnnotations — an empty value must not fail `.ValidateOnStart()`
    /// because appsettings.json ships `"Uri": ""` and integration tests
    /// (plan 01-05) inject `["KeyVault:Uri"] = ""` to keep the host bootable
    /// without a real Key Vault.
    /// </summary>
    // NOTE: no [Url] attribute — UrlAttribute rejects empty strings, and
    // appsettings.json ships `"Uri": ""`. URL well-formedness is validated
    // at the point of use in Program.cs via `new Uri(kvUri)` inside the
    // `!string.IsNullOrWhiteSpace` guard.
    public string? Uri { get; init; }

    /// <summary>Secret names the host expects to exist. Empty in dev; populated per env.</summary>
    public IReadOnlyList<string> RequiredSecrets { get; init; } = Array.Empty<string>();
}
```

Create `src/ApexNew/Apex.Api/Configuration/DatabaseOptions.cs`:
```csharp
using System.ComponentModel.DataAnnotations;

namespace Apex.Api.Configuration;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    [Required, MinLength(20)]
    public string ConnectionString { get; init; } = string.Empty;

    [Range(1, 600)]
    public int CommandTimeoutSeconds { get; init; } = 30;
}
```
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-13, SEC-15 mapping)
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/Apex.Api/Configuration/KeyVaultOptions.cs`
- `test -f src/ApexNew/Apex.Api/Configuration/DatabaseOptions.cs`
- `grep -q 'public string? Uri' src/ApexNew/Apex.Api/Configuration/KeyVaultOptions.cs`
- `! grep -q '\[Required' src/ApexNew/Apex.Api/Configuration/KeyVaultOptions.cs` (empty-URI dev/test boot must not throw)
- `grep -q '\[Required, MinLength' src/ApexNew/Apex.Api/Configuration/DatabaseOptions.cs`
</acceptance_criteria>

### Task 3 — Extend `Apex.Api/Program.cs` with KV wiring + ValidateOnStart

<action>
Extend `Apex.Api/Program.cs` (built in plan 01-01) BEFORE `builder.Build()` to:
1. Read `KeyVault:Uri` from configuration; when non-empty, add Key Vault as a config source via `DefaultAzureCredential`.
2. Bind `KeyVaultOptions` and `DatabaseOptions` with DataAnnotations + `.ValidateOnStart()`.
3. Register a hosted `IHostedService` (`KeyVaultSecretProbe`) that on startup fetches each `KeyVault:RequiredSecrets` name via `SecretClient` and throws if any is missing. Registered BEFORE `builder.Build()`.

```csharp
// Add before builder.Build():
var kvUri = builder.Configuration["KeyVault:Uri"];
if (!string.IsNullOrWhiteSpace(kvUri))
{
    builder.Configuration.AddAzureKeyVault(new Uri(kvUri), new DefaultAzureCredential());
}

builder.Services
    .AddOptions<Apex.Api.Configuration.KeyVaultOptions>()
    .Bind(builder.Configuration.GetSection(Apex.Api.Configuration.KeyVaultOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services
    .AddOptions<Apex.Api.Configuration.DatabaseOptions>()
    .Bind(builder.Configuration.GetSection(Apex.Api.Configuration.DatabaseOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddHostedService<Apex.Api.Configuration.KeyVaultSecretProbe>();
```

Create `src/ApexNew/Apex.Api/Configuration/KeyVaultSecretProbe.cs`:
```csharp
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Apex.Api.Configuration;

public sealed class KeyVaultSecretProbe(
    IOptions<KeyVaultOptions> options,
    ILogger<KeyVaultSecretProbe> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var opts = options.Value;
        if (string.IsNullOrWhiteSpace(opts.Uri) || opts.RequiredSecrets.Count == 0)
        {
            logger.LogInformation("Key Vault probe skipped: no URI or no required secrets configured.");
            return;
        }

        var client = new SecretClient(new Uri(opts.Uri), new DefaultAzureCredential());
        var missing = new List<string>();
        foreach (var name in opts.RequiredSecrets)
        {
            try
            {
                _ = await client.GetSecretAsync(name, cancellationToken: cancellationToken);
            }
            catch (Azure.RequestFailedException ex) when (ex.Status == 404)
            {
                missing.Add(name);
            }
        }

        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                $"Missing required Key Vault secrets in {opts.Uri}: {string.Join(", ", missing)}");
        }
        logger.LogInformation("Key Vault probe OK ({Count} secrets present)", opts.RequiredSecrets.Count);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
```
</action>
<read_first>
- src/ApexNew/Apex.Api/Program.cs (built in plan 01-01)
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-12, D-13)
- .planning/research/PITFALLS.md
</read_first>
<acceptance_criteria>
- `grep -q 'AddAzureKeyVault' src/ApexNew/Apex.Api/Program.cs`
- `grep -q 'DefaultAzureCredential' src/ApexNew/Apex.Api/Program.cs`
- `grep -q '\.ValidateDataAnnotations()' src/ApexNew/Apex.Api/Program.cs`
- `grep -q '\.ValidateOnStart()' src/ApexNew/Apex.Api/Program.cs`
- `test -f src/ApexNew/Apex.Api/Configuration/KeyVaultSecretProbe.cs`
- `grep -q 'AddHostedService<Apex.Api.Configuration.KeyVaultSecretProbe>' src/ApexNew/Apex.Api/Program.cs`
- `dotnet build src/ApexNew/Apex.Api/Apex.Api.csproj -c Release` exits 0
</acceptance_criteria>

### Task 4 — Author `Apex.Api/appsettings.json` and `.Development.template.json`

<action>
Create `src/ApexNew/Apex.Api/appsettings.json`:
```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": { "Microsoft": "Warning", "System": "Warning" }
    },
    "Enrich": [ "FromLogContext" ],
    "WriteTo": [ { "Name": "Console" } ]
  },
  "KeyVault": {
    "Uri": "",
    "RequiredSecrets": []
  },
  "Database": {
    "ConnectionString": "",
    "CommandTimeoutSeconds": 30
  },
  "AllowedHosts": "*"
}
```
Create `src/ApexNew/Apex.Api/appsettings.Development.template.json` (committed, template only):
```json
{
  "KeyVault": {
    "Uri": "https://kv-apex-dev.vault.azure.net/",
    "RequiredSecrets": []
  },
  "Database": {
    "ConnectionString": "REPLACE_WITH_LOCAL_DEV_CONNECTION_STRING",
    "CommandTimeoutSeconds": 30
  }
}
```
Do NOT create `appsettings.Development.json` (gitignored per plan 01-03 Task 4).

Per-env production values live in Key Vault under names such as `Database--ConnectionString` (double-hyphen becomes colon on binding). Publish those in Phase 2 provisioning — Phase 1 leaves `RequiredSecrets` empty so dev boot succeeds without KV.
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-10, D-12)
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/Apex.Api/appsettings.json`
- `test -f src/ApexNew/Apex.Api/appsettings.Development.template.json`
- `! test -f src/ApexNew/Apex.Api/appsettings.Development.json`
- `jq -e '.KeyVault.Uri != null' src/ApexNew/Apex.Api/appsettings.json` exits 0
- `jq -e '.Serilog.WriteTo | length >= 1' src/ApexNew/Apex.Api/appsettings.json` exits 0
</acceptance_criteria>

### Task 5 — Assert Serilog is the only logging stack referenced (repo grep)

<action>
No new files — this task is a repo-wide guardrail assertion executed by the existing `Apex.Architecture.Tests` (plan 01-02, `BannedPackageRules`). Since `NLog` is on the banned list already, no additional test is required. Add a comment at the top of `Apex.Api/Program.cs` referencing FND-04 and D-13.
</action>
<read_first>
- src/ApexNew/tests/Apex.Architecture.Tests/BannedPackageRules.cs
</read_first>
<acceptance_criteria>
- `! grep -rn 'using NLog' src/ApexNew/`
- `! grep -rn 'NLog' src/ApexNew/**/*.csproj 2>/dev/null | grep -v Directory.Packages.props`
- `grep -q 'FND-04' src/ApexNew/Apex.Api/Program.cs || grep -q 'D-13' src/ApexNew/Apex.Api/Program.cs`
</acceptance_criteria>

</tasks>

<verification>
```
dotnet build src/ApexNew/Apex.Api/Apex.Api.csproj -c Release --no-restore /warnaserror
# Boot smoke: with KeyVault:Uri="" (default), host should start and /healthz respond 200.
# Covered by integration test in plan 01-05.
```
</verification>

<must_haves>
- Key Vault URI + Managed Identity path wired in `Apex.Api` via `DefaultAzureCredential`.
- Every settings record uses `IOptions<T>` + DataAnnotations + `.ValidateOnStart()` (D-13 / SEC-15).
- Explicit `KeyVaultSecretProbe` hosted service fails the boot if a required secret is missing.
- Serilog is the only logging stack; NLog absence enforced by architecture tests.
- Local dev secrets file (`appsettings.Development.json`) is gitignored; template committed.
</must_haves>
