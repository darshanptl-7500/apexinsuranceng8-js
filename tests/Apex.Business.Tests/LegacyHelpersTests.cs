using System;
using Apex.Business.Services;
using Apex.Repositories.Entities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Apex.Business.Tests
{
    [TestClass]
    public class RatingHelperTests
    {
        private readonly RatingHelper _helper = new RatingHelper();

        [TestMethod]
        public void CalculatePremium_AppliesMinimumForSmallExposure()
        {
            var premium = _helper.CalculatePremium(100m, "WC", 1m);
            Assert.AreEqual(500m, premium);
        }

        [TestMethod]
        public void RateEndorsement_ProRatesByDaysRemaining()
        {
            var amount = _helper.RateEndorsement(3650m, 100, 365);
            Assert.AreEqual(1000m, amount);
        }

        [TestMethod]
        public void RateRenewal_IncreasesForHighLossRatio()
        {
            var renewed = _helper.RateRenewal(1000m, 0.80m, 1);
            Assert.AreEqual(1150m, renewed);
        }

        [TestMethod]
        public void RateEndorsement_ReturnsZeroWhenPolicyDaysInvalid()
        {
            Assert.AreEqual(0m, _helper.RateEndorsement(1000m, 10, 0));
        }
    }

    [TestClass]
    public class LegacyClaimHelperTests
    {
        private readonly LegacyClaimHelper _helper = new LegacyClaimHelper();

        [TestMethod]
        public void CalculateInitialReserve_UsesDefaultWhenUnset()
        {
            var reserve = _helper.CalculateInitialReserve(new Claim { ReserveAmount = 0m });
            Assert.AreEqual(10000m, reserve);
        }

        [TestMethod]
        public void CalculateInitialReserve_AppliesSiuUpliftAboveThreshold()
        {
            var reserve = _helper.CalculateInitialReserve(new Claim { ReserveAmount = 30000m });
            Assert.AreEqual(33000m, reserve);
        }

        [TestMethod]
        public void RequiresSupervisorApproval_AboveFiftyThousand()
        {
            Assert.IsTrue(_helper.RequiresSupervisorApproval(50000.01m));
            Assert.IsFalse(_helper.RequiresSupervisorApproval(50000m));
        }

        [TestMethod]
        public void GetDiaryDueDays_UsesClaimTypeRules()
        {
            Assert.AreEqual(7, _helper.GetDiaryDueDays("LITIGATION"));
            Assert.AreEqual(14, _helper.GetDiaryDueDays("MEDICAL"));
            Assert.AreEqual(30, _helper.GetDiaryDueDays("PROPERTY"));
        }

        [TestMethod]
        public void GenerateClaimNumber_UsesLegacyPrefix()
        {
            StringAssert.StartsWith(_helper.GenerateClaimNumber(), "CLM-LEG-");
        }
    }

    [TestClass]
    public class OldCustomerManagerTests
    {
        private readonly OldCustomerManager _manager = new OldCustomerManager();

        [TestMethod]
        public void CalculateRisk_AddsStateLoad()
        {
            Assert.AreEqual(60m, _manager.CalculateRisk(new Customer { State = "CA" }));
            Assert.AreEqual(62m, _manager.CalculateRisk(new Customer { State = "NY" }));
            Assert.AreEqual(50m, _manager.CalculateRisk(new Customer { State = "TX" }));
        }

        [TestMethod]
        public void ValidateTaxId_RequiresTenCharsWithDash()
        {
            Assert.IsTrue(_manager.ValidateTaxId("12-3456789"));
            Assert.IsFalse(_manager.ValidateTaxId("123456789"));
            Assert.IsFalse(_manager.ValidateTaxId(null));
        }

        [TestMethod]
        public void FormatLegacyCustomerKey_IncludesCustomerNumber()
        {
            var key = _manager.FormatLegacyCustomerKey("C100");
            StringAssert.StartsWith(key, "LEG-CUST-C100-");
        }
    }

    [TestClass]
    public class AppConstantsTests
    {
        [TestMethod]
        public void ApplicationIdentity_IsStable()
        {
            Assert.AreEqual("Apex Commercial Insurance Platform", Apex.Common.Constants.AppConstants.ApplicationName);
            Assert.AreEqual("en-US", Apex.Common.Constants.AppConstants.DefaultCulture);
            Assert.AreEqual(25, Apex.Common.Constants.AppConstants.DefaultPageSize);
            Assert.AreEqual("POL-", Apex.Common.Constants.AppConstants.PolicyNumberPrefix);
            Assert.AreEqual("CLM-", Apex.Common.Constants.AppConstants.ClaimNumberPrefix);
        }
    }
}
