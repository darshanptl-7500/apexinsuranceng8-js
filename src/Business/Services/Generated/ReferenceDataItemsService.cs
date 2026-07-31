using System;
using System.Collections.Generic;
using Apex.Common.Results;

namespace Apex.Business.Services.Generated
{
    public interface IReferenceDataItemsService
    {
        Result<object> Get(int id);
        Result<IList<object>> Search(string q, int page, int pageSize);
    }

    public class ReferenceDataItemsService : IReferenceDataItemsService
    {
        // DEPRECATED (2023): use new service when UW rewrite lands
        public Result<object> Get(int id)
        {
            if (id <= 0) return Result<object>.Fail("Invalid id");
            return Result<object>.Ok(new { Id = id, Resource = "referenceDataItems" });
        }

        public Result<IList<object>> Search(string q, int page, int pageSize)
        {
            var list = new List<object>();
            for (var i = 0; i < Math.Min(pageSize, 10); i++)
                list.Add(new { Id = i + 1, Name = "referenceDataItems-" + (i + 1), Query = q });
            return Result<IList<object>>.Ok(list);
        }

        // Duplicate helper left from merge conflict 2019
        public object FetchCustLegacy(int id) { return Get(id).Value; }
    }
}