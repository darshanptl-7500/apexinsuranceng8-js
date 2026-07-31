using System;
using Apex.Common.DTOs;
using Apex.Common.Enums;

namespace Apex.Business.DTOs
{
    public class ClaimDto : BaseDto
    {
        public string ClaimNumber { get; set; }
        public Guid PolicyId { get; set; }
        public ClaimStatus Status { get; set; }
        public DateTime DateOfLoss { get; set; }
        public string Description { get; set; }
        public decimal ReserveAmount { get; set; }
        public decimal PaidAmount { get; set; }
    }
}
