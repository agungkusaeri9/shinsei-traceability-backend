namespace ShinseiTraceabilitySystemApi.Application.Filters
{
    public class RackFilter : BaseFilter
    {
        public int? AreaId { get; set; }
        public string? Type { get; set; }
    }
}
