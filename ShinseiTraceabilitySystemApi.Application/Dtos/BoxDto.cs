namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class BoxDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool Used { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class BoxCreateDto
{
    public string Name { get; set; } = string.Empty;
}

public class BoxUpdateDto
{
    public string Name { get; set; } = string.Empty;
}

public class BoxPODto: BoxDto
{
    public required string PONumber { get; set; }
    public required string LotNumber { get; set; }
}