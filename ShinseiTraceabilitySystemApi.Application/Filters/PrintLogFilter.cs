namespace ShinseiTraceabilitySystemApi.Application.Filters;

public class PrintLogFilter : BaseFilter
{
    public DateOnly? Date { get; set; }
    public string? Location { get; set; }
    public int? AreaId { get; set; }
    public string? Type { get; set; }
    public string? Status { get; set; }
}
