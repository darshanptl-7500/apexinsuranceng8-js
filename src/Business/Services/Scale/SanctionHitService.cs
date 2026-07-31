using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class SanctionHitService
    {
        public object Get(int id) => new { Id = id, Resource = "SanctionHit" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}