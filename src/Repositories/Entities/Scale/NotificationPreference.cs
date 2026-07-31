using System;
namespace Apex.Repositories.Entities.Scale
{
    public class NotificationPreference
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Status { get; set; }
        public string ExternalKey { get; set; }
        public decimal Amount { get; set; }
        public DateTime? EffectiveDate { get; set; }
        public DateTime CreatedDate { get; set; }
        public string CreatedBy { get; set; }
        public bool IsDeleted { get; set; }
    }
}