namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class ModelDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class ModelCreateDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class ModelUpdateDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
