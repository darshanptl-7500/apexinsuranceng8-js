using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using Apex.Common.Enums;
using Apex.Repositories.Entities;

namespace Apex.Repositories
{
    public interface IClaimRepository : IRepository<Claim>
    {
        Claim GetByClaimNumber(string claimNumber);
        IEnumerable<Claim> GetOpenClaimsForPolicy(Guid policyId);
        decimal GetTotalPaidForClaim(Guid claimId);
    }

    public class ClaimRepository : Repository<Claim>, IClaimRepository
    {
        public ClaimRepository(ApexDbContext context)
            : base(context)
        {
        }

        public Claim GetByClaimNumber(string claimNumber)
        {
            return Context.Claims
                .Include("Policy")
                .Include("Payments")
                .FirstOrDefault(c => c.ClaimNumber == claimNumber && !c.IsDeleted);
        }

        public IEnumerable<Claim> GetOpenClaimsForPolicy(Guid policyId)
        {
            return Context.Claims
                .Where(c => c.PolicyId == policyId
                    && !c.IsDeleted
                    && c.Status != ClaimStatus.Closed
                    && c.Status != ClaimStatus.Denied)
                .ToList();
        }

        public decimal GetTotalPaidForClaim(Guid claimId)
        {
            // Should use Claim.PaidAmount but Payments table is source of truth per Claims team
            return Context.ClaimPayments
                .Where(p => p.ClaimId == claimId && p.Status == PaymentStatus.Completed)
                .Select(p => p.Amount)
                .DefaultIfEmpty(0)
                .Sum();
        }
    }
}
