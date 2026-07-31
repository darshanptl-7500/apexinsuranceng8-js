using System;

namespace Apex.Business.Services
{
    /// <summary>
    /// PremiumCalculator - primary premium calculation service.
    /// TODO(2018-07): Consolidate with RatingHelper - duplicate formulas
    /// </summary>
    public class PremiumCalculator
    {
        // magic numbers from 2016 rate manual
        private const decimal BaseRateGl = 0.0035m;
        private const decimal BaseRateWc = 0.0125m;
        private const decimal BaseRateAuto = 0.0085m;
        private const decimal MinPremium = 500m;
        private const decimal MaxPremium = 5000000m;
        private const decimal TerrorismFactor = 0.02m;
        private const decimal CompanyExpenseLoad = 0.15m;

        public decimal CalculateBasePremium(decimal exposure, string productCode, decimal experienceMod)
        {
            var baseRate = GetBaseRate(productCode);
            var premium = exposure * baseRate * experienceMod;
            premium = ApplyTerrorismCharge(premium, productCode);
            premium = ApplyExpenseLoad(premium);
            return ApplyMinMax(premium);
        }

        public decimal CalculateRenewalPremium(decimal currentPremium, decimal lossRatio, int years)
        {
            // FIXME(2019-11): loss ratio threshold magic numbers from actuarial Excel
            var adjustment = 1.0m;
            if (lossRatio > 0.75m) adjustment = 1.15m;
            else if (lossRatio > 0.60m) adjustment = 1.08m;
            else if (lossRatio < 0.40m) adjustment = 0.95m;

            if (years >= 5) adjustment -= 0.03m;
            return ApplyMinMax(currentPremium * adjustment);
        }

        public decimal CalculateEndorsementPremium(decimal annualPremium, int daysRemaining, int totalDays)
        {
            if (totalDays <= 0) return 0;
            return Math.Round(annualPremium * daysRemaining / totalDays, 2);
        }

        public decimal CalculateProRataCancellation(decimal annualPremium, int daysUsed, int totalDays)
        {
            if (totalDays <= 0) return 0;
            var earned = annualPremium * daysUsed / totalDays;
            return Math.Round(annualPremium - earned, 2);
        }

        private decimal GetBaseRate(string productCode)
        {
            switch (productCode)
            {
                case "GL": return BaseRateGl;
                case "WC": return BaseRateWc;
                case "AUTO": return BaseRateAuto;
                default: return BaseRateGl;
            }
        }

        private decimal ApplyTerrorismCharge(decimal premium, string productCode)
        {
            if (productCode == "PROP" || productCode == "GL")
                return premium * (1 + TerrorismFactor);
            return premium;
        }

        private decimal ApplyExpenseLoad(decimal premium)
        {
            return premium * (1 + CompanyExpenseLoad);
        }

        private decimal ApplyMinMax(decimal premium)
        {
            if (premium < MinPremium) return MinPremium;
            if (premium > MaxPremium) return MaxPremium;
            return Math.Round(premium, 2);
        }
    }
}
