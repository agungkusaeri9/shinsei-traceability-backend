using ShinseiTraceabilitySystemApi.Application.Common;

namespace ShinseiTraceabilitySystemApi.Application.Filters
{
    public class PartFilter : BaseFilter
    {
        public int? ModelId { get; set; }
    }
}
