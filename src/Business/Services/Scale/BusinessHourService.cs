using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class BusinessHourService
    {
        public object Get(int id) => new { Id = id, Resource = "BusinessHour" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}