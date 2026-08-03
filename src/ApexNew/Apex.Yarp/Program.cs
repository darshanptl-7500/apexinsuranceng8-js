using System.Diagnostics;
using Azure.Identity;
using Serilog;
using Serilog.Debugging;
using Yarp.ReverseProxy.Transforms;
using Yarp.ReverseProxy.Transforms.Builder;

// FND-04 / D-13: Serilog is the only logging stack. SelfLog to stderr surfaces bootstrap
// config-binding errors before the main sinks are wired.
SelfLog.Enable(Console.Error);
Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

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
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Service", "Apex.Yarp")
        .WriteTo.Console());

    builder.Services.AddReverseProxy()
        .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
        .AddTransforms(context =>
        {
            // D-09: forward or inject X-Correlation-Id so Serilog can correlate across stacks.
            context.AddRequestTransform(transform =>
            {
                const string header = "X-Correlation-Id";
                if (transform.HttpContext.Request.Headers.TryGetValue(header, out var existing))
                {
                    transform.ProxyRequest.Headers.TryAddWithoutValidation(header, existing.ToString());
                }
                else
                {
                    var id = Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
                    transform.ProxyRequest.Headers.TryAddWithoutValidation(header, id);
                    transform.HttpContext.Response.Headers[header] = id;
                }
                return ValueTask.CompletedTask;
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
