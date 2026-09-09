namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<PartProductDto> Parts { get; set; } = new List<PartProductDto>();
}

 public class PartProductDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Code { get; set; }
    public int Quantity { get; set; }
    public int JetNumber { get; set; }
    public int? LineId { get; set; }
    public int? MachineId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class ProductCreateDto
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? CustomerId { get; set; }
    public List<ProductPartRequestDto> Parts { get; set; } = new List<ProductPartRequestDto>();
}

public class ProductUpdateDto
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? CustomerId { get; set; }
    public List<ProductPartRequestDto> Parts { get; set; } = new List<ProductPartRequestDto>();
}

public class ProductPartRequestDto
{
    public int PartId { get; set; }
    public int Quantity { get; set; }
    public int JetNumber { get; set; }
    public int? LineId { get; set; }
    public int? MachineId { get; set; }
}

public class ProductStkDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public List<PartStkDto> Parts { get; set; } = new List<PartStkDto>();
}

public class PartStkDto
{
    public int Id { get; set; }
    public int PartId {get; set;}
    public string InventoryCode { get; set; } = string.Empty;
    public string PartNumber { get; set; } = string.Empty;
    public string PartName { get; set; } = string.Empty;
    public int JetNumber { get; set; }
    public int Qty { get; set; }
    public int? LineId { get; set; }
    public int? MachineId { get; set; }
    public List<string> Stks { get; set; } = new List<string>();
    [System.Text.Json.Serialization.JsonPropertyName("stk_selected")]
    public string? StkSelected { get; set; }
}
