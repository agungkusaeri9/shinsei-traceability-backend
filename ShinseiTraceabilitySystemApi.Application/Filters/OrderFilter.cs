using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Filters;

public class OrderFilter : BaseFilter
{
    public int? CustomerId { get; set; }
    public int? ProductId { get; set; }
    public int? LineId { get; set; }
    public int? MachineId { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public string? PONumber { get; set; }
    public string? OrderNumber { get; set; }
    public string? OrderType { get; set; }
    public string? Status { get; set; }
}
