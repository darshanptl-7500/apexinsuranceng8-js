using System;
using System.Linq;
using Apex.Business.DTOs;
using Apex.Business.Services;
using Apex.Business.Tests.Fakes;
using Apex.Common.Enums;
using Apex.Repositories.Entities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Apex.Business.Tests
{
    [TestClass]
    public class CustomerServiceTests
    {
        [TestMethod]
        public void GetById_FailsWhenMissing()
        {
            var svc = new CustomerService(new FakeCustomerRepository(), null);
            var result = svc.GetById(Guid.NewGuid());
            Assert.IsFalse(result.Success);
            Assert.AreEqual("Customer not found.", result.Errors[0]);
        }

        [TestMethod]
        public void GetById_ReturnsMappedCustomer()
        {
            var id = Guid.NewGuid();
            var repo = new FakeCustomerRepository();
            repo.Seed(new Customer
            {
                Id = id,
                CustomerNumber = "C-100",
                CompanyName = "Acme Corp",
                CreatedAt = DateTime.UtcNow
            });
            var svc = new CustomerService(repo, null);
            var result = svc.GetById(id);
            Assert.IsTrue(result.Success);
            Assert.AreEqual("Acme Corp", result.Data.CompanyName);
            Assert.AreEqual("C-100", result.Data.CustomerNumber);
        }

        [TestMethod]
        public void Search_ReturnsMatchingCompanies()
        {
            var repo = new FakeCustomerRepository();
            repo.Seed(
                new Customer { Id = Guid.NewGuid(), CompanyName = "Acme Steel", CreatedAt = DateTime.UtcNow },
                new Customer { Id = Guid.NewGuid(), CompanyName = "Beta Foods", CreatedAt = DateTime.UtcNow });
            var svc = new CustomerService(repo, null);
            var result = svc.Search("Acme");
            Assert.IsTrue(result.Success);
            Assert.AreEqual(1, result.Data.Count);
            Assert.AreEqual("Acme Steel", result.Data[0].CompanyName);
        }
    }

    [TestClass]
    public class PolicyServiceTests
    {
        [TestMethod]
        public void GetById_FailsWhenMissing()
        {
            var svc = new PolicyService(new FakePolicyRepository(), null);
            Assert.IsFalse(svc.GetById(Guid.NewGuid()).Success);
        }

        [TestMethod]
        public void BindPolicy_RejectsActivePolicy()
        {
            var id = Guid.NewGuid();
            var repo = new FakePolicyRepository();
            repo.Seed(new Policy
            {
                Id = id,
                PolicyNumber = "POL-1",
                Status = PolicyStatus.Active,
                EffectiveDate = DateTime.UtcNow.AddMonths(-1),
                ExpirationDate = DateTime.UtcNow.AddMonths(11),
                TotalPremium = 1000m,
                CreatedAt = DateTime.UtcNow
            });
            var svc = new PolicyService(repo, null);
            var result = svc.BindPolicy(id);
            Assert.IsFalse(result.Success);
            StringAssert.Contains(result.Errors[0], "cannot be bound");
        }

        [TestMethod]
        public void BindPolicy_BindsQuotedPolicy()
        {
            var id = Guid.NewGuid();
            var repo = new FakePolicyRepository();
            repo.Seed(new Policy
            {
                Id = id,
                PolicyNumber = "POL-2",
                Status = PolicyStatus.Quoted,
                EffectiveDate = DateTime.UtcNow,
                ExpirationDate = DateTime.UtcNow.AddYears(1),
                TotalPremium = 2500m,
                CreatedAt = DateTime.UtcNow
            });
            var svc = new PolicyService(repo, null);
            var result = svc.BindPolicy(id);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(PolicyStatus.Bound, result.Data.Status);
            Assert.AreEqual(1, repo.SaveChangesCount);
        }

        [TestMethod]
        public void CancelPolicy_MarksCancelled()
        {
            var id = Guid.NewGuid();
            var cancelDate = DateTime.UtcNow.Date;
            var repo = new FakePolicyRepository();
            repo.Seed(new Policy
            {
                Id = id,
                PolicyNumber = "POL-3",
                Status = PolicyStatus.Active,
                EffectiveDate = cancelDate.AddMonths(-6),
                ExpirationDate = cancelDate.AddMonths(6),
                TotalPremium = 3650m,
                CreatedAt = DateTime.UtcNow
            });
            var svc = new PolicyService(repo, null);
            var result = svc.CancelPolicy(new CancellationRequestDto
            {
                PolicyId = id,
                CancellationDate = cancelDate,
                ProRata = false
            });
            Assert.IsTrue(result.Success);
            Assert.AreEqual(PolicyStatus.Cancelled, result.Data.Status);
            Assert.AreEqual(cancelDate, result.Data.ExpirationDate);
        }
    }

    [TestClass]
    public class ClaimServiceTests
    {
        [TestMethod]
        public void GetById_FailsWhenMissing()
        {
            var svc = new ClaimService(new FakeClaimRepository(), new FakePolicyRepository());
            Assert.IsFalse(svc.GetById(Guid.NewGuid()).Success);
        }

        [TestMethod]
        public void CreateFnol_FailsWhenPolicyMissing()
        {
            var svc = new ClaimService(new FakeClaimRepository(), new FakePolicyRepository());
            var result = svc.CreateFnol(new FnolRequestDto
            {
                PolicyId = Guid.NewGuid(),
                DateOfLoss = DateTime.UtcNow.AddDays(-1),
                Description = "Water damage",
                EstimatedLoss = 5000m
            });
            Assert.IsFalse(result.Success);
            Assert.AreEqual("Policy not found.", result.Errors[0]);
        }

        [TestMethod]
        public void CreateFnol_CreatesOpenClaim()
        {
            var policyId = Guid.NewGuid();
            var customerId = Guid.NewGuid();
            var policies = new FakePolicyRepository();
            policies.Seed(new Policy
            {
                Id = policyId,
                CustomerId = customerId,
                PolicyNumber = "POL-FNOL",
                Status = PolicyStatus.Active,
                EffectiveDate = DateTime.UtcNow.AddMonths(-1),
                ExpirationDate = DateTime.UtcNow.AddMonths(11),
                CreatedAt = DateTime.UtcNow
            });
            var claims = new FakeClaimRepository();
            var svc = new ClaimService(claims, policies);
            var result = svc.CreateFnol(new FnolRequestDto
            {
                PolicyId = policyId,
                DateOfLoss = DateTime.UtcNow.AddDays(-2),
                Description = "Fire",
                EstimatedLoss = 12000m
            });
            Assert.IsTrue(result.Success);
            Assert.AreEqual(ClaimStatus.Open, result.Data.Status);
            Assert.AreEqual(12000m, result.Data.ReserveAmount);
            Assert.AreEqual(1, claims.GetAll().Count());
            Assert.AreEqual(1, claims.SaveChangesCount);
        }

        [TestMethod]
        public void ProcessPayment_RejectsWhenExceedsReserve()
        {
            var claimId = Guid.NewGuid();
            var claims = new FakeClaimRepository();
            claims.Seed(new Claim
            {
                Id = claimId,
                ClaimNumber = "CLM-1",
                ReserveAmount = 1000m,
                PaidAmount = 800m,
                Status = ClaimStatus.Open,
                CreatedAt = DateTime.UtcNow
            });
            var svc = new ClaimService(claims, new FakePolicyRepository());
            var result = svc.ProcessPayment(new ClaimPaymentRequestDto { ClaimId = claimId, Amount = 300m });
            Assert.IsFalse(result.Success);
            Assert.AreEqual("Payment exceeds available reserve.", result.Errors[0]);
        }

        [TestMethod]
        public void ProcessPayment_IncrementsPaidAmount()
        {
            var claimId = Guid.NewGuid();
            var claims = new FakeClaimRepository();
            claims.Seed(new Claim
            {
                Id = claimId,
                ClaimNumber = "CLM-2",
                ReserveAmount = 5000m,
                PaidAmount = 1000m,
                Status = ClaimStatus.Open,
                CreatedAt = DateTime.UtcNow
            });
            var svc = new ClaimService(claims, new FakePolicyRepository());
            var result = svc.ProcessPayment(new ClaimPaymentRequestDto { ClaimId = claimId, Amount = 500m });
            Assert.IsTrue(result.Success);
            Assert.AreEqual(1500m, result.Data.PaidAmount);
        }
    }
}
