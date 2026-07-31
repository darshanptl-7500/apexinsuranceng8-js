using System;
using Apex.Common.Enums;

namespace Apex.Repositories.Entities
{
    public class Notification : BaseEntity
    {
        public Guid? UserId { get; set; }
        public Guid? CustomerId { get; set; }
        public NotificationType Type { get; set; }
        public string Subject { get; set; }
        public string Body { get; set; }
        public bool IsSent { get; set; }
        public DateTime? SentAt { get; set; }
    }
}
