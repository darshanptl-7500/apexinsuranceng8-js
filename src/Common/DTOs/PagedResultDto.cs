using System.Collections.Generic;

namespace Apex.Common.DTOs
{
    public class PagedResultDto<T>
    {
        public IList<T> Items { get; set; }
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }

        public int TotalPages
        {
            get
            {
                if (PageSize <= 0)
                {
                    return 0;
                }

                return (TotalCount + PageSize - 1) / PageSize;
            }
        }

        public PagedResultDto()
        {
            Items = new List<T>();
        }
    }
}
