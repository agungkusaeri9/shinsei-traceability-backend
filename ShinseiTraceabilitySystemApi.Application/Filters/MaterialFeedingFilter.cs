using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Filters;

public class MaterialFeedingFilter : BaseFilter
{
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public int? PartBatchId { get; set; }
    public int? OrderId { get; set; }
    public int? WorkerId { get; set; }
}
