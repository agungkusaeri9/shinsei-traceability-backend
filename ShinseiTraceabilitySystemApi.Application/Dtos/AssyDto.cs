namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class AssyCreateDto
{
    public required string LotNumber { get; set; }
    public List<string>? Stks { get; set; } = new();
}

public class AssyAcceptanceDto
{
    public required string StkNumber { get; set; }
}

public class AssyDto
{
    public int LotId { get; set; }
    public string? LotNumber { get; set; }
    public int UserId { get; set; }
    public List<PartDetail> Parts { get; set; } = [];
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class PartDetail
{
    public int? PartBatchId { get; set; }
    public string? StkNumber { get; set; }
}