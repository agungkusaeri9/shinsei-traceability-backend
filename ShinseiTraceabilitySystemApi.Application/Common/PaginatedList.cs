using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShinseiTraceabilitySystemApi.Application.Common
{
    public class PaginatedList<T>
    {
        public List<T> Items { get; }
        public int Page { get; }
        public int? Limit { get; }
        public int TotalPages { get; }
        public int Total { get; }

        public bool HasPreviousPage => Page > 1;
        public bool HasNextPage => Page < TotalPages;
        // public bool paginate { get; set; }

        public PaginatedList(List<T> items, int page, int? limit, int totalPages, int total)
        {
            Items = items;
            Page = page;
            Limit = limit;
            TotalPages = totalPages;
            Total = total;
        }
    }
}
