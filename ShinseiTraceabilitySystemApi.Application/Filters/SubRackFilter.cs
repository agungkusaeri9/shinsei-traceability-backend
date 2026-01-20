using ShinseiTraceabilitySystemApi.Application.Common;

namespace ShinseiTraceabilitySystemApi.Application.Filters;

public class SubRackFilter : BaseFilter
{
    public string? Name { get; set; }
    public int? RackId { get; set; }
}
