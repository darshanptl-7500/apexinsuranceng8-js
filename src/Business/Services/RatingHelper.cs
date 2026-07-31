using System;

namespace Apex.Business.Services
{
    /// <summary>
    /// RatingHelper - DUPLICATE premium formulas from PremiumCalculator.
    /// DEPRECATED(2020-03): Use PremiumCalculator instead - but 14 callers still use this
    /// HACK(2017): Ported from VB6 rating module - rates may differ slightly
    /// </summary>
    public class RatingHelper
    {
        // intentionally duplicated constants - DO NOT sync without actuarial signoff
        private const decimal GlRate = 0.0035m;
        private const decimal WcRate = 0.0125m;
        private const decimal AutoRate = 0.0085m;
        private const decimal MinimumPremium = 500m;
        private const decimal MaximumPremium = 5000000m;
        private const decimal TrpCharge = 0.02m;
        private const decimal ExpenseLoad = 0.15m;

        public decimal CalculatePremium(decimal exposure, string lineOfBusiness, decimal mod)
        {
            var rate = ResolveRate(lineOfBusiness);
            var raw = exposure * rate * mod;
            raw = AddTerrorism(raw, lineOfBusiness);
            raw = AddExpenses(raw);
            return ClampPremium(raw);
        }

        public decimal RateRenewal(decimal existingPremium, decimal lr, int tenure)
        {
            var factor = 1.0m;
            if (lr > 0.75m) factor = 1.15m;
            else if (lr > 0.60m) factor = 1.08m;
            else if (lr < 0.40m) factor = 0.95m;
            if (tenure >= 5) factor -= 0.03m;
            return ClampPremium(existingPremium * factor);
        }

        public decimal RateEndorsement(decimal annual, int daysLeft, int policyDays)
        {
            if (policyDays <= 0) return 0m;
            return Math.Round(annual * daysLeft / policyDays, 2);
        }

        private decimal ResolveRate(string lob)
        {
            if (lob == "WC") return WcRate;
            if (lob == "AUTO") return AutoRate;
            return GlRate;
        }

        private decimal AddTerrorism(decimal p, string lob)
        {
            if (lob == "PROP" || lob == "GL") return p * (1 + TrpCharge);
            return p;
        }

        private decimal AddExpenses(decimal p)
        {
            return p * (1 + ExpenseLoad);
        }

        private decimal ClampPremium(decimal p)
        {
            if (p < MinimumPremium) return MinimumPremium;
            if (p > MaximumPremium) return MaximumPremium;
            return Math.Round(p, 2);
        }
    }
}
