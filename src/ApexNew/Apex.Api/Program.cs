// FND-04 / D-13: Serilog is the single logging stack; SelfLog to stderr surfaces
// bootstrap-time config binding errors before the main sinks are wired.
using Apex.Api.Configuration;
using Apex.Infrastructure.DependencyInjection;
using Azure.Identity;
using Serilog;
using Serilog.Debugging;

SelfLog.Enable(Console.Error);

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // D-12: Key Vault via Managed Identity. Empty URI in dev/test keeps host bootable.
    var kvUri = builder.Configuration["KeyVault:Uri"];
    if (!string.IsNullOrWhiteSpace(kvUri))
    {
        builder.Configuration.AddAzureKeyVault(new Uri(kvUri), new DefaultAzureCredential());
    }

    builder.Host.UseSerilog((ctx, sp, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(sp)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Service", "Apex.Api")
        .WriteTo.Console());

    // D-13: IOptions + DataAnnotations + ValidateOnStart. Misconfigured host fails at boot.
    builder.Services
        .AddOptions<KeyVaultOptions>()
        .Bind(builder.Configuration.GetSection(KeyVaultOptions.SectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();

    builder.Services
        .AddOptions<DatabaseOptions>()
        .Bind(builder.Configuration.GetSection(DatabaseOptions.SectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();

    // D-12: probe fails boot if any RequiredSecrets are missing from Key Vault.
    builder.Services.AddHostedService<KeyVaultSecretProbe>();

    // FND-03: skeleton EF Core wiring. UseSqlServer only when a connection string is configured
    // so dev/test hosts still boot without a database (empty Database:ConnectionString).
    builder.Services.AddApexInfrastructure(builder.Configuration);

    var app = builder.Build();
    app.MapGet("/healthz", () => Results.Ok(new { status = "ok" }));
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Host terminated unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}

public partial class Program { }
