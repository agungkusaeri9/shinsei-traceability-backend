namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class OrderLotDto
{
    public int Id { get; set; }
    public string LotNumber { get; set; } = string.Empty;
}

public class OrderLotProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? CustomerId { get; set; }
    public string? CustomerName { get; set; }
}
