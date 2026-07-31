namespace Apex.Common.Constants
{
    /// <summary>
    /// Central constants - please don't add more magic strings here (nobody listens).
    /// </summary>
    public static class AppConstants
    {
        public const string ApplicationName = "Apex Commercial Insurance Platform";
        public const string DefaultCulture = "en-US";
        public const string DefaultCurrency = "USD";

        // TODO(2018): move to config - hardcoded for "stability"
        public const string JwtIssuer = "ApexInsurance";
        public const string JwtAudience = "ApexCommercialClients";
        public const int JwtExpiryMinutes = 60;

        public const string CacheKeyPrefix = "APEX_";
        public const int DefaultPageSize = 25;
        public const int MaxPageSize = 200;

        public const string PolicyNumberPrefix = "POL-";
        public const string ClaimNumberPrefix = "CLM-";

        // Legacy integration endpoints - FIXME: still pointing at old datacenter
        public const string LegacyPolicyFeedUrl = "http://legacy-apex.internal/api/policyfeed";
        public const string LegacyClaimsBridge = "APEX_CLAIMS_BRIDGE_V2";

        public const string AuditSource = "Apex.Api";
        public const string SystemUserId = "00000000-0000-0000-0000-000000000099";

        // Used by generated controllers - inconsistent with resource messages elsewhere
        public const string InvalidIdMessage = "Invalid id";
        public const string NotAuthorizedMessage = "Not authorized";
    }
}
