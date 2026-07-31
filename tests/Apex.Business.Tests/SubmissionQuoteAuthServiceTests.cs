using System;
using Apex.Business.DTOs;
using Apex.Business.Services;
using Apex.Infrastructure.Auth;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Apex.Business.Tests
{
    [TestClass]
    public class SubmissionAndQuoteServiceTests
    {
        [TestMethod]
        public void SubmissionService_Create_AssignsNumberAndPendingStatus()
        {
            var svc = new SubmissionService(null);
            var result = svc.Create(new SubmissionDto());
            Assert.IsTrue(result.Success);
            Assert.AreEqual("PENDING", result.Data.Status);
            StringAssert.StartsWith(result.Data.SubmissionNumber, "SUB-");
        }

        [TestMethod]
        public void SubmissionService_AssignUnderwriter_SetsInReview()
        {
            var svc = new SubmissionService(null);
            var id = Guid.NewGuid();
            var result = svc.AssignUnderwriter(id, "UW-9");
            Assert.IsTrue(result.Success);
            Assert.AreEqual("IN_REVIEW", result.Data.Status);
            Assert.AreEqual("UW-9", result.Data.AssignedUnderwriter);
        }

        [TestMethod]
        public void SubmissionService_Refer_SetsReferred()
        {
            var svc = new SubmissionService(null);
            var result = svc.Refer(Guid.NewGuid(), new ReferralDto());
            Assert.IsTrue(result.Success);
            Assert.AreEqual("REFERRED", result.Data.Status);
        }

        [TestMethod]
        public void QuoteService_Create_AppliesMinimumPremiumViaRatingHelper()
        {
            var svc = new QuoteService();
            var result = svc.Create(new QuoteDto { TotalPremium = 100m });
            Assert.IsTrue(result.Success);
            Assert.AreEqual("OPEN", result.Data.Status);
            Assert.IsTrue(result.Data.TotalPremium >= 500m);
            StringAssert.StartsWith(result.Data.QuoteNumber, "QTE-");
        }

        [TestMethod]
        public void QuoteService_Bind_And_Expire_UpdateStatus()
        {
            var svc = new QuoteService();
            var id = Guid.NewGuid();
            Assert.AreEqual("BOUND", svc.Bind(id).Data.Status);
            Assert.AreEqual("EXPIRED", svc.Expire(id).Data.Status);
        }
    }

    [TestClass]
    public class AuthServiceValidationTests
    {
        [TestMethod]
        public void Login_RequiresUsername_WithoutTouchingDatabase()
        {
            var svc = new AuthService(null, new StubJwt());
            var result = svc.Login(null);
            Assert.IsFalse(result.Success);
            Assert.AreEqual("Username is required.", result.Errors[0]);

            result = svc.Login(new LoginRequestDto { UserName = " " });
            Assert.IsFalse(result.Success);
            Assert.AreEqual("Username is required.", result.Errors[0]);
        }

        private sealed class StubJwt : IJwtTokenService
        {
            public string GenerateToken(string userId, string userName, System.Collections.Generic.IEnumerable<string> roles) => "token";
            public System.Security.Claims.ClaimsPrincipal ValidateToken(string token) => null;
        }
    }
}
