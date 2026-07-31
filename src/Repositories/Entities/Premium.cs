using System;

namespace Apex.Repositories.Entities
{
    public class Premium : BaseEntity
    {
        public Guid PolicyId { get; set; }
        public decimal Amount { get; set; }
        public DateTime DueDate { get; set; }
        public string BillingPeriod { get; set; }
        public bool IsPaid { get; set; }

        public virtual Policy Policy { get; set; }
    }
}
