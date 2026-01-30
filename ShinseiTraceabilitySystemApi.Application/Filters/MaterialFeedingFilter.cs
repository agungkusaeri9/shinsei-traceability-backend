using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Filters;

public class MaterialFeedingFilter : BaseFilter
{
    public int? PartBatchId { get; set; }
    public int? OrderId { get; set; }
    public int? WorkerId { get; set; }
}
