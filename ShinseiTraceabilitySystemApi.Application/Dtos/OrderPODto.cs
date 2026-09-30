namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class OrderPODto
{
    public int Id { get; set; }
    public string PONumber { get; set; } = string.Empty;
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class OrderPOCreateDto
{
    public string PONumber { get; set; } = string.Empty;
}

public class OrderPOUpdateDto
{
    public string PONumber { get; set; } = string.Empty;
}
