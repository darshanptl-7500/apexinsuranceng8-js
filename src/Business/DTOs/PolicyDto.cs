using System;
using Apex.Common.DTOs;
using Apex.Common.Enums;

namespace Apex.Business.DTOs
{
    public class PolicyDto : BaseDto
    {
        public string PolicyNumber { get; set; }
        public Guid CustomerId { get; set; }
        public PolicyStatus Status { get; set; }
        public DateTime EffectiveDate { get; set; }
        public DateTime ExpirationDate { get; set; }
        public decimal TotalPremium { get; set; }
    }
}
