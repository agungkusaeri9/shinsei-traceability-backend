namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class MakerDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Phone { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class MakerCreateDto
{
    public string? Name { get; set; }
    public string? Phone { get; set; }
}

public class MakerUpdateDto
{
    public string? Name { get; set; }
    public string? Phone { get; set; }
}
