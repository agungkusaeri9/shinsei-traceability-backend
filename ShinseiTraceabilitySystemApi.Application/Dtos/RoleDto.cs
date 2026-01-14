namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class RoleDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class RoleCreateDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class RoleUpdateDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
