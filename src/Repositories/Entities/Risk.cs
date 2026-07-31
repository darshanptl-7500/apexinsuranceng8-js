using System;

namespace Apex.Repositories.Entities
{
    public class Risk : BaseEntity
    {
        public Guid PolicyId { get; set; }
        public string RiskType { get; set; }
        public string Description { get; set; }
        public string Location { get; set; }
        public decimal InsuredValue { get; set; }

        public virtual Policy Policy { get; set; }
    }
}
