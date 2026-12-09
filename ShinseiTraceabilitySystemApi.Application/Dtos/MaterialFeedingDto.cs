namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class MaterialFeedingDto
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public OrderDto? Order { get; set; }

    public string? WorkerName { get; set; }

    public DateTime ProcessedDate { get; set; }

    public List<MaterialFeedingItemDto> MaterialFeedingItems { get; set; } = new();

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

public class MaterialFeedingCreateDto
{
    public int OrderId { get; set; }
    public DateTime ProcessedDate { get; set; }
    public List<MaterialFeedingItemCreateDto> MaterialFeedingItems { get; set; } = new();
}

public class MaterialFeedingCreateByOrderNumbersDto
{
    public List<string> OrderNumbers { get; set; } = new();
    public DateTime ProcessedDate { get; set; }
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

    public int PartBatchId { get; set; }

    public string StkNumber { get; set; } = string.Empty;

    public string? InventoryCode { get; set; }

    public string? PartNumber { get; set; }

    public string? PartName { get; set; }

    public int Quantity { get; set; }

    public int? Surplus { get; set; }

    public DateTime? ExpiredDate { get; set; }

    public string? SupplierName { get; set; }

    public string? CustomerName { get; set; }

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
