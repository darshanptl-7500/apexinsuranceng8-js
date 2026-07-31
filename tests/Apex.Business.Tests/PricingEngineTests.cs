using Apex.Business.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Apex.Business.Tests
{
    [TestClass]
    public class PricingEngineTests
    {
        private readonly PricingEngine _engine = new PricingEngine();

        private static PricingRateRow BaseRate(string basis = "PerThousand", decimal baseRate = 2.5m)
        {
            return new PricingRateRow
            {
                ManualCode = "DEMO",
                ManualVersion = "1",
                ClassCode = "8810",
                TerritoryCode = "01",
                LineOfBusinessCode = "WC",
                RateBasisCode = basis,
                BaseRate = baseRate,
                ExpenseLoad = 0.10m,
                TaxLoad = 0m,
                TerrorismLoad = 0m,
                MinimumPremium = 100m,
                MaximumPremium = 1000000m
            };
        }

        [TestMethod]
        public void Calculate_ThrowsWhenInputMissing()
        {
            try
            {
                _engine.Calculate(null, BaseRate());
                Assert.Fail("Expected ArgumentNullException");
            }
            catch (System.ArgumentNullException)
            {
            }
        }

        [TestMethod]
        public void Calculate_PerThousandAppliesModsAndExpense()
        {
            var input = new PricingInput
            {
                ProductCode = "WC",
                ExposureAmount = 100000m,
                ExperienceMod = 1.0m,
                ScheduleMod = 1.0m,
                HazardFactor = 1.0m,
                IncreasedLimitsFactor = 1.0m
            };

            var result = _engine.Calculate(input, BaseRate("PerThousand", 2.5m));

            // Base = 100000 * 2.5 / 1000 = 250; expense 10% => 275
            Assert.AreEqual(PricingEngine.EngineVersion, result.EngineVersion);
            Assert.AreEqual(250m, result.Steps[0].Amount);
            Assert.AreEqual(275m, result.FinalPremium);
            Assert.IsTrue(result.Steps.Count >= 7);
        }

        [TestMethod]
        public void Calculate_FlatBasisUsesBaseRateDirectly()
        {
            var input = new PricingInput
            {
                ProductCode = "CGL",
                ExposureAmount = 50000m
            };
            var rate = BaseRate("Flat", 1200m);
            rate.ExpenseLoad = 0m;
            rate.MinimumPremium = 0m;

            var result = _engine.Calculate(input, rate);
            Assert.AreEqual(1200m, result.FinalPremium);
        }

        [TestMethod]
        public void Calculate_AppliesMinimumPremiumClamp()
        {
            var input = new PricingInput
            {
                ProductCode = "WC",
                ExposureAmount = 100m
            };
            var rate = BaseRate("PerThousand", 1m);
            rate.ExpenseLoad = 0m;
            rate.MinimumPremium = 500m;

            var result = _engine.Calculate(input, rate);
            Assert.AreEqual(500m, result.FinalPremium);
        }
    }
}
