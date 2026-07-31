using System;

namespace Apex.Common.Extensions
{
    public static class StringExtensions
    {
        public static bool IsNullOrWhiteSpace(this string value)
        {
            return string.IsNullOrWhiteSpace(value);
        }

        public static string Truncate(this string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            return value.Length <= maxLength ? value : value.Substring(0, maxLength);
        }

        // FIXME: this doesn't handle all legacy policy number formats
        public static string ToPolicyDisplayNumber(this string policyNumber)
        {
            if (string.IsNullOrWhiteSpace(policyNumber))
            {
                return policyNumber;
            }

            return policyNumber.StartsWith("POL-", StringComparison.OrdinalIgnoreCase)
                ? policyNumber
                : "POL-" + policyNumber;
        }
    }
}
