using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class DocumentRetentionService
    {
        public object Get(int id) => new { Id = id, Resource = "DocumentRetention" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}