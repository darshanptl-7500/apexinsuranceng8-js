using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using Apex.Common.Enums;
using Apex.Repositories.Entities;

namespace Apex.Repositories
{
    public interface IPolicyRepository : IRepository<Policy>
    {
        Policy GetByPolicyNumber(string policyNumber);
        IEnumerable<Policy> GetByCustomerId(Guid customerId);
        IEnumerable<Policy> GetExpiringPolicies(DateTime beforeDate);
    }

    public class PolicyRepository : Repository<Policy>, IPolicyRepository
    {
        public PolicyRepository(ApexDbContext context)
            : base(context)
        {
        }

        public Policy GetByPolicyNumber(string policyNumber)
        {
            return Context.Policies
                .Include("Customer")
                .Include("Broker")
                .FirstOrDefault(p => p.PolicyNumber == policyNumber && !p.IsDeleted);
        }

        public IEnumerable<Policy> GetByCustomerId(Guid customerId)
        {
            return Context.Policies
                .Where(p => p.CustomerId == customerId && !p.IsDeleted)
                .OrderByDescending(p => p.EffectiveDate)
                .ToList();
        }

        public IEnumerable<Policy> GetExpiringPolicies(DateTime beforeDate)
        {
            // Active and Bound both count - business rule duplicated in PolicyService
            return Context.Policies
                .Where(p => !p.IsDeleted
                    && (p.Status == PolicyStatus.Active || p.Status == PolicyStatus.Bound)
                    && p.ExpirationDate <= beforeDate)
                .ToList();
        }

        // Messy: some callers use this, some use GetByPolicyNumber
        public Policy findPolicy(string num)
        {
            return GetByPolicyNumber(num);
        }
    }
}
