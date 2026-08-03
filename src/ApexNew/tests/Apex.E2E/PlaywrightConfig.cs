namespace Apex.E2E;

/// <summary>
/// D-20 runtime knobs for the Playwright suite.
///
/// - Workers  : CPU count in CI (full parallelism), half in dev to leave headroom for the IDE.
/// - Retries  : 2 on CI only, 0 locally so flakes surface loud.
/// - BaseUrl  : overridden per environment via APEX_E2E_BASE_URL (staging slot in CI).
/// </summary>
public static class PlaywrightConfig
{
    public static bool IsCi     => string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase);
    public static int  Retries  => IsCi ? 2 : 0;
    public static int  Workers  => IsCi ? Environment.ProcessorCount : Math.Max(1, Environment.ProcessorCount / 2);
    public static string BaseUrl => Environment.GetEnvironmentVariable("APEX_E2E_BASE_URL") ?? "http://localhost:5000";
}
