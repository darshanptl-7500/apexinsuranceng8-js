using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class PolicyBinderService
    {
        public object Get(int id) => new { Id = id, Resource = "PolicyBinder" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}