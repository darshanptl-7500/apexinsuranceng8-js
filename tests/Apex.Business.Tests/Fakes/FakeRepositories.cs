using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using Apex.Repositories;
using Apex.Repositories.Entities;

namespace Apex.Business.Tests.Fakes
{
    internal abstract class FakeRepository<T> : IRepository<T> where T : BaseEntity
    {
        protected readonly List<T> Items = new List<T>();

        public int SaveChangesCount { get; private set; }

        public void Seed(params T[] entities)
        {
            Items.AddRange(entities);
        }

        public virtual T GetById(Guid id)
        {
            return Items.FirstOrDefault(x => x.Id == id && !x.IsDeleted);
        }

        public IEnumerable<T> GetAll()
        {
            return Items.Where(x => !x.IsDeleted).ToList();
        }

        public IEnumerable<T> Find(Expression<Func<T, bool>> predicate)
        {
            return Items.AsQueryable().Where(predicate).ToList();
        }

        public void Add(T entity)
        {
            Items.Add(entity);
        }

        public void Update(T entity)
        {
            var idx = Items.FindIndex(x => x.Id == entity.Id);
            if (idx >= 0) Items[idx] = entity;
        }

        public void Remove(T entity)
        {
            Items.Remove(entity);
        }

        public int SaveChanges()
        {
            SaveChangesCount++;
            return 1;
        }
    }

    internal sealed class FakeCustomerRepository : FakeRepository<Customer>, ICustomerRepository
    {
        public Customer GetByCustomerNumber(string customerNumber)
        {
            return Items.FirstOrDefault(c => c.CustomerNumber == customerNumber && !c.IsDeleted);
        }

        public IEnumerable<Customer> SearchByName(string nameFragment)
        {
            if (string.IsNullOrWhiteSpace(nameFragment)) return new List<Customer>();
            var term = nameFragment.Trim();
            return Items.Where(c => !c.IsDeleted
                && ((c.CompanyName != null && c.CompanyName.Contains(term))
                    || (c.ContactName != null && c.ContactName.Contains(term)))).ToList();
        }
    }

    internal sealed class FakePolicyRepository : FakeRepository<Policy>, IPolicyRepository
    {
        public Policy GetByPolicyNumber(string policyNumber)
        {
            return Items.FirstOrDefault(p => p.PolicyNumber == policyNumber && !p.IsDeleted);
        }

        public IEnumerable<Policy> GetByCustomerId(Guid customerId)
        {
            return Items.Where(p => p.CustomerId == customerId && !p.IsDeleted).ToList();
        }

        public IEnumerable<Policy> GetExpiringPolicies(DateTime beforeDate)
        {
            return Items.Where(p => !p.IsDeleted && p.ExpirationDate <= beforeDate).ToList();
        }
    }

    internal sealed class FakeClaimRepository : FakeRepository<Claim>, IClaimRepository
    {
        public Claim GetByClaimNumber(string claimNumber)
        {
            return Items.FirstOrDefault(c => c.ClaimNumber == claimNumber && !c.IsDeleted);
        }

        public IEnumerable<Claim> GetOpenClaimsForPolicy(Guid policyId)
        {
            return Items.Where(c => c.PolicyId == policyId && !c.IsDeleted).ToList();
        }

        public decimal GetTotalPaidForClaim(Guid claimId)
        {
            var claim = GetById(claimId);
            return claim == null ? 0m : claim.PaidAmount;
        }
    }
}
