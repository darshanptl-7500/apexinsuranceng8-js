using System;
using Apex.Common.DTOs;

namespace Apex.Business.DTOs
{
    public class InvoiceDto : BaseDto
    {
        public string InvoiceNumber { get; set; }
        public Guid CustomerId { get; set; }
        public Guid? PolicyId { get; set; }
        public decimal Amount { get; set; }
        public decimal AmountDue { get; set; }
        public DateTime InvoiceDate { get; set; }
        public DateTime DueDate { get; set; }
        public string Status { get; set; }
        public int AgingDays { get; set; }
    }

    public class PaymentDto : BaseDto
    {
        public string PaymentNumber { get; set; }
        public Guid InvoiceId { get; set; }
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; }
        public string PaymentMethod { get; set; }
        public string Status { get; set; }
    }

    public class RefundDto : BaseDto
    {
        public Guid PaymentId { get; set; }
        public decimal Amount { get; set; }
        public string Reason { get; set; }
        public string Status { get; set; }
        public DateTime RequestedDate { get; set; }
    }

    public class FnolRequestDto
    {
        public Guid PolicyId { get; set; }
        public DateTime DateOfLoss { get; set; }
        public string Description { get; set; }
        public string LossLocation { get; set; }
        public decimal EstimatedLoss { get; set; }
        public string ReportedBy { get; set; }
    }

    public class ReserveRequestDto
    {
        public Guid ClaimId { get; set; }
        public decimal Amount { get; set; }
        public string ReserveType { get; set; }
        public string Notes { get; set; }
    }

    public class ClaimPaymentRequestDto
    {
        public Guid ClaimId { get; set; }
        public decimal Amount { get; set; }
        public string Payee { get; set; }
        public string PaymentType { get; set; }
    }
}
