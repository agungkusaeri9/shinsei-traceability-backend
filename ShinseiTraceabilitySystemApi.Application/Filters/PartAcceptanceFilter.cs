namespace ShinseiTraceabilitySystemApi.Application.Filters;

public class PartAcceptanceFilter : BaseFilter
{
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public int? AreaId { get; set; }
    public int? CustomerId { get; set; }
    public int? SupplierId { get; set; }
}

