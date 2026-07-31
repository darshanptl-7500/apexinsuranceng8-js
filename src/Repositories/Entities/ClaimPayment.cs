using System;
using Apex.Common.Enums;

namespace Apex.Repositories.Entities
{
    public class ClaimPayment : BaseEntity
    {
        public Guid ClaimId { get; set; }
        public decimal Amount { get; set; }
        public PaymentStatus Status { get; set; }
        public DateTime? PaidDate { get; set; }
        public string PayeeName { get; set; }
        public string CheckNumber { get; set; }

        public virtual Claim Claim { get; set; }
    }
}
