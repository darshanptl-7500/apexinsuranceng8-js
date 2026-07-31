using System;

namespace Apex.Repositories.Entities
{
    public class Coverage : BaseEntity
    {
        public Guid ProductId { get; set; }
        public string CoverageCode { get; set; }
        public string Name { get; set; }
        public decimal DefaultLimit { get; set; }
        public decimal DefaultDeductible { get; set; }

        public virtual Product Product { get; set; }
    }
}
