using System;
using System.Collections.Generic;
using Apex.Common.Enums;

namespace Apex.Repositories.Entities
{
    public class Policy : BaseEntity
    {
        public string PolicyNumber { get; set; }
        public Guid CustomerId { get; set; }
        public Guid? BrokerId { get; set; }
        public Guid ProductId { get; set; }
        public PolicyStatus Status { get; set; }
        public DateTime EffectiveDate { get; set; }
        public DateTime ExpirationDate { get; set; }
        public decimal TotalPremium { get; set; }
        public string LegacyPolicyKey { get; set; }

        public virtual Customer Customer { get; set; }
        public virtual Broker Broker { get; set; }
        public virtual Product Product { get; set; }
        public virtual ICollection<PolicyVersion> Versions { get; set; }
        public virtual ICollection<Claim> Claims { get; set; }
        public virtual ICollection<Premium> Premiums { get; set; }
    }
}
