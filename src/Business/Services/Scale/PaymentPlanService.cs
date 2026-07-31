using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class PaymentPlanService
    {
        public object Get(int id) => new { Id = id, Resource = "PaymentPlan" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}