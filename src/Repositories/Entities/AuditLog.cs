using System;

namespace Apex.Repositories.Entities
{
    public class AuditLog : BaseEntity
    {
        public string Action { get; set; }
        public string EntityType { get; set; }
        public Guid? EntityId { get; set; }
        public string UserId { get; set; }
        public string OldValues { get; set; }
        public string NewValues { get; set; }
        public string Source { get; set; }
        public string IpAddress { get; set; }
    }
}
