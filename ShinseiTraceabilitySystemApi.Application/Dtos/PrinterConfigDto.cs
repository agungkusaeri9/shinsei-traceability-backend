namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class PrinterConfigDto
{
    public int Id { get; set; }
    public string? IP { get; set; }
    public int AreaId { get; set; }
    public string? AreaName { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class PrinterConfigCreateDto
{
    public string? IP { get; set; }
    public int AreaId { get; set; }
}

public class PrinterConfigUpdateDto
{
    public string? IP { get; set; }
    public int AreaId { get; set; }
}
