using System;
using System.Collections.Generic;
using System.Linq;
using Apex.Repositories.Entities;

namespace Apex.Repositories
{
    public interface ICustomerRepository : IRepository<Customer>
    {
        Customer GetByCustomerNumber(string customerNumber);
        IEnumerable<Customer> SearchByName(string nameFragment);
    }

    public class CustomerRepository : Repository<Customer>, ICustomerRepository
    {
        public CustomerRepository(ApexDbContext context)
            : base(context)
        {
        }

        public Customer GetByCustomerNumber(string customerNumber)
        {
            // FIXME: case sensitivity differs between environments
            return Context.Customers.FirstOrDefault(c => c.CustomerNumber == customerNumber && !c.IsDeleted);
        }

        public IEnumerable<Customer> SearchByName(string nameFragment)
        {
            if (string.IsNullOrWhiteSpace(nameFragment))
            {
                return new List<Customer>();
            }

            var term = nameFragment.Trim();
            return Context.Customers
                .Where(c => !c.IsDeleted && (c.CompanyName.Contains(term) || c.ContactName.Contains(term)))
                .OrderBy(c => c.CompanyName)
                .Take(100)
                .ToList();
        }

        public override Customer GetById(Guid id)
        {
            return Context.Customers.FirstOrDefault(c => c.Id == id && !c.IsDeleted);
        }
    }
}
