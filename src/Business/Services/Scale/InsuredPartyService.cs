using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class InsuredPartyService
    {
        public object Get(int id) => new { Id = id, Resource = "InsuredParty" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}