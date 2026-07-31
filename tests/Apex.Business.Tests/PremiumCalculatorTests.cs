using Apex.Business.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Apex.Business.Tests
{
    [TestClass]
    public class PremiumCalculatorTests
    {
        private readonly PremiumCalculator _calc = new PremiumCalculator();

        [TestMethod]
        public void CalculateBasePremium_AppliesMinimum()
        {
            var premium = _calc.CalculateBasePremium(100m, "WC", 1m);
            Assert.AreEqual(500m, premium);
        }

        [TestMethod]
        public void CalculateEndorsementPremium_ProRatesByDays()
        {
            var premium = _calc.CalculateEndorsementPremium(3650m, 100, 365);
            Assert.AreEqual(1000m, premium);
        }

        [TestMethod]
        public void CalculateProRataCancellation_ReturnsUnearned()
        {
            var refund = _calc.CalculateProRataCancellation(3650m, 65, 365);
            Assert.AreEqual(3000m, refund);
        }

        [TestMethod]
        public void CalculateRenewalPremium_IncreasesForHighLossRatio()
        {
            var renewed = _calc.CalculateRenewalPremium(1000m, 0.80m, 1);
            Assert.AreEqual(1150m, renewed);
        }
    }
}
