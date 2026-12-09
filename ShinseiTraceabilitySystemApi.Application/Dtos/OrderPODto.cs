namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class OrderPODto
{
    public int Id { get; set; }
    public string PONumber { get; set; } = string.Empty;
    public List<OrderLotReferenceDto> Lots { get; set; } = [];
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class OrderPOReferenceDto
{
    public int Id { get; set; }
    public string PONumber { get; set; } = string.Empty;
}

public class OrderPOCreateDto
{
    public string PONumber { get; set; } = string.Empty;
}

public class OrderPOUpdateDto
{
    public string PONumber { get; set; } = string.Empty;
}
