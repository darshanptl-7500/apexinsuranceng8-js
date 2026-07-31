using System;
using Apex.Common.Enums;

namespace Apex.Repositories.Entities
{
    public class Invoice : BaseEntity
    {
        public string InvoiceNumber { get; set; }
        public Guid CustomerId { get; set; }
        public Guid? PolicyId { get; set; }
        public InvoiceStatus Status { get; set; }
        public decimal TotalAmount { get; set; }
        public DateTime IssueDate { get; set; }
        public DateTime DueDate { get; set; }

        public virtual Customer Customer { get; set; }
        public virtual Policy Policy { get; set; }
    }
}
