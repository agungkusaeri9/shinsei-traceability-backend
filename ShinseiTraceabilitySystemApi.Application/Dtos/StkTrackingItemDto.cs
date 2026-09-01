namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class StkTimelineDatesDto
{
    public string? PartAcceptance { get; set; }
    public string? StockIn { get; set; }
    public string? MaterialFeeding { get; set; }
    public string? Smt { get; set; }
    public string? Assembly { get; set; }
    public string? FinishGood { get; set; }
}

public class StkTrackingItemDto
{
    public int Id { get; set; }
    public string StkNumber { get; set; } = string.Empty;
    public string PartCode { get; set; } = string.Empty;
    public string PartName { get; set; } = string.Empty;
    public string? SupplierName { get; set; }
    public string? CustomerName { get; set; }
    public int Quantity { get; set; }
    public string CurrentStage { get; set; } = string.Empty;
    public StkTimelineDatesDto Timelines { get; set; } = new();
    public string LastUpdated { get; set; } = string.Empty;
}
