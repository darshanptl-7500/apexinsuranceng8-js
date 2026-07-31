using System;

namespace Apex.Business.Services
{
    /// <summary>
    /// Shared entity-type normalization for Unified Workbench / workspace APIs.
    /// </summary>
    public static class WorkbenchEntityTypes
    {
        public static string Normalize(string type)
        {
            if (string.IsNullOrWhiteSpace(type)) return null;
            switch (type.Trim().ToLowerInvariant())
            {
                case "customer":
                case "customers":
                    return "customer";
                case "policy":
                case "policies":
                    return "policy";
                case "claim":
                case "claims":
                    return "claim";
                case "submission":
                case "submissions":
                    return "submission";
                case "invoice":
                case "invoices":
                    return "invoice";
                case "document":
                case "documents":
                    return "document";
                default:
                    return null;
            }
        }

        public static bool IsSupportedWorkbenchType(string type)
        {
            var n = Normalize(type);
            return n == "customer" || n == "policy" || n == "claim" || n == "submission";
        }

        public static string StatusTone(string status)
        {
            if (string.IsNullOrWhiteSpace(status)) return "default";
            var s = status.Trim().ToLowerInvariant();
            if (s == "active" || s == "bound" || s == "paid" || s == "approved" || s == "open") return "success";
            if (s == "pending" || s == "inreview" || s == "in review" || s == "quoted" || s == "prospect") return "warning";
            if (s == "cancelled" || s == "canceled" || s == "denied" || s == "closed" || s == "suspended" || s == "expired") return "danger";
            return "default";
        }
    }
}
