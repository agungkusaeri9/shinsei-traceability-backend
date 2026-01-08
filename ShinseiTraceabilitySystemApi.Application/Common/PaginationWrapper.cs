using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShinseiTraceabilitySystemApi.Application.Common
{
    public class PaginationWrapper<T>
    {
        public PaginatedList<T> Pagination { get; set; }

        public PaginationWrapper(PaginatedList<T> pagination)
        {
            Pagination = pagination;
        }
    }
}
