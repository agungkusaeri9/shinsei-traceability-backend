using ShinseiTraceabilitySystemApi.Application.Common;

namespace ShinseiTraceabilitySystemApi.Application.Filters;

public class SubRackFilter : BaseFilter
{
    public int? RackId { get; set; }
}
