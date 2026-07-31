using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class CurrencyRateService
    {
        public object Get(int id) => new { Id = id, Resource = "CurrencyRate" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}