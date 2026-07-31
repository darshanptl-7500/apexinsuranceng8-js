using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class AppointmentHistoryService
    {
        public object Get(int id) => new { Id = id, Resource = "AppointmentHistory" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}