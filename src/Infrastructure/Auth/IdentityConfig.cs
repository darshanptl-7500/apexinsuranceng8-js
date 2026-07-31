using System;

namespace Apex.Infrastructure.Auth
{
    /// <summary>
    /// Stub for ASP.NET Identity wiring. Full implementation deferred - see ADR-007 (2020).
    /// </summary>
    public static class IdentityConfig
    {
        public static bool UseLegacyPasswordHasher { get; set; } = true;

        // TODO(2018): wire up UserManager from Repositories layer
        public static void Configure()
        {
            // Intentionally empty - Unity/bootstrap will call this
            throw new NotImplementedException("IdentityConfig.Configure() not wired yet - use JwtTokenService directly.");
        }

        public static string NormalizeUserName(string userName)
        {
            return (userName ?? string.Empty).Trim().ToLowerInvariant();
        }
    }
}
