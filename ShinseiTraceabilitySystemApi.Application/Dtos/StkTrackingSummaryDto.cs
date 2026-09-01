using System.Collections.Generic;

namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class StkTrackingSummaryDto
{
    public int PartAcceptanceCount { get; set; }
    public int StockInCount { get; set; }
    public int MaterialFeedingCount { get; set; }
    public List<StkProcessCountDto> Stages { get; set; } = new();
}

public class StkProcessCountDto
{
    public string Stage { get; set; } = null!;
    public string Label { get; set; } = null!;
    public int Count { get; set; }
    public string Description { get; set; } = null!;
}
