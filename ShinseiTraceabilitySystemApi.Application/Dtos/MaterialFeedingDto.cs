namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class MaterialFeedingDto
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public DateTime ProcessedDate { get; set; }
    public int WorkerId { get; set; }
    public List<MaterialFeedingItemDto> MaterialFeedingItems { get; set; } = new();
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class MaterialFeedingCreateDto
{
    public int OrderId { get; set; }
    public DateTime ProcessedDate { get; set; }
    public int WorkerId { get; set; }
    public List<MaterialFeedingItemCreateDto> MaterialFeedingItems { get; set; } = new();
}

public class MaterialFeedingUpdateDto
{
    public int OrderId { get; set; }
    public DateTime ProcessedDate { get; set; }
    public int WorkerId { get; set; }
    public List<MaterialFeedingItemUpdateDto> MaterialFeedingItems { get; set; } = new();
}

public class MaterialFeedingItemDto
{
    public int Id { get; set; }
    public int MaterialFeedingId { get; set; }
    public PartBatchDto? PartBatch { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class MaterialFeedingItemCreateDto
{
    public int PartBatchId { get; set; }
}

public class MaterialFeedingItemUpdateDto
{
    public int PartBatchId { get; set; }
}
