using ShinseiTraceabilitySystemApi.Application.Common;

namespace ShinseiTraceabilitySystemApi.Application.Filters
{
    public class ModelPartFilter : BaseFilter
    {
        public int? ModelId { get; set; }
        public int? PartId { get; set; }
    }
}
