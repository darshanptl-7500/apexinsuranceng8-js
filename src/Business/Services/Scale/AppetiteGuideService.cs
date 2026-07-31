using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class AppetiteGuideService
    {
        public object Get(int id) => new { Id = id, Resource = "AppetiteGuide" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}