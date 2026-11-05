namespace ShinseiTraceabilitySystemApi.Application.Filters;

public class ActivityLogFilter : BaseFilter
{
    public int? UserId { get; set; }
    public string? Username { get; set; }
    public string? Reference { get; set; }
    public string? ReferenceId { get; set; }
    public string? Action { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}
