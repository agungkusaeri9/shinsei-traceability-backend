namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class RackDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Type { get; set; }
    public int? AreaId { get; set; }
    public AreaDto? Area { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<SubRackDto> SubRacks { get; set; } = new List<SubRackDto>();
}

public class RackCreateDto
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Type { get; set; }
    public int? AreaId { get; set; }
}

public class RackUpdateDto
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Type { get; set; }
    public int? AreaId { get; set; }
}
