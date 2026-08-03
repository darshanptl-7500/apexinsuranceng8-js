namespace Apex.Api.Configuration;

/// <summary>
/// Bound to the <c>KeyVault</c> configuration section (D-12).
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Uri"/> is intentionally nullable and NOT annotated with <c>[Required]</c> or
/// <c>[Url]</c>. Dev boots without a Key Vault (appsettings.json ships <c>"Uri": ""</c>) and
/// integration tests (plan 01-05) inject <c>["KeyVault:Uri"] = ""</c> so the host must remain
/// bootable when the value is empty. URL well-formedness is validated at the point of use in
/// Program.cs inside the <c>!string.IsNullOrWhiteSpace</c> guard via <c>new Uri(kvUri)</c>.
/// </para>
/// </remarks>
public sealed class KeyVaultOptions
{
    public const string SectionName = "KeyVault";

    public string? Uri { get; init; }

    /// <summary>
    /// Secret names the host expects to find in Key Vault at startup. Empty in dev; populated
    /// per environment. The <see cref="KeyVaultSecretProbe"/> hosted service pulls each name
    /// once and fails the boot if any is missing.
    /// </summary>
    public IReadOnlyList<string> RequiredSecrets { get; init; } = Array.Empty<string>();
}
