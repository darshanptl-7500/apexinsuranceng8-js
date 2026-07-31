using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class SubmissionNoteService
    {
        public object Get(int id) => new { Id = id, Resource = "SubmissionNote" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}