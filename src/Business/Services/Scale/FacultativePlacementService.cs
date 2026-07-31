using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class FacultativePlacementService
    {
        public object Get(int id) => new { Id = id, Resource = "FacultativePlacement" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}