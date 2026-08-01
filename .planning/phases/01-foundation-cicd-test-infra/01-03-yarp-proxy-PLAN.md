---
plan: 03
phase: 01
title: Apex.Yarp reverse proxy — per-domain route table, all clusters → legacy
wave: 2
depends_on: [01]
files_modified:
  - src/ApexNew/Apex.Yarp/**
  - src/ApexNew/Apex.sln
autonomous: true
requirements: [FND-09]
must_haves:
  - "Apex.Yarp is an ASP.NET Core host on net10.0 running Yarp.ReverseProxy"
  - "D-08 per-domain route table exists with 14 domain routes + /* catch-all, all clusters pointing at legacy"
  - "D-09 pass-through behavior: Authorization, X-Forwarded-*, cookies, original Host header, X-Correlation-Id injection"
  - "Active /healthz probe + passive failure detection configured per cluster"
  - "Cluster addresses come from configuration; day-one value points at the legacy Windows App Service"
---

<objective>
Stand up `Apex.Yarp` as a dedicated ASP.NET Core Linux App Service host (D-06). The route table encodes every domain slice from D-08 with all clusters pointed at the single `legacy` cluster on day one; each future phase changes only a cluster address (never a route shape). Pass-through headers, health probes, and the X-Correlation-Id injection required for Serilog correlation on both stacks (D-09) are wired in code + configuration. No user-visible change vs today.
</objective>

<tasks>

### Task 1 — Create `Apex.Yarp` ASP.NET Core project

<action>
From `src/ApexNew/`:
```
dotnet new web -n Apex.Yarp -o Apex.Yarp -f net10.0
dotnet sln Apex.sln add Apex.Yarp/Apex.Yarp.csproj
```
Remove `<TargetFramework>`, `<Nullable>`, `<ImplicitUsings>` from csproj (inherited via Directory.Build.props).
Add PackageReferences (no Version=): `Yarp.ReverseProxy`, `Serilog.AspNetCore`, `Serilog.Sinks.Console`, `Serilog.Settings.Configuration`, `Azure.Identity`, `Azure.Extensions.AspNetCore.Configuration.Secrets`, `Microsoft.Extensions.Options.DataAnnotations`.
Delete default template files (`WeatherForecast*`).
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-06)
- src/ApexNew/Directory.Packages.props
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/Apex.Yarp/Apex.Yarp.csproj`
- `grep -q 'Yarp.ReverseProxy' src/ApexNew/Apex.Yarp/Apex.Yarp.csproj`
- `dotnet sln src/ApexNew/Apex.sln list | grep -q 'Apex.Yarp'`
- No `Version=` attribute in Apex.Yarp.csproj
</acceptance_criteria>

### Task 2 — Author `Apex.Yarp/Program.cs`

<action>
Replace `Apex.Yarp/Program.cs` with:
```csharp
using System.Diagnostics;
using Azure.Identity;
using Serilog;
using Serilog.Debugging;
using Yarp.ReverseProxy.Transforms;

SelfLog.Enable(Console.Error);
Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Key Vault (only when configured — dev may run without it)
    var kvUri = builder.Configuration["KeyVault:Uri"];
    if (!string.IsNullOrWhiteSpace(kvUri))
    {
        builder.Configuration.AddAzureKeyVault(new Uri(kvUri), new DefaultAzureCredential());
    }

    builder.Host.UseSerilog((ctx, sp, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Service", "Apex.Yarp")
        .WriteTo.Console());

    builder.Services.AddReverseProxy()
        .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
        .AddTransforms(context =>
        {
            // D-09: inject X-Correlation-Id if missing
            context.AddRequestTransform(async transform =>
            {
                const string header = "X-Correlation-Id";
                if (!transform.HttpContext.Request.Headers.ContainsKey(header))
                {
                    var id = Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
                    transform.ProxyRequest.Headers.TryAddWithoutValidation(header, id);
                    transform.HttpContext.Response.Headers[header] = id;
                }
                else
                {
                    transform.ProxyRequest.Headers.TryAddWithoutValidation(
                        header, transform.HttpContext.Request.Headers[header].ToString());
                }
                await Task.CompletedTask;
            });
        });

    var app = builder.Build();

    app.MapGet("/healthz", () => Results.Ok(new { status = "ok", service = "apex-yarp" }));
    app.MapReverseProxy();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Apex.Yarp terminated unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}

public partial class Program { }
```
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-06, D-07, D-09, D-13)
- .planning/research/STACK.md (YARP)
</read_first>
<acceptance_criteria>
- `grep -q 'AddReverseProxy' src/ApexNew/Apex.Yarp/Program.cs`
- `grep -q 'MapReverseProxy' src/ApexNew/Apex.Yarp/Program.cs`
- `grep -q 'X-Correlation-Id' src/ApexNew/Apex.Yarp/Program.cs`
- `grep -q 'DefaultAzureCredential' src/ApexNew/Apex.Yarp/Program.cs`
- `grep -q 'AddAzureKeyVault' src/ApexNew/Apex.Yarp/Program.cs`
- `grep -q 'public partial class Program' src/ApexNew/Apex.Yarp/Program.cs`
</acceptance_criteria>

### Task 3 — Author `Apex.Yarp/appsettings.json` route table (D-08)

<action>
Create `src/ApexNew/Apex.Yarp/appsettings.json` with 14 domain routes + `/*` catch-all, ALL routing to a single `legacy` cluster. `RequestHeaderOriginalHost = true` at the transform level per D-09. Active `/healthz` probe + passive failure detection on the cluster.
```json
{
  "Serilog": {
    "MinimumLevel": { "Default": "Information", "Override": { "Microsoft": "Warning", "System": "Warning" } }
  },
  "KeyVault": { "Uri": "" },
  "ReverseProxy": {
    "Routes": {
      "auth":          { "ClusterId": "legacy", "Match": { "Path": "/api/auth/{**catch-all}" },          "Transforms": [ { "RequestHeaderOriginalHost": "true" } ] },
      "policies":      { "ClusterId": "legacy", "Match": { "Path": "/api/policies/{**catch-all}" },      "Transforms": [ { "RequestHeaderOriginalHost": "true" } ] },
      "customers":     { "ClusterId": "legacy", "Match": { "Path": "/api/customers/{**catch-all}" },     "Transforms": [ { "RequestHeaderOriginalHost": "true" } ] },
      "brokers":       { "ClusterId": "legacy", "Match": { "Path": "/api/brokers/{**catch-all}" },       "Transforms": [ { "RequestHeaderOriginalHost": "true" } ] },
      "quotes":        { "ClusterId": "legacy", "Match": { "Path": "/api/quotes/{**catch-all}" },        "Transforms": [ { "RequestHeaderOriginalHost": "true" } ] },
      "submissions":   { "ClusterId": "legacy", "Match": { "Path": "/api/submissions/{**catch-all}" },   "Transforms": [ { "RequestHeaderOriginalHost": "true" } ] },
      "documents":     { "ClusterId": "legacy", "Match": { "Path": "/api/documents/{**catch-all}" },     "Transforms": [ { "RequestHeaderOriginalHost": "true" } ] },
      "notifications": { "ClusterId": "legacy", "Match": { "Path": "/api/notifications/{**catch-all}" }, "Transforms": [ { "RequestHeaderOriginalHost": "true" } ] },
      "users":         { "ClusterId": "legacy", "Match": { "Path": "/api/users/{**catch-all}" },         "Transforms": [ { "RequestHeaderOriginalHost": "true" } ] },
      "reports":       { "ClusterId": "legacy", "Match": { "Path": "/api/reports/{**catch-all}" },       "Transforms": [ { "RequestHeaderOriginalHost": "true" } ] },
      "billing":       { "ClusterId": "legacy", "Match": { "Path": "/api/billing/{**catch-all}" },       "Transforms": [ { "RequestHeaderOriginalHost": "true" } ] },
      "claims":        { "ClusterId": "legacy", "Match": { "Path": "/api/claims/{**catch-all}" },        "Transforms": [ { "RequestHeaderOriginalHost": "true" } ] },
      "workflow":      { "ClusterId": "legacy", "Match": { "Path": "/api/workflow/{**catch-all}" },      "Transforms": [ { "RequestHeaderOriginalHost": "true" } ] },
      "underwriting":  { "ClusterId": "legacy", "Match": { "Path": "/api/underwriting/{**catch-all}" },  "Transforms": [ { "RequestHeaderOriginalHost": "true" } ] },
      "catchall":      { "ClusterId": "legacy", "Match": { "Path": "/{**catch-all}" },                   "Order": 100, "Transforms": [ { "RequestHeaderOriginalHost": "true" } ] }
    },
    "Clusters": {
      "legacy": {
        "LoadBalancingPolicy": "PowerOfTwoChoices",
        "HttpRequest": { "ActivityTimeout": "00:00:60" },
        "HealthCheck": {
          "Active":  { "Enabled": true,  "Interval": "00:00:15", "Timeout": "00:00:05", "Policy": "ConsecutiveFailures", "Path": "/healthz" },
          "Passive": { "Enabled": true,  "Policy": "TransportFailureRate", "ReactivationPeriod": "00:01:00" }
        },
        "Destinations": {
          "legacy-primary": { "Address": "https://legacy.apex.internal/" }
        }
      }
    }
  }
}
```
Also create `Apex.Yarp/appsettings.Development.template.json` mirroring this file with `"Address": "http://localhost:5000/"` as the destination and `KeyVault.Uri` empty; commit this template file. Do NOT create `appsettings.Development.json` — that is gitignored (D-10).
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-07, D-08, D-09, D-10)
- .planning/research/FEATURES.md (endpoint inventory driving the domain list)
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/Apex.Yarp/appsettings.json`
- `test -f src/ApexNew/Apex.Yarp/appsettings.Development.template.json`
- `! test -f src/ApexNew/Apex.Yarp/appsettings.Development.json` (must be gitignored, not present)
- All 14 domain route keys present: for each of `auth policies customers brokers quotes submissions documents notifications users reports billing claims workflow underwriting`: `jq -e ".ReverseProxy.Routes.$k" src/ApexNew/Apex.Yarp/appsettings.json` exits 0
- Catch-all exists: `jq -e '.ReverseProxy.Routes.catchall' src/ApexNew/Apex.Yarp/appsettings.json` exits 0 AND `jq -e '.ReverseProxy.Routes.catchall.Match.Path == "/{**catch-all}"' ...` exits 0
- Every route points at the `legacy` cluster: `jq -e '[.ReverseProxy.Routes | to_entries[].value.ClusterId] | unique == ["legacy"]' src/ApexNew/Apex.Yarp/appsettings.json` exits 0
- Active health check path is /healthz: `jq -e '.ReverseProxy.Clusters.legacy.HealthCheck.Active.Path == "/healthz"' ...` exits 0
- Every route has `RequestHeaderOriginalHost: "true"` transform: `jq -e '[.ReverseProxy.Routes | to_entries[].value.Transforms[0].RequestHeaderOriginalHost] | unique == ["true"]' ...` exits 0
</acceptance_criteria>

### Task 4 — Ensure gitignore blocks `appsettings.Development.json` in `Apex.Yarp` and `Apex.Api`

<action>
Append (idempotently) to `src/ApexNew/.gitignore` (create if missing):
```
# D-10: local dev secrets never committed. Enforced by pre-commit + CI in plan 01-06.
**/appsettings.Development.json
!**/appsettings.Development.template.json
```
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-10)
</read_first>
<acceptance_criteria>
- `grep -q 'appsettings.Development.json' src/ApexNew/.gitignore`
- `grep -q 'appsettings.Development.template.json' src/ApexNew/.gitignore`
</acceptance_criteria>

### Task 5 — Add YARP smoke test in `Apex.Api.IntegrationTests` (deferred to plan 01-05)

<action>
No-op here — plan 01-05 owns integration tests, and it MUST include a YARP smoke test that boots `Apex.Yarp` via `WebApplicationFactory<Apex.Yarp.Program>` and asserts `/healthz` returns 200. This task exists only as a cross-reference; verification below covers YARP-standalone build.
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-05-test-infrastructure-PLAN.md (once written)
</read_first>
<acceptance_criteria>
- N/A (cross-reference)
</acceptance_criteria>

</tasks>

<verification>
```
dotnet build src/ApexNew/Apex.Yarp/Apex.Yarp.csproj -c Release --no-restore /warnaserror
# Sanity check the JSON parses and the route count is exactly 15 (14 domains + catchall):
jq -e '.ReverseProxy.Routes | keys | length == 15' src/ApexNew/Apex.Yarp/appsettings.json
# Confirm cluster address is a placeholder to the legacy host:
jq -e '.ReverseProxy.Clusters.legacy.Destinations["legacy-primary"].Address | test("^https?://")' src/ApexNew/Apex.Yarp/appsettings.json
```
</verification>

<must_haves>
- 14 domain routes + 1 catchall in `Apex.Yarp/appsettings.json`, every ClusterId = "legacy" (one-line swap per future phase).
- D-09 header forwarding: `RequestHeaderOriginalHost=true` transform + `X-Correlation-Id` injection in code.
- Active `/healthz` probe + passive failure detection configured.
- Local dev secrets file gitignored; template file committed.
</must_haves>
