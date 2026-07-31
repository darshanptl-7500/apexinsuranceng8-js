using System.Collections.Generic;

namespace Apex.Repositories.Entities
{
    public class Broker : BaseEntity
    {
        public string BrokerCode { get; set; }
        public string Name { get; set; }
        public string LicenseNumber { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public decimal CommissionRate { get; set; }

        public virtual ICollection<Customer> Customers { get; set; }
        public virtual ICollection<Policy> Policies { get; set; }
    }
}
