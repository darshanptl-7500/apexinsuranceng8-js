namespace Apex.Repositories.Entities
{
    public class FeatureFlag : BaseEntity
    {
        public string FlagKey { get; set; }
        public string Description { get; set; }
        public bool IsEnabled { get; set; }
        public string Environment { get; set; }
    }
}
