using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class TaxJurisdictionService
    {
        public object Get(int id) => new { Id = id, Resource = "TaxJurisdiction" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}