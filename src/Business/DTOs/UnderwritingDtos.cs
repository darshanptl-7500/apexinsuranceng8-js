using System;
using Apex.Common.DTOs;

namespace Apex.Business.DTOs
{
    public class SubmissionDto : BaseDto
    {
        public string SubmissionNumber { get; set; }
        public Guid CustomerId { get; set; }
        public Guid? BrokerId { get; set; }
        public string Status { get; set; }
        public string ProductCode { get; set; }
        public decimal EstimatedPremium { get; set; }
        public DateTime SubmittedDate { get; set; }
        public string AssignedUnderwriter { get; set; }
    }

    public class QuoteDto : BaseDto
    {
        public string QuoteNumber { get; set; }
        public Guid SubmissionId { get; set; }
        public Guid CustomerId { get; set; }
        public string Status { get; set; }
        public decimal TotalPremium { get; set; }
        public DateTime EffectiveDate { get; set; }
        public DateTime ExpirationDate { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }

    public class ReferralDto : BaseDto
    {
        public Guid SubmissionId { get; set; }
        public string ReferralReason { get; set; }
        public string Status { get; set; }
        public string AssignedTo { get; set; }
        public int Priority { get; set; }
    }

    public class EndorsementRequestDto
    {
        public Guid PolicyId { get; set; }
        public string EndorsementType { get; set; }
        public string Description { get; set; }
        public decimal PremiumChange { get; set; }
        public DateTime EffectiveDate { get; set; }
    }

    public class RenewalRequestDto
    {
        public Guid PolicyId { get; set; }
        public DateTime NewEffectiveDate { get; set; }
        public DateTime NewExpirationDate { get; set; }
        public decimal RenewalPremium { get; set; }
    }

    public class CancellationRequestDto
    {
        public Guid PolicyId { get; set; }
        public DateTime CancellationDate { get; set; }
        public string Reason { get; set; }
        public bool ProRata { get; set; }
    }
}
