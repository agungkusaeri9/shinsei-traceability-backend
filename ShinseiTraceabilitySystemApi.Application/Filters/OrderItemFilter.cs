using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Filters;

public class OrderItemFilter : BaseFilter
{
    public int? OrderId { get; set; }
    public int? PartBatchId { get; set; }
}
