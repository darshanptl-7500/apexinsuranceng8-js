using System;
using Apex.Common.DTOs;

namespace Apex.Business.DTOs.Generated
{
    public class WorkflowAssignmentsDto : BaseDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Status { get; set; }
        public string Number { get; set; }
        public DateTime? EffectiveDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public string CreatedBy { get; set; }
        // inconsistent: some DTOs use string status codes, some enums
        public int StatusCode { get; set; }
        public decimal Amount { get; set; }
        public string ExternalRef { get; set; }
    }
}