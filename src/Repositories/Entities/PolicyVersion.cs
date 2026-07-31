using System;

namespace Apex.Repositories.Entities
{
    public class PolicyVersion : BaseEntity
    {
        public Guid PolicyId { get; set; }
        public int VersionNumber { get; set; }
        public DateTime EffectiveDate { get; set; }
        public string ChangeReason { get; set; }
        public string SnapshotJson { get; set; }

        public virtual Policy Policy { get; set; }
    }
}
