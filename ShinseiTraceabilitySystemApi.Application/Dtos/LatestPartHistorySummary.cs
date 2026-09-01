using ShinseiTraceabilitySystemApi.Domain.Enums;

namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class LatestPartHistorySummary
{
    public int PartBatchId { get; set; }
    public int AreaId { get; set; }
    public string? AreaName { get; set; }
    public PartBatchHistoryAction Action { get; set; }
}
