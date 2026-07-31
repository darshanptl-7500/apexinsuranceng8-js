using System;

namespace Apex.Common.Extensions
{
    public static class DateTimeExtensions
    {
        public static DateTime ToEndOfDay(this DateTime date)
        {
            return date.Date.AddDays(1).AddTicks(-1);
        }

        public static bool IsWeekend(this DateTime date)
        {
            return date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday;
        }

        // Business days only - copied from old VB module (2016)
        public static DateTime AddBusinessDays(this DateTime start, int businessDays)
        {
            var direction = businessDays < 0 ? -1 : 1;
            var remaining = Math.Abs(businessDays);
            var current = start;

            while (remaining > 0)
            {
                current = current.AddDays(direction);
                if (!current.IsWeekend())
                {
                    remaining--;
                }
            }

            return current;
        }
    }
}
