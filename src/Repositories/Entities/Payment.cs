using System;
using Apex.Common.Enums;

namespace Apex.Repositories.Entities
{
    public class Payment : BaseEntity
    {
        public Guid? InvoiceId { get; set; }
        public Guid CustomerId { get; set; }
        public decimal Amount { get; set; }
        public PaymentStatus Status { get; set; }
        public string PaymentMethod { get; set; }
        public string TransactionRef { get; set; }
        public DateTime? ProcessedAt { get; set; }

        public virtual Invoice Invoice { get; set; }
        public virtual Customer Customer { get; set; }
    }
}
