using System;
using System.Collections.Generic;
using Apex.Common.Enums;

namespace Apex.Repositories.Entities
{
    public class Claim : BaseEntity
    {
        public string ClaimNumber { get; set; }
        public Guid PolicyId { get; set; }
        public Guid CustomerId { get; set; }
        public ClaimStatus Status { get; set; }
        public DateTime DateOfLoss { get; set; }
        public DateTime ReportedDate { get; set; }
        public string Description { get; set; }
        public decimal ReserveAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public string AdjusterId { get; set; }

        public virtual Policy Policy { get; set; }
        public virtual Customer Customer { get; set; }
        public virtual ICollection<ClaimPayment> Payments { get; set; }
    }
}
