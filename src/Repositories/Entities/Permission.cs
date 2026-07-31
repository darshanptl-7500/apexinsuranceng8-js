namespace Apex.Repositories.Entities
{
    public class Permission : BaseEntity
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public string Module { get; set; }
    }
}
