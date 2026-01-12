namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class LineDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class LineCreateDto
{
    public string? Name { get; set; }
    public string? Description { get; set; }
}

public class LineUpdateDto
{
    public string? Name { get; set; }
    public string? Description { get; set; }
}

