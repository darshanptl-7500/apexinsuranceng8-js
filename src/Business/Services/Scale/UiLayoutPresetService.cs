using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class UiLayoutPresetService
    {
        public object Get(int id) => new { Id = id, Resource = "UiLayoutPreset" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}