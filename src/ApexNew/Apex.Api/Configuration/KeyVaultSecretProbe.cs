using Azure;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Apex.Api.Configuration;

/// <summary>
/// Startup probe (D-12/D-13): pulls every name in <see cref="KeyVaultOptions.RequiredSecrets"/>
/// once against the configured Key Vault. A missing secret throws and fails the boot before
/// any request is served. Skipped silently when no Key Vault URI or no required secrets are
/// configured so dev/test still boots.
/// </summary>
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
                _ = await client.GetSecretAsync(name, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                missing.Add(name);
            }
        }

        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                $"Missing required Key Vault secrets in {opts.Uri}: {string.Join(", ", missing)}");
        }

        logger.LogInformation("Key Vault probe OK ({Count} secrets present).", opts.RequiredSecrets.Count);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
