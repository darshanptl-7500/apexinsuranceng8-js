using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class DocumentIndexService
    {
        public object Get(int id) => new { Id = id, Resource = "DocumentIndex" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}