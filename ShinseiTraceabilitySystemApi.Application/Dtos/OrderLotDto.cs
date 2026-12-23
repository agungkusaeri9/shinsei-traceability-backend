using System.Text.Json.Serialization;

namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class OrderLotListDto
{
    public int Id { get; set; }
    public string LotNumber { get; set; } = string.Empty;
    public List<OrderLotProductDto> Products { get; set; } = [];

    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }
}

public class OrderLotDto
{
    public int Id { get; set; }
    public string LotNumber { get; set; } = string.Empty;
    public List<OrderLotProductDto> Products { get; set; } = [];
    public List<OrderPOReferenceDto> POs { get; set; } = [];
}

public class OrderLotReferenceDto
{
    public int Id { get; set; }
    public string LotNumber { get; set; } = string.Empty;
    public List<OrderLotProductDto> Products { get; set; } = [];
}

public class OrderLotCustomerDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
}

public class OrderLotProductCodeGroupDto
{
    public string Code { get; set; } = string.Empty;
    public OrderLotCustomerDto? Customer { get; set; }
    public List<OrderLotProductDto> Products { get; set; } = [];
}

public class OrderLotProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public int? Quantity { get; set; }
}
