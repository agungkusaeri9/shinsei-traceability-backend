namespace ShinseiTraceabilitySystemApi.Application.Filters
{
    public class PartFilter : BaseFilter
    {
        public int? SupplierId { get; set; }
        public int? CustomerId { get; set; }
        public int? AreaId { get; set; }
        public string? Type { get; set; }
        public string? BarcodeMatching { get; set; }
    }
}
