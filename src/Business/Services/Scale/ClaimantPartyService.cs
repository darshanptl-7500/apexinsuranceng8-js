using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class ClaimantPartyService
    {
        public object Get(int id) => new { Id = id, Resource = "ClaimantParty" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}