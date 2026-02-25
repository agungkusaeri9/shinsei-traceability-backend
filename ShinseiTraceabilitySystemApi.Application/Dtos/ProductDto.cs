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
}
