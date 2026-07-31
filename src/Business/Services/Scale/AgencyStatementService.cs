using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class AgencyStatementService
    {
        public object Get(int id) => new { Id = id, Resource = "AgencyStatement" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}