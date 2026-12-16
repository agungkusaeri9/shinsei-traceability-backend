using ShinseiTraceabilitySystemApi.Domain.Enums;

namespace ShinseiTraceabilitySystemApi.Application.Filters;

public class PartBatchFilter : BaseFilter
{
    public int? AreaId { get; set; }
    public string? Area { get; set; }
    public PartBatchHistoryAction? Action { get; set; }
}
