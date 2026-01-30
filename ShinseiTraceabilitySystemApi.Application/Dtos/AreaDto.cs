namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class AreaDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class AreaCreateDto
{
    public string? Name { get; set; }
    public string? Description { get; set; }
}

public class AreaUpdateDto
{
    public string? Name { get; set; }
    public string? Description { get; set; }
}
