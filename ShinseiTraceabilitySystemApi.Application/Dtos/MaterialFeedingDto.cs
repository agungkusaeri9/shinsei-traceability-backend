namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class MaterialFeedingDto
{
    public int Id { get; set; }
    public int PartBatchId { get; set; }
    public int OrderId { get; set; }
    public DateTime ProcessedDate { get; set; }
    public int WorkerId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class MaterialFeedingCreateDto
{
    public int PartBatchId { get; set; }
    public int OrderId { get; set; }
    public DateTime ProcessedDate { get; set; }
    public int WorkerId { get; set; }
}

public class MaterialFeedingUpdateDto
{
    public int PartBatchId { get; set; }
    public int OrderId { get; set; }
    public DateTime ProcessedDate { get; set; }
    public int WorkerId { get; set; }
}
