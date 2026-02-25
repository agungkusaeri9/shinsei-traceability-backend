namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class ModelDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<PartModelDto> Parts { get; set; } = new List<PartModelDto>();
}

 public class PartModelDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Code { get; set; }
    public int Quantity { get; set; }

    public int JetNumber { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class ModelCreateDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? CustomerId { get; set; }
    public List<ModelPartRequestDto> Parts { get; set; } = new List<ModelPartRequestDto>();
}

public class ModelUpdateDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? CustomerId { get; set; }
    public List<ModelPartRequestDto> Parts { get; set; } = new List<ModelPartRequestDto>();
}

public class ModelPartRequestDto
{
    public int PartId { get; set; }
    public int Quantity { get; set; }
    public int JetNumber { get; set; }
}
