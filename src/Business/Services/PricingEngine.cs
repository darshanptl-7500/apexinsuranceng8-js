using System;
using System.Collections.Generic;

namespace Apex.Business.Services
{
    /// <summary>
    /// Commercial pricing engine (demo). Applies rate-table lookup + sequential rating steps.
    /// Not a certified actuarial / ISO / NCCI platform — deterministic demo formulas only.
    /// </summary>
    public class PricingEngine
    {
        public const string EngineVersion = "ACIP-Pricing-1.0";

        public PricingResult Calculate(PricingInput input, PricingRateRow rate)
        {
            if (input == null) throw new ArgumentNullException("input");
            if (rate == null) throw new ArgumentNullException("rate");

            var steps = new List<PricingStep>();
            var exposure = Math.Max(0m, input.ExposureAmount);
            var baseRate = rate.BaseRate;
            var rateBasis = string.IsNullOrWhiteSpace(rate.RateBasisCode) ? "PerThousand" : rate.RateBasisCode;

            decimal raw;
            string basisNote;
            if (string.Equals(rateBasis, "Flat", StringComparison.OrdinalIgnoreCase))
            {
                raw = baseRate;
                basisNote = "Flat base rate";
            }
            else if (string.Equals(rateBasis, "PerHundred", StringComparison.OrdinalIgnoreCase))
            {
                raw = exposure * baseRate / 100m;
                basisNote = "Exposure × rate / 100";
            }
            else
            {
                // PerThousand (commercial default)
                raw = exposure * baseRate / 1000m;
                basisNote = "Exposure × rate / 1000";
            }

            steps.Add(new PricingStep
            {
                Sequence = 1,
                Code = "BASE",
                Description = string.Format("Base premium ({0}): exposure {1:0.##} @ rate {2:0.######}", basisNote, exposure, baseRate),
                Factor = baseRate,
                Amount = Round(raw)
            });

            var experience = CoalescePositive(input.ExperienceMod, 1m);
            raw = Round(raw * experience);
            steps.Add(Step(2, "EXPERIENCE", "Experience modification", experience, raw));

            var schedule = CoalescePositive(input.ScheduleMod, 1m);
            raw = Round(raw * schedule);
            steps.Add(Step(3, "SCHEDULE", "Schedule modification", schedule, raw));

            var hazard = CoalescePositive(input.HazardFactor, 1m);
            raw = Round(raw * hazard);
            steps.Add(Step(4, "HAZARD", "Hazard / underwriting factor", hazard, raw));

            var ilf = CoalescePositive(input.IncreasedLimitsFactor, 1m);
            raw = Round(raw * ilf);
            steps.Add(Step(5, "ILF", "Increased limits factor", ilf, raw));

            var terrorism = rate.TerrorismLoad.GetValueOrDefault(0m);
            if (terrorism > 0m && AppliesTerrorism(input.ProductCode, rate.LineOfBusinessCode))
            {
                raw = Round(raw * (1m + terrorism));
                steps.Add(Step(6, "TRIA", "Terrorism / TRIA load", 1m + terrorism, raw));
            }
            else
            {
                steps.Add(Step(6, "TRIA", "Terrorism / TRIA load (not applied)", 1m, raw));
            }

            var expense = rate.ExpenseLoad.GetValueOrDefault(0.15m);
            if (expense < 0m) expense = 0m;
            raw = Round(raw * (1m + expense));
            steps.Add(Step(7, "EXPENSE", "Company expense load", 1m + expense, raw));

            var tax = rate.TaxLoad.GetValueOrDefault(0m);
            if (tax > 0m)
            {
                raw = Round(raw * (1m + tax));
                steps.Add(Step(8, "TAX", "Premium tax / surcharge", 1m + tax, raw));
            }

            var minPrem = rate.MinimumPremium.GetValueOrDefault(500m);
            var maxPrem = rate.MaximumPremium.GetValueOrDefault(5000000m);
            var beforeClamp = raw;
            if (raw < minPrem)
            {
                raw = minPrem;
                steps.Add(Step(9, "MIN", "Minimum premium applied", minPrem, raw));
            }
            else if (raw > maxPrem)
            {
                raw = maxPrem;
                steps.Add(Step(9, "MAX", "Maximum premium applied", maxPrem, raw));
            }
            else
            {
                steps.Add(Step(9, "CLAMP", "Within min/max (" + minPrem.ToString("0.##") + "–" + maxPrem.ToString("0.##") + ")", 1m, raw));
            }

            return new PricingResult
            {
                EngineVersion = EngineVersion,
                ManualCode = rate.ManualCode,
                ManualVersion = rate.ManualVersion,
                ClassCode = rate.ClassCode,
                TerritoryCode = rate.TerritoryCode,
                LineOfBusinessCode = rate.LineOfBusinessCode,
                RateBasisCode = rateBasis,
                BaseRate = baseRate,
                ExposureAmount = exposure,
                FinalPremium = Round(raw),
                UnclampedPremium = Round(beforeClamp),
                Steps = steps
            };
        }

        private static bool AppliesTerrorism(string productCode, string lob)
        {
            var code = (productCode ?? "") + " " + (lob ?? "");
            return code.IndexOf("CGL", StringComparison.OrdinalIgnoreCase) >= 0
                || code.IndexOf("GL", StringComparison.OrdinalIgnoreCase) >= 0
                || code.IndexOf("CP", StringComparison.OrdinalIgnoreCase) >= 0
                || code.IndexOf("PROP", StringComparison.OrdinalIgnoreCase) >= 0
                || code.IndexOf("UMB", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static PricingStep Step(int seq, string code, string desc, decimal factor, decimal amount)
        {
            return new PricingStep
            {
                Sequence = seq,
                Code = code,
                Description = desc,
                Factor = factor,
                Amount = amount
            };
        }

        private static decimal CoalescePositive(decimal? value, decimal fallback)
        {
            if (!value.HasValue || value.Value <= 0m) return fallback;
            return value.Value;
        }

        private static decimal Round(decimal value)
        {
            return Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }
    }

    public class PricingInput
    {
        public string ProductCode { get; set; }
        public decimal ExposureAmount { get; set; }
        public decimal? ExperienceMod { get; set; }
        public decimal? ScheduleMod { get; set; }
        public decimal? HazardFactor { get; set; }
        public decimal? IncreasedLimitsFactor { get; set; }
    }

    public class PricingRateRow
    {
        public string ManualCode { get; set; }
        public string ManualVersion { get; set; }
        public string LineOfBusinessCode { get; set; }
        public string ClassCode { get; set; }
        public string TerritoryCode { get; set; }
        public string RateBasisCode { get; set; }
        public decimal BaseRate { get; set; }
        public decimal? MinimumPremium { get; set; }
        public decimal? MaximumPremium { get; set; }
        public decimal? ExpenseLoad { get; set; }
        public decimal? TaxLoad { get; set; }
        public decimal? TerrorismLoad { get; set; }
    }

    public class PricingStep
    {
        public int Sequence { get; set; }
        public string Code { get; set; }
        public string Description { get; set; }
        public decimal Factor { get; set; }
        public decimal Amount { get; set; }
    }

    public class PricingResult
    {
        public string EngineVersion { get; set; }
        public string ManualCode { get; set; }
        public string ManualVersion { get; set; }
        public string ClassCode { get; set; }
        public string TerritoryCode { get; set; }
        public string LineOfBusinessCode { get; set; }
        public string RateBasisCode { get; set; }
        public decimal BaseRate { get; set; }
        public decimal ExposureAmount { get; set; }
        public decimal FinalPremium { get; set; }
        public decimal UnclampedPremium { get; set; }
        public List<PricingStep> Steps { get; set; }
    }
}
