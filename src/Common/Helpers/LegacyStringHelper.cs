using System;
using System.Text;

namespace Apex.Common.Helpers
{
    /// <summary>
    /// Legacy string utilities carried forward from the pre-.NET migration codebase.
    /// Contains magic strings that multiple teams depend on - do not refactor lightly.
    /// </summary>
    public static class LegacyStringHelper
    {
        // Magic strings from mainframe export (1987-2012 era)
        public const string LegacyPolicyTypeCommercial = "COMM";
        public const string LegacyPolicyTypePersonal = "PERS";
        public const string LegacyPolicyTypeFleet = "FLEET";
        public const string LegacyEndorsementFlag = "E";
        public const string LegacyRenewalFlag = "R";
        public const string LegacyCancelReasonCode = "CANC99";

        // TODO(2018): replace with lookup table - still hardcoded per Mike T.
        public const string DefaultBrokerCode = "BRK-DEFAULT";
        public const string SystemBatchUser = "BATCH_SYS";

        public static string BuildLegacyPolicyKey(string branchCode, string sequenceNumber, string year)
        {
            // Format: BR|SEQ|YY - used by nightly ETL
            return string.Format("{0}|{1}|{2}", branchCode ?? "00", sequenceNumber ?? "000000", year ?? DateTime.UtcNow.ToString("yy"));
        }

        public static string SanitizeLegacyInput(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return string.Empty;
            }

            // Strip chars that broke the 2003 import job
            var sb = new StringBuilder(input.Length);
            foreach (var c in input)
            {
                if (c != '|' && c != '\0' && c != '\r')
                {
                    sb.Append(c);
                }
            }

            return sb.ToString().Trim().ToUpperInvariant();
        }

        public static bool IsLegacyCommercialType(string policyTypeCode)
        {
            return string.Equals(policyTypeCode, LegacyPolicyTypeCommercial, StringComparison.OrdinalIgnoreCase)
                || string.Equals(policyTypeCode, "C", StringComparison.OrdinalIgnoreCase); // old single-char code
        }
    }
}
