namespace ShinseiTraceabilitySystemApi.Application.Dtos
{
    public class PartHistoryDto
    {
        public int Id { get; set; }
        public int PartBatchId { get; set; }
        public int AreaId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class PartHistoryCreateDto
    {
        public int PartBatchId { get; set; }
        public int AreaId { get; set; }
    }

    public class PartHistoryUpdateDto
    {
        public string? StkNumber { get; set; }
        public int? AreaId { get; set; }
    }
}
