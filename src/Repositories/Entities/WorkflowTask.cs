using System;
using Apex.Common.Enums;

namespace Apex.Repositories.Entities
{
    public class WorkflowTask : BaseEntity
    {
        public string TaskType { get; set; }
        public WorkflowStatus Status { get; set; }
        public string AssignedToUserId { get; set; }
        public string EntityType { get; set; }
        public Guid EntityId { get; set; }
        public DateTime? DueDate { get; set; }
        public string Notes { get; set; }
    }
}
