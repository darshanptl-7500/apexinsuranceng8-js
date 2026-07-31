using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class FinanceChargeService
    {
        public object Get(int id) => new { Id = id, Resource = "FinanceCharge" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}