using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShinseiTraceabilitySystemApi.Application.Filters
{
    public class BaseFilter
    {
        private int _page = 1;
        private int _limit = 10;

        public int Page
        {
            get => _page;
            set => _page = (value < 1) ? 1 : value;
        }

        public int Limit
        {
            get => _limit;
            set => _limit = (value < 1) ? 10 : value;
        }

        public string? Search { get; set; }
        public bool? Paginate { get; set; } = true;
    }
}
