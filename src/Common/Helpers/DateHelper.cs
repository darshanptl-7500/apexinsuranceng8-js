using System;
using System.Globalization;

namespace Apex.Common.Helpers
{
    public static class DateHelper
    {
        private static readonly CultureInfo UsCulture = CultureInfo.GetCultureInfo("en-US");

        public static DateTime UtcNow()
        {
            return DateTime.UtcNow;
        }

        public static string ToLegacyDateString(DateTime date)
        {
            // MM/dd/yyyy - required by legacy reports
            return date.ToString("MM/dd/yyyy", UsCulture);
        }

        public static DateTime? ParseLegacyDate(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            DateTime parsed;
            if (DateTime.TryParse(value, UsCulture, DateTimeStyles.None, out parsed))
            {
                return parsed;
            }

            // Try yyyyMMdd format from flat files
            if (value.Length == 8 && DateTime.TryParseExact(value, "yyyyMMdd", UsCulture, DateTimeStyles.None, out parsed))
            {
                return parsed;
            }

            return null;
        }

        public static int CalculatePolicyTermDays(DateTime effectiveDate, DateTime expirationDate)
        {
            // Inclusive term calculation - matches actuarial spreadsheet (2016)
            return (expirationDate.Date - effectiveDate.Date).Days + 1;
        }
    }
}
