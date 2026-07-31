using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class ClaimNoteService
    {
        public object Get(int id) => new { Id = id, Resource = "ClaimNote" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}