using System.Collections.Generic;

namespace Apex.Repositories.Entities
{
    public class Product : BaseEntity
    {
        public string ProductCode { get; set; }
        public string Name { get; set; }
        public string LineOfBusiness { get; set; }
        public bool IsActive { get; set; }

        public virtual ICollection<Coverage> Coverages { get; set; }
        public virtual ICollection<Policy> Policies { get; set; }
    }
}
