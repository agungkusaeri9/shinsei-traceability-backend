namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class ActivityLogDto
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public string? Username { get; set; }
    public string? RoleName { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public string? ReferenceId { get; set; }
    public string? Description { get; set; }
    public string? ChangedColumns { get; set; }
    public string? Raw { get; set; }
    public string? Endpoint { get; set; }
    public string? IpAddress { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class ActivityLogDetailDto : ActivityLogDto
{
    public string? OldValues { get; set; }
    public string? UserAgent { get; set; }
}

public class ActivityLogCreateDto
{
    public int? UserId { get; set; }
    public string? Username { get; set; }
    public string? RoleName { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public string? ReferenceId { get; set; }
    public string? Description { get; set; }
    public string? ChangedColumns { get; set; }
    public string? OldValues { get; set; }
    public string? Raw { get; set; }
    public string? Endpoint { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}
