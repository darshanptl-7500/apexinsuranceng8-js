using System;

namespace Apex.Repositories.Entities
{
    public class Document : BaseEntity
    {
        public string FileName { get; set; }
        public string ContentType { get; set; }
        public string StoragePath { get; set; }
        public string EntityType { get; set; }
        public Guid EntityId { get; set; }
        public long FileSizeBytes { get; set; }
    }
}
