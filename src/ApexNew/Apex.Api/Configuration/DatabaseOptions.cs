using System.ComponentModel.DataAnnotations;

namespace Apex.Api.Configuration;

/// <summary>
/// Bound to the <c>Database</c> configuration section. Enforced by DataAnnotations at boot
/// via <c>.ValidateOnStart()</c> so a misconfigured host fails fast (D-13 / SEC-15).
/// </summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    [Required, MinLength(20)]
    public string ConnectionString { get; init; } = string.Empty;

    [Range(1, 600)]
    public int CommandTimeoutSeconds { get; init; } = 30;
}
