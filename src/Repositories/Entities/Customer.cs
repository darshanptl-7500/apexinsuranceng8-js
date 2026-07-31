using System;
using System.Collections.Generic;

namespace Apex.Repositories.Entities
{
    public class Customer : BaseEntity
    {
        public string CustomerNumber { get; set; }
        public string CompanyName { get; set; }
        public string ContactName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string AddressLine1 { get; set; }
        public string AddressLine2 { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string PostalCode { get; set; }
        public string TaxId { get; set; }
        public Guid? BrokerId { get; set; }

        public virtual Broker Broker { get; set; }
        public virtual ICollection<Policy> Policies { get; set; }
    }
}
